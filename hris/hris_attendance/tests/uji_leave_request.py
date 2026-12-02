"""Uji G2 Leave Request. Semua perubahan di-rollback di akhir.

    bench --site hris-uji.local execute hris.hris_attendance.tests.uji_leave_request.run
"""
import frappe
from frappe.utils import add_days

from hris.hris_payroll.services.period_lock import is_locked

gagal = 0


def cek(kode, uraian, ok, info=""):
    global gagal
    if not ok:
        gagal += 1
    print(("OK     " if ok else "GAGAL  ") + kode + " " + uraian + (("  |  " + str(info)) if info else ""))


def ditolak(fn):
    try:
        fn()
        return False, ""
    except Exception as e:
        frappe.clear_messages()
        return True, str(e)[:120]


def baru(emp, jenis, dari, sampai, **kw):
    d = frappe.get_doc({"doctype": "HRIS Leave Request", "employee": emp, "leave_type": jenis,
                        "from_date": dari, "to_date": sampai, "reason": "uji G2"})
    d.update(kw)
    return d


def cari_wh(status):
    rows = frappe.db.sql("""
        select w.name, w.work_date, w.employee, e.name as hris
        from `tabHRIS Working Hour` w join `tabHRIS Employee` e on e.erpnext_employee = w.employee
        where w.status = %s and ifnull(w.absence_class, '') = '' and ifnull(w.punch_count, 0) {op} 0
        order by w.work_date desc limit 200""".format(op="=" if status == "Tidak Hadir" else ">"),
        status, as_dict=True)
    for r in rows:
        if not is_locked(r.employee, r.work_date) and not frappe.db.exists(
                "HRIS Leave Request", {"employee": r.hris, "docstatus": ["<", 2],
                                       "from_date": ["<=", r.work_date], "to_date": [">=", r.work_date]}):
            return r
    return None


def run():
    global gagal
    gagal = 0
    frappe.set_user("Administrator")
    try:
        _uji()
        _uji_tambahan()
    except Exception:
        gagal += 1
        print("GAGAL  galat tak terduga:\n" + frappe.get_traceback())
    finally:
        frappe.db.rollback()
        frappe.clear_messages()
    print()
    print("SEMUA LULUS" if gagal == 0 else "ADA YANG GAGAL: %d" % gagal)


