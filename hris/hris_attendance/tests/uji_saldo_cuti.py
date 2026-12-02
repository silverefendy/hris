"""Uji G4b saldo cuti tahunan. Semua perubahan di-rollback.

    bench --site hris-uji.local execute hris.hris_attendance.tests.uji_saldo_cuti.jalankan
"""
import frappe

from hris.hris_attendance.services import leave_request as svc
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
        order by w.employee, w.work_date limit 3000""", as_dict=True)
    per = {}
    for r in rows:
        if is_locked(r.employee, r.work_date):
            continue
        k = (r.hris, r.work_date.year)
        per.setdefault(k, []).append(r)
        if len(per[k]) == 2 and svc.terpakai_jatah(r.hris, r.work_date.year) == 0:
            return per[k]
    return None


def setujui(hris, tgl):
    d = frappe.get_doc({"doctype": "HRIS Leave Request", "employee": hris, "leave_type": "Cuti Tahunan",
                        "from_date": tgl, "to_date": tgl, "reason": "uji G4b"}).insert()
    d.submit()
    frappe.clear_messages()
    return d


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
    dua = cari_dua_hari()
    cek("C1", "ada karyawan dengan 2 hari Tidak Hadir tanpa cuti tahunan", dua is not None,
        dua and [str(x.work_date) for x in dua])
    if not dua:
        return
    a, b = dua
    th = a.work_date.year
    cek("C2", "tanpa Leave Balance: jatah default 12", svc.jatah(a.hris, th) == 12, svc.jatah(a.hris, th))

    hlb = frappe.get_doc({"doctype": "HRIS Leave Balance", "employee": a.hris, "year": th, "allocated": 1}).insert()
    cek("C3", "Leave Balance baru: terpakai 0, sisa 1", hlb.used == 0 and hlb.remaining == 1, (hlb.used, hlb.remaining))

    setujui(a.hris, a.work_date)
    w1 = frappe.get_doc("HRIS Working Hour", a.name)
    cek("C4", "hari pertama dalam jatah: tidak bertanda habis",
        w1.absence_class == "Cuti" and not w1.annual_leave_exhausted, (w1.absence_class, w1.annual_leave_exhausted))

    d2 = setujui(b.hris, b.work_date)
    w2 = frappe.get_doc("HRIS Working Hour", b.name)
    cek("C5", "hari kedua melebihi jatah: bertanda Cuti Tahunan Habis", w2.annual_leave_exhausted == 1,
        w2.annual_leave_exhausted)

    hlb.reload()
    cek("C6", "Leave Balance diperbarui otomatis: terpakai 1, sisa 0", hlb.used == 1 and hlb.remaining == 0,
        (hlb.used, hlb.remaining))

    ok = False
    try:
        frappe.get_doc({"doctype": "HRIS Leave Balance", "employee": a.hris, "year": th, "allocated": 12}).insert()
    except Exception:
        ok = True
        frappe.clear_messages()
    cek("C7", "Leave Balance ganda (karyawan + tahun) ditolak", ok)

    d2.cancel()
    frappe.clear_messages()
    hlb.reload()
    cek("C8", "cancel cuti: saldo tetap terpakai 1 (hari habis tidak dihitung)", hlb.used == 1, hlb.used)
