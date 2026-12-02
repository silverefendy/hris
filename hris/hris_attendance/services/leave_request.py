"""G2: Cuti, Izin, Sakit (HRIS Leave Request). Terpisah total dari HRMS.

Disetujui (submit) -> Working Hour "Tidak Hadir" tanpa tap diisi kelas absen + bukti.
Hari dengan tap dianggap Hadir dan dilewati. Periode Final dilewati.
Sebelum diubah, field klasifikasi/tinjauan Working Hour dipotret ke restore_data.
Cancel -> Working Hour bertanda nomor ini dikembalikan persis ke potret itu.
"""
import json

import frappe
from frappe import _
from frappe.utils import add_days, date_diff, getdate

TANDA = "Leave Request "
FIELD_BUKTI = ("doctor_letter", "doctor_photo")
FIELD_PULIH = (
    "absence_class", "has_doctor_note", "has_doctor_photo", "has_supervisor_instruction",
    "annual_leave_exhausted", "absence_note", "needs_review", "review_status", "review_reason",
    "review_note", "reviewed_by", "reviewed_on", "classified_by", "classified_on",
)


def _tipe(doc):
    return frappe.get_cached_doc("HRIS Leave Type", doc.leave_type)


def validasi(doc):
    if not (doc.reason or "").strip():
        frappe.throw(_("Alasan wajib diisi."))
    if getdate(doc.to_date) < getdate(doc.from_date):
        frappe.throw(_("Tanggal Sampai tidak boleh sebelum Tanggal Dari."))
    doc.total_days = date_diff(doc.to_date, doc.from_date) + 1
    t = _tipe(doc)
    if not t.is_active:
        frappe.throw(_("Jenis {0} tidak aktif.").format(doc.leave_type))
    doc.absence_class = t.absence_class
    if doc.docstatus == 0 and doc.status not in ("Diajukan", "Ditolak"):
        doc.status = "Diajukan"
    if doc.status == "Ditolak" and not (doc.hrd_note or "").strip():
        frappe.throw(_("Catatan HRD wajib diisi bila permintaan ditolak."))
    for fn in FIELD_BUKTI:
        v = doc.get(fn)
        if v and not v.startswith("/private/"):
            frappe.throw(_("Lampiran harus diunggah sebagai Private (centang Is Private)."))
    if doc.status != "Ditolak":
        _cek_tumpang(doc)


def _cek_tumpang(doc):
    lain = frappe.get_all(
        "HRIS Leave Request",
        filters={
            "employee": doc.employee, "docstatus": ["<", 2], "status": ["!=", "Ditolak"],
            "name": ["!=", doc.name or ""], "from_date": ["<=", doc.to_date], "to_date": [">=", doc.from_date],
        },
        pluck="name",
    )
    if lain:
        frappe.throw(_("Tanggal bertumpang tindih dengan permintaan lain: {0}").format(", ".join(lain)))


def sebelum_setujui(doc):
    if doc.status == "Ditolak":
        frappe.throw(_("Permintaan yang Ditolak tidak bisa disetujui. Ubah status ke Diajukan dulu."))
    t = _tipe(doc)
    if t.requires_doctor_letter and not doc.doctor_letter:
        frappe.throw(_("Jenis {0} mewajibkan Surat Dokter.").format(doc.leave_type))
    if t.requires_doctor_photo and not doc.doctor_photo:
        frappe.throw(_("Jenis {0} mewajibkan Foto dengan Dokter.").format(doc.leave_type))
    doc.status = "Disetujui"
    doc.approved_by = frappe.session.user


def _erp(doc):
    erp = frappe.db.get_value("HRIS Employee", doc.employee, "erpnext_employee")
    if not erp:
        frappe.throw(_("HRIS Employee {0} belum tertaut ke Employee ERPNext.").format(doc.employee))
    return erp


def _potret(wh):
    return {fn: (None if wh.get(fn) is None else str(wh.get(fn))) if fn in ("reviewed_on", "classified_on")
            else wh.get(fn) for fn in FIELD_PULIH}