def _uji():
    jenis = set(frappe.get_all("HRIS Leave Type", pluck="name"))
    cek("L1", "jenis awal ada", {"Cuti Tahunan", "Sakit", "Izin"} <= jenis, ", ".join(sorted(jenis)))

    w = cari_wh("Tidak Hadir")
    cek("L2", "ada Working Hour Tidak Hadir tanpa tap untuk uji", w is not None, w and (w.name, str(w.work_date)))
    if not w:
        return
    hari = w.work_date
    priv = {"doctor_letter": "/private/files/uji_surat.pdf", "doctor_photo": "/private/files/uji_foto.jpg"}

    ok, m = ditolak(lambda: baru(w.hris, "Izin", hari, hari, reason="  ").insert())
    cek("L3", "alasan kosong ditolak", ok, m)
    ok, m = ditolak(lambda: baru(w.hris, "Izin", hari, add_days(hari, -1)).insert())
    cek("L4", "tanggal terbalik ditolak", ok, m)
    ok, m = ditolak(lambda: baru(w.hris, "Sakit", hari, hari, doctor_letter="/files/publik.pdf").insert())
    cek("L5", "lampiran publik ditolak", ok, m)

    asal = frappe.db.get_value("HRIS Working Hour", w.name, ["review_status", "needs_review"], as_dict=True)
    d = baru(w.hris, "Sakit", hari, hari, doctor_letter=priv["doctor_letter"]).insert()
    ok, m = ditolak(lambda: d.submit())
    cek("L6", "Sakit tanpa foto tidak bisa disetujui", ok, m)
    d.reload()
    d.doctor_photo = priv["doctor_photo"]
    d.save()
    d.submit()
    frappe.clear_messages()
    wh = frappe.get_doc("HRIS Working Hour", w.name)
    cek("L7", "persetujuan mengisi Working Hour",
        wh.absence_class == "Sakit" and wh.has_doctor_note == 1 and wh.has_doctor_photo == 1
        and wh.absence_note == "Leave Request " + d.name,
        "%s surat=%s foto=%s" % (wh.absence_class, wh.has_doctor_note, wh.has_doctor_photo))
    cek("L8", "Sakit lengkap tidak dipotong", not wh.absence_deducted, "absence_deducted=%s" % wh.absence_deducted)
    cek("L9", "status Disetujui dan hasil tercatat", d.status == "Disetujui" and "Diterapkan (1)" in (d.apply_log or ""),
        d.apply_log)

    ok, m = ditolak(lambda: baru(w.hris, "Izin", hari, hari).insert())
    cek("L10", "tumpang tindih ditolak", ok, m)

    meta = frappe.get_meta("HRIS Leave Request")
    luar = [x.fieldname for x in meta.fields if x.fieldtype == "Link"
            and x.options not in ("HRIS Employee", "HRIS Leave Type", "User", "HRIS Leave Request")]
    cek("L11", "tidak ada link ke DocType HRMS", not luar, luar)
    pm = [p for p in meta.permissions if p.role == "HRIS Payroll Manager"]
    cek("L12", "Payroll Manager baca saja, tanpa lampiran medis",
        pm and all(p.permlevel == 0 and not p.write for p in pm), [(p.permlevel, p.write) for p in pm])

    d.cancel()
    frappe.clear_messages()
    wh.reload()
    d.reload()
    cek("L13", "cancel mengembalikan Working Hour",
        not wh.absence_class and not wh.has_doctor_photo and not wh.absence_note and d.status == "Dibatalkan"
        and wh.review_status == asal.review_status and (wh.needs_review or 0) == (asal.needs_review or 0),
        "%r %s tinjau %s->%s" % (wh.absence_class, d.status, asal.review_status, wh.review_status))

    h = cari_wh("Hadir")
    if h:
        d2 = baru(h.hris, "Izin", h.work_date, h.work_date).insert()
        d2.submit()
        frappe.clear_messages()
        whh = frappe.get_doc("HRIS Working Hour", h.name)
        cek("L14", "hari ada tap tetap Hadir, tidak ditimpa",
            whh.status == "Hadir" and not whh.absence_class and "dianggap Hadir" in (d2.apply_log or ""), d2.apply_log)
    else:
        cek("L14", "hari ada tap tetap Hadir (data tidak ditemukan)", False)

    ok, m = ditolak(lambda: baru(w.hris, "Izin", hari, hari, status="Ditolak").insert())
    cek("L15", "Ditolak tanpa catatan HRD ditolak", ok, m)



def _uji_tambahan():
    from hris.hris_attendance.services.audit_trail import get_audit_trail

    meta = frappe.get_meta("HRIS Leave Request")
    w = cari_wh("Tidak Hadir")
    if not w:
        cek("L16", "data uji tambahan ditemukan", False)
        return
    d = baru(w.hris, "Izin", w.work_date, w.work_date,
             doctor_letter="/private/files/uji_surat.pdf").insert()
    d.submit()
    frappe.clear_messages()
    jejak = get_audit_trail("HRIS Leave Request", d.name)
    cek("L16", "tab audit trail ada dan riwayat terbaca",
        meta.get_field("audit_trail_html") is not None and len(jejak) >= 1, "%d baris" % len(jejak))

    tanda = "Leave Request " + d.name
    frappe.db.set_value("HRIS Working Hour", w.name, {"absence_class": "", "absence_note": "",
                        "has_doctor_note": 0}, update_modified=False)
    wh = frappe.get_doc("HRIS Working Hour", w.name)
    wh.save()
    wh.reload()
    cek("L17", "Working Hour disimpan ulang otomatis mengikuti cuti Disetujui",
        wh.absence_class == "Izin" and wh.absence_note == tanda and wh.has_doctor_note == 1,
        "%r %r surat=%s" % (wh.absence_class, wh.absence_note, wh.has_doctor_note))

    d.reload()
    d.doctor_letter = None
    d.save()
    frappe.clear_messages()
    wh.reload()
    cek("L18", "lampiran dikosongkan (jenis tidak wajib) -> centang Working Hour ikut",
        wh.has_doctor_note == 0, "surat=%s" % wh.has_doctor_note)


jalankan = run
