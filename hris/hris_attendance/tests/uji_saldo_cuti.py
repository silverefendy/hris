"""Uji G4b-2 saldo cuti dua lapis, Cuti Bersama, dan T2. Semua perubahan di-rollback.

    bench --site hris-uji.local execute hris.hris_attendance.tests.uji_saldo_cuti.jalankan
"""
import frappe
from frappe.utils import add_days, getdate, today

from hris.hris_attendance.services import saldo_cuti as sc
from hris.hris_payroll.services.period_lock import is_locked

gagal = 0


def cek(kode, uraian, ok, info=""):
    global gagal
    if not ok:
        gagal += 1
    print(("OK     " if ok else "GAGAL  ") + kode + " " + uraian + (("  |  " + str(info)) if info else ""))


def cari_dua_hari():
    rows = frappe.db.sql("""
        select w.name, w.work_date, w.employee, e.name as hris from `tabHRIS Working Hour` w
        join `tabHRIS Employee` e on e.erpnext_employee = w.employee
        where w.status = 'Tidak Hadir' and ifnull(w.absence_class, '') = '' and ifnull(w.punch_count, 0) = 0
        order by year(w.work_date) desc, w.employee, w.work_date limit 3000""", as_dict=True)
    per = {}
    for r in rows:
        if is_locked(r.employee, r.work_date):
            continue
        dua = per.setdefault((r.hris, r.work_date.year), [])
        dua.append(r)
        if len(dua) == 2 and not sc.hari_cuti(r.hris, r.work_date.year) \
                and not sc.cuti_bersama(r.hris, r.work_date.year):
            return dua
    return None


def lr(hris, dari, sampai, submit=True):
    d = frappe.get_doc({"doctype": "HRIS Leave Request", "employee": hris, "leave_type": "Cuti Tahunan",
                        "from_date": dari, "to_date": sampai, "reason": "uji G4b-2"}).insert()
    if submit:
        d.submit()
    frappe.clear_messages()
    return d


def cb(th, dari, sampai, hari, kecuali_company=None):
    d = frappe.get_doc({"doctype": "HRIS Collective Leave", "title": "Uji CB", "from_date": dari, "to_date": sampai,
                        "days": hari, "exclude_companies": [{"company": kecuali_company}] if kecuali_company else []})
    d.insert()
    d.submit()
    frappe.clear_messages()
    return d


def rentang_kosong(erp, mulai, panjang):
    """Cari rentang `panjang` hari sesudah `mulai` (tahun ini) tanpa Working Hour."""
    d = getdate(mulai)
    while d.year == getdate(mulai).year:
        akhir = add_days(d, panjang - 1)
        if akhir.year != d.year:
            return None
        if not frappe.db.exists("HRIS Working Hour", {"employee": erp, "work_date": ["between", [d, akhir]]}):
            return d, akhir
        d = add_days(d, 1)
    return None


def run():
    global gagal
    gagal = 0
    frappe.set_user("Administrator")
    try:
        _uji()
    except Exception:
        gagal += 1
        print("GAGAL  galat tak terduga:\n" + frappe.get_traceback())
    finally:
        frappe.db.rollback()
        frappe.clear_messages()
    print()
    print("SEMUA LULUS" if gagal == 0 else "ADA YANG GAGAL: %d" % gagal)


jalankan = run