def terapkan(doc):
    from hris.hris_payroll.services.period_lock import is_locked

    erp = _erp(doc)
    tanda = TANDA + doc.name
    whs = frappe.get_all(
        "HRIS Working Hour",
        filters={"employee": erp, "work_date": ["between", [doc.from_date, doc.to_date]]},
        fields=["name", "work_date", "status", "punch_count", "absence_class"],
        order_by="work_date asc",
    )
    ada = {str(w.work_date) for w in whs}
    pakai, lewat, potret = [], [], {}
    for i in range(doc.total_days):
        hari = str(add_days(doc.from_date, i))
        if hari not in ada:
            lewat.append(hari + ": belum ada Working Hour")
    for w in whs:
        hari = str(w.work_date)
        if is_locked(erp, w.work_date):
            lewat.append(hari + ": periode gaji Final")
            continue
        if (w.punch_count or 0) > 0 or w.status in ("Hadir", "Tidak Lengkap"):
            lewat.append(hari + ": ada tap (dianggap Hadir)")
            continue
        if w.status != "Tidak Hadir":
            lewat.append(hari + ": status " + (w.status or "-"))
            continue
        if w.absence_class:
            lewat.append(hari + ": sudah diklasifikasi " + w.absence_class)
            continue
        wh = frappe.get_doc("HRIS Working Hour", w.name)
        potret[w.name] = _potret(wh)
        wh.absence_class = doc.absence_class
        wh.has_doctor_note = 1 if doc.doctor_letter else 0
        wh.has_doctor_photo = 1 if doc.doctor_photo else 0
        wh.has_supervisor_instruction = 1 if doc.supervisor_instruction else 0
        wh.annual_leave_exhausted = _habis(doc, erp, w.work_date)
        wh.absence_note = tanda
        wh.save()
        pakai.append(hari)
    log = "Diterapkan (%d): %s" % (len(pakai), ", ".join(pakai) or "-")
    if lewat:
        log += "\nDilewati (%d):\n- %s" % (len(lewat), "\n- ".join(lewat))
    doc.db_set("restore_data", json.dumps(potret))
    perbarui_saldo(doc)
    doc.db_set("apply_log", log)
    frappe.msgprint(log.replace("\n", "<br>"), title=_("Hasil Penerapan"))
    return pakai, lewat


def batalkan(doc):
    from hris.hris_payroll.services.period_lock import is_locked

    erp = _erp(doc)
    tanda = TANDA + doc.name
    potret = json.loads(doc.restore_data or "{}")
    pulih, lewat = [], []
    for nama, asal in potret.items():
        w = frappe.db.get_value("HRIS Working Hour", nama, ["work_date", "absence_note"], as_dict=True)
        if not w:
            lewat.append(nama + ": Working Hour sudah tidak ada")
            continue
        hari = str(w.work_date)
        if w.absence_note != tanda:
            lewat.append(hari + ": sudah diubah HRD sesudah disetujui")
            continue
        if is_locked(erp, w.work_date):
            lewat.append(hari + ": periode gaji Final")
            continue
        wh = frappe.get_doc("HRIS Working Hour", nama)
        for fn, v in asal.items():
            wh.set(fn, v)
        wh.save()
        pulih.append(hari)
    doc.db_set("status", "Dibatalkan")
    perbarui_saldo(doc)
    log = "Dikembalikan (%d): %s" % (len(pulih), ", ".join(pulih) or "-")
    if lewat:
        log += "\nTidak dikembalikan: " + "; ".join(lewat)
    doc.db_set("apply_log", (doc.apply_log or "") + "\n--- Dibatalkan ---\n" + log)
    frappe.msgprint(log.replace("\n", "<br>"), title=_("Pembatalan"))
    return pulih, lewat


def seed_jenis():
    """Jenis awal (aman diulang). Dijalankan sekali lewat bench execute."""
    data = [
        ("Cuti Tahunan", "Cuti", 0, 0, 1),
        ("Cuti Khusus", "Cuti", 0, 0, 0),
        ("Sakit", "Sakit", 1, 1, 0),
        ("Izin", "Izin", 0, 0, 0),
    ]
    for nama, kelas, surat, foto, kuota in data:
        if frappe.db.exists("HRIS Leave Type", nama):
            print("sudah ada:", nama)
            continue
        frappe.get_doc({
            "doctype": "HRIS Leave Type", "leave_type_name": nama, "absence_class": kelas, "is_active": 1,
            "requires_doctor_letter": surat, "requires_doctor_photo": foto, "uses_annual_quota": kuota,
        }).insert(ignore_permissions=True)
        print("dibuat:", nama)
    frappe.db.commit()


def cek_ganti_bukti(doc):
    """Dokumen Disetujui: lampiran boleh diganti, tidak boleh dikosongkan bila wajib."""
    if doc.status != "Disetujui":
        frappe.throw(_("Lampiran hanya bisa diganti pada permintaan yang Disetujui."))
    for fn in FIELD_BUKTI:
        v = doc.get(fn)
        if v and not v.startswith("/private/"):
            frappe.throw(_("Lampiran harus diunggah sebagai Private (centang Is Private)."))
    t = _tipe(doc)
    if t.requires_doctor_letter and not doc.doctor_letter:
        frappe.throw(_("Surat Dokter wajib untuk jenis {0}; ganti dengan berkas baru, jangan dikosongkan.").format(doc.leave_type))
    if t.requires_doctor_photo and not doc.doctor_photo:
        frappe.throw(_("Foto dengan Dokter wajib untuk jenis {0}; ganti dengan berkas baru, jangan dikosongkan.").format(doc.leave_type))


