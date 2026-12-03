"""Uji: laporan biaya Harian mengikuti toggle HRIS Daily Incentive Rule.

    bench --site hris-uji.local execute hris.hris_payroll.tests.uji_biaya_toggle.jalankan
"""
import frappe

from hris.hris_payroll.report.hris_biaya_tenaga_kerja import hris_biaya_tenaga_kerja as lap
from hris.hris_payroll.services.payroll_slip import ATURAN_INSENTIF_AWAL

gagal = 0


def cek(kode, uraian, ok, info=""):
    global gagal
    if not ok:
        gagal += 1
    print(("OK     " if ok else "GAGAL  ") + kode + " " + uraian + (("  |  " + str(info)) if info else ""))


def run():
    global gagal
    gagal = 0
    try:
        _uji()
    except Exception:
        gagal += 1
        print("GAGAL  galat tak terduga:\n" + frappe.get_traceback())
    print()
    print("SEMUA LULUS" if gagal == 0 else "ADA YANG GAGAL: %d" % gagal)


jalankan = run


def _uji():
    d = frappe._dict
    h = d(pay_type="Harian", base_amount=100000, working_days=20)

    def e(**kw):
        a = dict(ATURAN_INSENTIF_AWAL)
        a.update(kw)
        return {"ins": 20000, "per_jam_libur": 15000, "aturan": a}

    hadir = d(status="Hadir", scheduled_hours=8, overtime_minutes=60)
    telat = d(status="Hadir", scheduled_hours=8, overtime_minutes=0, late_deduction_hours=1)
    cuti = d(status="Tidak Hadir", absence_class="Cuti", absence_deducted=0)
    sakit = d(status="Tidak Hadir", absence_class="Sakit", absence_deducted=0)
    mangkir = d(status="Tidak Hadir", absence_class="Mangkir", absence_deducted=1)
    izin = d(status="Tidak Hadir", absence_class="Izin", absence_deducted=1)
    def v(r, a):
        return round(lap._nilai_hari(h, r, 0, 1, a))

    cek("T1", "nilai awal Hadir = G4a 135.000", v(hadir, e()) == 135000, v(hadir, e()))
    cek("T2", "nilai awal Cuti = pokok 100.000", v(cuti, e()) == 100000, v(cuti, e()))
    cek("T3", "nilai awal Sakit lengkap = 120.000", v(sakit, e()) == 120000, v(sakit, e()))
    cek("T4", "nilai awal Mangkir = 0", v(mangkir, e()) == 0, v(mangkir, e()))
    cek("T5", "Cuti ON = 120.000", v(cuti, e(pay_on_cuti=1)) == 120000, v(cuti, e(pay_on_cuti=1)))
    cek("T6", "Sakit OFF = 100.000", v(sakit, e(pay_on_sakit=0)) == 100000, v(sakit, e(pay_on_sakit=0)))
    cek("T7", "Telat OFF: hari telat tanpa insentif = 100.000", v(telat, e(pay_on_telat=0)) == 100000, v(telat, e(pay_on_telat=0)))
    cek("T8", "Mangkir ON: insentif saja 20.000", v(mangkir, e(pay_on_mangkir=1)) == 20000, v(mangkir, e(pay_on_mangkir=1)))
    cek("T9", "Izin ON: insentif saja 20.000", v(izin, e(pay_on_izin=1)) == 20000, v(izin, e(pay_on_izin=1)))
    cek("T10", "aturan None = jalur G4a lama (Cuti 100.000)",
        round(lap._nilai_hari(h, cuti, 0, 1, {"ins": 20000, "per_jam_libur": 15000, "aturan": None})) == 100000)
    b = d(pay_type="Bulanan", base_amount=5200000, working_days=20)
    cek("T11", "Bulanan tidak terpengaruh toggle", round(lap._nilai_hari(b, hadir, 32500, 1, e(pay_on_telat=0))) ==
        round(lap._nilai_hari(b, hadir, 32500, 1)))