def _uji():
    if frappe.get_meta("HRIS Attendance Settings").has_field("annual_leave_accrual_enabled"):
        # Uji ini memeriksa hitungan lama; di-rollback di akhir.
        frappe.db.set_single_value("HRIS Attendance Settings", "annual_leave_accrual_enabled", 0)
    dua = cari_dua_hari()
    cek("C1", "ada karyawan dengan 2 hari Tidak Hadir dalam satu tahun tanpa cuti", dua is not None,
        dua and [str(x.work_date) for x in dua])
    if not dua:
        return
    a, b = dua
    th = a.work_date.year
    cek("C2", "tanpa Leave Balance: jatah default 12", sc.jatah(a.hris, th) == 12)

    hlb = frappe.get_doc({"doctype": "HRIS Leave Balance", "employee": a.hris, "year": th, "allocated": 1}).insert()
    cek("C3", "Leave Balance baru: 0 / 0 / sisa 1", (hlb.used, hlb.held, hlb.remaining) == (0, 0, 1),
        (hlb.used, hlb.held, hlb.remaining))

    lr(a.hris, a.work_date, a.work_date)
    w1 = frappe.get_doc("HRIS Working Hour", a.name)
    cek("C4", "hari pertama dalam jatah", w1.absence_class == "Cuti" and not w1.annual_leave_exhausted)
    d2 = lr(b.hris, b.work_date, b.work_date)
    w2 = frappe.get_doc("HRIS Working Hour", b.name)
    cek("C5", "hari kedua melebihi jatah: bertanda habis", w2.annual_leave_exhausted == 1)

    s = sc.saldo(a.hris, th)
    cek("C6", "saldo: terpakai 2, sisa -1, rincian 2 baris Terpakai",
        s.terpakai == 2 and s.sisa == -1 and [r["status"] for r in s.rincian] == ["Terpakai", "Terpakai"],
        (s.terpakai, s.sisa, [r["status"] for r in s.rincian]))

    ok = False
    try:
        frappe.get_doc({"doctype": "HRIS Leave Balance", "employee": a.hris, "year": th, "allocated": 12}).insert()
    except Exception:
        ok = True
        frappe.clear_messages()
    cek("C7", "Leave Balance ganda ditolak", ok)

    d2.cancel()
    frappe.clear_messages()
    cek("C8", "cancel cuti kedua: terpakai 1", sc.saldo(a.hris, th).terpakai == 1)

    hlb.reload()  # Leave Balance sudah disimpan ulang oleh perbarui_saldo
    hlb.allocated = 12
    hlb.save()
    rk = rentang_kosong(a.employee, add_days(today(), 3), 3)
    if rk:
        d3 = lr(a.hris, rk[0], rk[1])
        s = sc.saldo(a.hris, rk[0].year)
        harap = sc.perkiraan_hari(d3)
        cek("C9", "cuti masa depan: Ditahan sesuai hari kerja jadwal",
            s.ditahan == harap and any(r["status"] == "Ditahan" for r in s.rincian), (s.ditahan, harap))
    else:
        cek("C9", "cuti masa depan (tidak ada rentang kosong tahun ini, dilewati)", True)

    sebelum = sc.saldo(a.hris, th)
    c1 = cb(th, "%s-01-01" % th, "%s-01-02" % th, 2)
    sesudah = sc.saldo(a.hris, th)
    cek("C10", "Cuti Bersama lewat: terpakai +2, baris Cuti Bersama ada",
        sesudah.terpakai == sebelum.terpakai + 2 and any(r["source_type"] == "Cuti Bersama" for r in sesudah.rincian),
        (sebelum.terpakai, sesudah.terpakai))
    cek("C10b", "jumlah karyawan aktif terkena tercatat", (c1.reload() or c1).affected_count > 0, c1.affected_count)

    comp = sc._emp(a.hris).get("company")
    if comp:
        cb(th, "%s-01-05" % th, "%s-01-07" % th, 3, kecuali_company=comp)
        cek("C11", "Cuti Bersama dengan Company dikecualikan: saldo tidak berubah",
            sc.saldo(a.hris, th).terpakai == sesudah.terpakai)
    else:
        cek("C11", "HRIS Employee tanpa company (dilewati)", True)

    rk2 = rentang_kosong(a.employee, add_days(today(), 10), 1)
    if rk2:
        dr = lr(a.hris, rk2[0], rk2[1], submit=False)
        sisa = sc.saldo(a.hris, rk2[0].year).sisa
        cek("C12", "Leave Request menampilkan sisa sebelum/sesudah",
            dr.annual_balance_before == sisa and dr.annual_balance_after == sisa - sc.perkiraan_hari(dr),
            (dr.annual_balance_before, dr.annual_balance_after))
    else:
        cek("C12", "sisa sebelum/sesudah (tidak ada tanggal kosong, dilewati)", True)

    w = frappe.db.sql("""select name, employee, work_date from `tabHRIS Working Hour`
        where status = 'Tidak Terjadwal' and punch_count = 1 order by work_date desc limit 50""", as_dict=True)
    w = next((x for x in w if not is_locked(x.employee, x.work_date)), None)
    if w:
        x = frappe.get_doc("HRIS Working Hour", w.name)
        x.save()
        cek("C13", "T2: lembur libur 1 tap (Tercatat 0) tidak diberi status", not x.holiday_ot_status,
            x.holiday_ot_status)
    else:
        cek("C13", "T2 (tidak ada data 1 tap, dilewati)", True)
