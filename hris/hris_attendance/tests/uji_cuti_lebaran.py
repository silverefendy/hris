"""Uji cuti bersama Lebaran (tahap 2). Semua perubahan di-rollback.

    bench --site hris-uji.local execute hris.hris_attendance.tests.uji_cuti_lebaran.jalankan
"""
import frappe
from frappe.utils import getdate

from hris.hris_attendance.services import cuti_lebaran as cl_mod
from hris.hris_attendance.services import saldo_cuti as sc

gagal = 0
ST = "HRIS Attendance Settings"
WH = "HRIS Working Hour"


def cek(kode, uraian, ok, info=""):
    global gagal
    if not ok:
        gagal += 1
    print(("OK     " if ok else "GAGAL  ") + kode + " " + uraian + (("  |  " + str(info)) if info != "" else ""))


def _cari_karyawan():
    for e in frappe.get_all("HRIS Employee", filters={"status": "Aktif", "erpnext_employee": ["is", "set"]},
                            fields=["name", "erpnext_employee"], limit_page_length=50):
        if not frappe.db.exists("HRIS Leave Request", {"employee": e.name, "docstatus": ["<", 2],
                                                       "to_date": [">=", "2027-01-01"]}) \
                and not frappe.db.exists(WH, {"employee": e.erpnext_employee, "work_date": [">=", "2027-01-01"]}):
            return e
    return None


def _wh(erp, hari, status="Tidak Hadir", tap=0):
    d = frappe.get_doc({"doctype": WH, "employee": erp, "work_date": hari, "status": status, "punch_count": tap})
    d.flags.from_calculation = True
    d.insert(ignore_permissions=True)
    return d


def _nilai(nama):
    v = frappe.db.get_value(WH, nama, ["absence_class", "annual_leave_exhausted", "absence_deducted"])
    return (v[0] or "", int(v[1] or 0), int(v[2] or 0))


def run():
    global gagal
    gagal = 0
    frappe.set_user("Administrator")
    asli = cl_mod._hari_kerja
    # Jadwal dibuat pasti: Senin sampai Sabtu.
    cl_mod._hari_kerja = lambda erp, hari: getdate(hari).weekday() < 6
    try:
        _uji()
    except Exception:
        gagal += 1
        print("GAGAL  galat tak terduga:\n" + frappe.get_traceback())
    finally:
        cl_mod._hari_kerja = asli
        frappe.db.rollback()
        frappe.clear_messages()
    print()
    print("SEMUA LULUS" if gagal == 0 else "ADA YANG GAGAL: %d" % gagal)


jalankan = run


def _uji():
    e = _cari_karyawan()
    cek("L0", "ada karyawan uji", bool(e), e and e.name)
    if not e:
        return
    for f, v in (("annual_leave_accrual_enabled", 1), ("annual_leave_start_year", 2027),
                 ("annual_leave_accrual_day", 26), ("annual_leave_carry_day", 26),
                 ("annual_leave_carry_month", 3), ("annual_leave_min_months", 12),
                 ("annual_leave_allow_negative", 0)):
        frappe.db.set_single_value(ST, f, v)
    frappe.db.sql("update `tabHRIS Collective Leave` set docstatus = 2 where year >= 2027 and docstatus = 1")
    frappe.db.delete("HRIS Leave Balance", {"employee": e.name, "year": [">=", 2027]})
    frappe.db.set_value("HRIS Employee", e.name, "date_of_joining", "2020-01-01")
    erp = e.erpnext_employee

    w1 = _wh(erp, "2027-03-08")
    c = frappe.get_doc({"doctype": "HRIS Collective Leave", "title": "Uji Lebaran",
                        "from_date": "2027-03-08", "to_date": "2027-03-13", "days": 6})
    c.insert()
    c.submit()
    cek("L1", "Working Hour lama diisi saat submit: Cuti, dibayar", _nilai(w1.name) == ("Cuti", 0, 0), _nilai(w1.name))
    w2, w3 = _wh(erp, "2027-03-09"), _wh(erp, "2027-03-10")
    cek("L2", "hari ke-2 masih dalam saldo", _nilai(w2.name) == ("Cuti", 0, 0), _nilai(w2.name))
    cek("L3", "hari ke-3 saldo habis: dipotong", _nilai(w3.name) == ("Cuti", 1, 1), _nilai(w3.name))
    w4 = _wh(erp, "2027-03-11", "Hadir", 2)
    cek("L4", "yang masuk tidak diklasifikasi", _nilai(w4.name)[0] == "", _nilai(w4.name))
    s = sc.saldo(e.name, 2027, per="2027-03-20")
    cek("L5", "hari masuk tidak memotong saldo: 5 hari", s.terpakai + s.ditahan == 5, (s.terpakai, s.ditahan))
    c.cancel()
    cl_mod.batalkan(c.name)
    cek("L6", "cancel mengosongkan klasifikasi", _nilai(w3.name) == ("", 0, 0), _nilai(w3.name))
    frappe.db.set_single_value(ST, "annual_leave_accrual_enabled", 0)
    w6 = _wh(erp, "2027-03-12")
    cek("L7", "saklar mati: tidak diisi", _nilai(w6.name)[0] == "", _nilai(w6.name))
