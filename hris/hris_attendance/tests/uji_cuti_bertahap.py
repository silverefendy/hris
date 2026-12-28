"""Uji cuti bertahap. Semua perubahan di-rollback.

    bench --site hris-uji.local execute hris.hris_attendance.tests.uji_cuti_bertahap.jalankan
"""
from datetime import date

import frappe

from hris.hris_attendance.services import cuti_bertahap as cb
from hris.hris_attendance.services import saldo_cuti as sc

gagal = 0
ST = "HRIS Attendance Settings"


def cek(kode, uraian, ok, info=""):
    global gagal
    if not ok:
        gagal += 1
    print(("OK     " if ok else "GAGAL  ") + kode + " " + uraian + (("  |  " + str(info)) if info != "" else ""))


def run():
    global gagal
    gagal = 0
    frappe.set_user("Administrator")
    try:
        _murni()
        _database()
    except Exception:
        gagal += 1
        print("GAGAL  galat tak terduga:\n" + frappe.get_traceback())
    finally:
        frappe.db.rollback()
        frappe.clear_messages()
    print()
    print("SEMUA LULUS" if gagal == 0 else "ADA YANG GAGAL: %d" % gagal)


jalankan = run


def _murni():
    p = cb.tanggal_perolehan(2026, date(2025, 3, 10))
    cek("M1", "masuk 10 Mar 2025: perolehan pertama 26 Mar 2026", p[0] == date(2026, 3, 26), p[0])
    cek("M2", "tahun itu dapat 10 hari", len(p) == 10, len(p))
    p = cb.tanggal_perolehan(2027, date(2020, 1, 1))
    batas = date(2027, 3, 26)
    n = cb.tersedia([], p, 12, 8, batas, date(2027, 2, 26))
    cek("M3", "sisa 8 + 2 = 10 pada 26 Feb", n == 10, n)
    n = cb.tersedia([], p, 12, 8, batas, date(2027, 3, 27))
    cek("M4", "27 Mar: sisa lama hangus, tinggal 3", n == 3, n)
    _lp, _bp, kurang = cb.simulasi([date(2027, 3, 10)] * 6, p, 12, 0, batas)
    cek("M5", "tanpa sisa lama, Lebaran 6 hari: 4 potong gaji", len(kurang) == 4, len(kurang))


def _cari_karyawan():
    for e in frappe.get_all("HRIS Employee", filters={"status": "Aktif", "erpnext_employee": ["is", "set"]},
                            pluck="name", limit_page_length=50):
        if not frappe.db.exists("HRIS Leave Request", {"employee": e, "docstatus": ["<", 2],
                                                       "to_date": [">=", "2027-01-01"]}):
            return e
    return None


def _lr(emp):
    return frappe.get_doc({"doctype": "HRIS Leave Request", "employee": emp, "leave_type": "Cuti Tahunan",
                           "from_date": "2027-05-03", "to_date": "2027-05-05", "reason": "uji cuti bertahap"})


def _database():
    emp = _cari_karyawan()
    cek("D1", "ada karyawan uji", bool(emp), emp or "")
    if not emp:
        return
    for f, v in (("annual_leave_accrual_enabled", 1), ("annual_leave_start_year", 2027),
                 ("annual_leave_accrual_day", 26), ("annual_leave_carry_day", 26),
                 ("annual_leave_carry_month", 3), ("annual_leave_min_months", 12),
                 ("annual_leave_allow_negative", 0)):
        frappe.db.set_single_value(ST, f, v)
    frappe.db.sql("update `tabHRIS Collective Leave` set docstatus = 2 where year >= 2027 and docstatus = 1")
    frappe.db.delete("HRIS Leave Balance", {"employee": emp, "year": [">=", 2027]})
    frappe.db.set_value("HRIS Employee", emp, "date_of_joining", "2020-01-01")

    hlb = frappe.get_doc({"doctype": "HRIS Leave Balance", "employee": emp, "year": 2027, "allocated": 12,
                          "carry_manual": 1, "carry_opening": 8}).insert()
    s = sc.saldo(emp, 2027, per="2027-02-26")
    cek("D2", "per 26 Feb: sisa 10", s.sisa == 10, s.sisa)

    c = frappe.get_doc({"doctype": "HRIS Collective Leave", "title": "Uji Lebaran",
                        "from_date": "2027-03-10", "to_date": "2027-03-15", "days": 6})
    c.insert()
    c.submit()
    s = sc.saldo(emp, 2027, per="2027-04-26")
    cek("D3", "per 26 Apr: lama terpakai 6, hangus 2, sisa 4",
        (s.lama_terpakai, s.hangus, s.sisa) == (6, 2, 4), (s.lama_terpakai, s.hangus, s.sisa))

    d = _lr(emp).insert()
    hari = sc.perkiraan_hari(d)
    cek("D4", "cuti 3 Mei: sebelum 4, sesudah 4 - hari kerja",
        (d.annual_balance_before, d.annual_balance_after) == (4, 4 - hari),
        (d.annual_balance_before, d.annual_balance_after, hari))
    d.submit()
    cek("D5", "3 Mei belum habis", sc.habis(emp, "2027-05-03") == 0)
    s = sc.saldo(emp, 2028, per="2028-01-01")
    cek("D6", "sisa lama 2028 otomatis = 12 - cuti dari akrual", s.lama == 12 - hari, s.lama)
    hlb.reload()
    cek("D7", "Leave Balance menyimpan sisa lama 8", hlb.carry_opening == 8, hlb.carry_opening)

    d.cancel()
    frappe.db.set_value("HRIS Employee", emp, "date_of_joining", "2026-06-01")
    cek("D8", "belum 12 bulan pada 3 Mei 2027: habis", sc.habis(emp, "2027-05-03") == 1)

    frappe.db.set_value("HRIS Employee", emp, "date_of_joining", None)
    ditolak = False
    try:
        _lr(emp).insert()
    except frappe.ValidationError:
        ditolak = True
    cek("D9", "tanggal gabung kosong: pengajuan ditahan", ditolak)

    frappe.db.set_single_value(ST, "annual_leave_accrual_enabled", 0)
    s = sc.saldo(emp, 2027)
    cek("D10", "saklar mati: kembali ke hitungan lama", not s.get("bertahap") and s.jatah == 12, s.sisa)