def sinkron_bukti(doc):
    """Samakan centang bukti di Working Hour yang diterapkan permintaan ini."""
    from hris.hris_payroll.services.period_lock import is_locked

    erp = _erp(doc)
    surat = 1 if doc.doctor_letter else 0
    foto = 1 if doc.doctor_photo else 0
    for w in frappe.get_all("HRIS Working Hour", filters={"employee": erp, "absence_note": TANDA + doc.name},
                            fields=["name", "work_date", "has_doctor_note", "has_doctor_photo"]):
        if (w.has_doctor_note or 0) == surat and (w.has_doctor_photo or 0) == foto:
            continue
        if is_locked(erp, w.work_date):
            frappe.msgprint(_("{0}: periode Final, centang bukti tidak diubah.").format(w.work_date))
            continue
        wh = frappe.get_doc("HRIS Working Hour", w.name)
        wh.has_doctor_note = surat
        wh.has_doctor_photo = foto
        wh.save()


def isi_dari_cuti(wh, method=None):
    """doc_events HRIS Working Hour.before_validate.

    Bila Working Hour Tidak Hadir tanpa tap dan belum diklasifikasi, dan ada Leave Request
    Disetujui yang mencakup tanggalnya, terapkan cuti itu (dengan potret untuk cancel).
    """
    if wh.absence_class or wh.status != "Tidak Hadir" or (wh.punch_count or 0) > 0:
        return
    if not wh.employee or not wh.work_date:
        return
    if not frappe.db.table_exists("HRIS Leave Request"):
        return
    rows = frappe.db.sql(
        """select lr.name from `tabHRIS Leave Request` lr
           join `tabHRIS Employee` e on e.name = lr.employee
           where e.erpnext_employee = %s and lr.docstatus = 1 and lr.status = 'Disetujui'
             and lr.from_date <= %s and lr.to_date >= %s
           order by lr.creation desc limit 1""",
        (wh.employee, wh.work_date, wh.work_date),
    )
    if not rows:
        return
    lr = frappe.get_doc("HRIS Leave Request", rows[0][0])
    potret = json.loads(lr.restore_data or "{}")
    if wh.name and wh.name not in potret:
        potret[wh.name] = _potret(wh)
        frappe.db.set_value("HRIS Leave Request", lr.name, "restore_data", json.dumps(potret),
                            update_modified=False)
    wh.absence_class = lr.absence_class
    wh.has_doctor_note = 1 if lr.doctor_letter else 0
    wh.has_doctor_photo = 1 if lr.doctor_photo else 0
    wh.has_supervisor_instruction = 1 if lr.supervisor_instruction else 0
    wh.annual_leave_exhausted = _habis(lr, wh.employee, wh.work_date)
    wh.absence_note = TANDA + lr.name



# G4b: saldo cuti tahunan. SEMENTARA: 12 hari per tahun kalender, sisa hangus; pembagian menunggu HRD.
JATAH_DEFAULT = 12


def terpakai_jatah(employee, tahun):
    """Hari kerja (Working Hour) yang diterapkan Cuti Tahunan dalam jatah pada tahun itu."""
    erp = frappe.db.get_value("HRIS Employee", employee, "erpnext_employee")
    if not erp:
        return 0
    return frappe.db.sql(
        """select count(*) from `tabHRIS Working Hour` w
           where w.employee = %s and year(w.work_date) = %s and ifnull(w.annual_leave_exhausted, 0) = 0
             and w.absence_note in (
                 select concat('Leave Request ', lr.name) from `tabHRIS Leave Request` lr
                 join `tabHRIS Leave Type` t on t.name = lr.leave_type
                 where lr.employee = %s and lr.docstatus = 1 and t.uses_annual_quota = 1)""",
        (erp, int(tahun), employee),
    )[0][0]


def jatah(employee, tahun):
    v = frappe.db.get_value("HRIS Leave Balance", {"employee": employee, "year": int(tahun)}, "allocated") \
        if frappe.db.table_exists("HRIS Leave Balance") else None
    return JATAH_DEFAULT if v is None else v


def sisa_jatah(employee, tahun):
    return jatah(employee, tahun) - terpakai_jatah(employee, tahun)


def _habis(lr, erp, tanggal):
    if lr.annual_quota_exhausted:
        return 1
    if not _tipe(lr).uses_annual_quota:
        return 0
    return 1 if sisa_jatah(lr.employee, getdate(tanggal).year) <= 0 else 0


def perbarui_saldo(doc):
    """Simpan ulang Leave Balance tahun yang tersentuh permintaan ini (bila ada)."""
    if not _tipe(doc).uses_annual_quota or not frappe.db.table_exists("HRIS Leave Balance"):
        return
    for th in range(getdate(doc.from_date).year, getdate(doc.to_date).year + 1):
        nama = frappe.db.get_value("HRIS Leave Balance", {"employee": doc.employee, "year": th})
        if nama:
            frappe.get_doc("HRIS Leave Balance", nama).save(ignore_permissions=True)
