"""Uji G4a: porsi harian laporan biaya mengikuti slip (insentif, cuti/sakit Harian, lembur libur).

    bench --site hris-uji.local execute hris.hris_payroll.tests.uji_biaya_g4a.jalankan
"""
import frappe

from hris.hris_payroll.report.hris_biaya_tenaga_kerja import hris_biaya_tenaga_kerja as lap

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
    e = {"ins": 20000, "per_jam_libur": 15000}
    hadir = d(status="Hadir", scheduled_hours=8, overtime_minutes=60)
    v = lap._nilai_hari(h, hadir, 0, 1)
    cek("B1", "panggilan lama (tanpa ekstra) tidak berubah: 100.000 + 1 jam x 12.500", round(v) == 112500, v)
    v = lap._nilai_hari(h, hadir, 0, 1, e)
    cek("B2", "Harian Hadir: 120.000 + 1 jam x 15.000 = 135.000", round(v) == 135000, v)
    v = lap._nilai_hari(h, d(status="Tidak Hadir", absence_class="Cuti", absence_deducted=0), 0, 1, e)
    cek("B3", "Harian Cuti: pokok saja 100.000", round(v) == 100000, v)
    v = lap._nilai_hari(h, d(status="Tidak Hadir", absence_class="Sakit", absence_deducted=0), 0, 1, e)
    cek("B4", "Harian Sakit lengkap: 120.000", round(v) == 120000, v)
    v = lap._nilai_hari(h, d(status="Tidak Hadir", absence_class="Mangkir", absence_deducted=1), 0, 1, e)
    cek("B5", "Harian Mangkir: 0", round(v) == 0, v)
    libur = d(status="Tidak Terjadwal", holiday_ot_status="Disetujui", holiday_ot_approved_minutes=240, pengali_libur=2)
    v = lap._nilai_hari(h, libur, 0, 1, e)
    cek("B6", "Harian lembur libur: 4 jam x 15.000 x 2 = 120.000", round(v) == 120000, v)
    b = d(pay_type="Bulanan", base_amount=5200000, working_days=20)
    libur2 = d(status="Tidak Terjadwal", holiday_ot_status="Disetujui", holiday_ot_approved_minutes=360)
    v = lap._nilai_hari(b, libur2, 32500, 1)
    cek("B7", "Bulanan lembur libur: 6 jam x 32.500 x 1 = 195.000", round(v) == 195000, v)
    ber_shift = d(status="Hadir", scheduled_hours=8, overtime_minutes=60, holiday_ot_status="Disetujui",
                  holiday_ot_approved_minutes=480)
    v = lap._nilai_hari(h, ber_shift, 0, 1, e)
    cek("B8", "hari libur ber-shift: lembur biasa tidak dobel (120.000 + 8 x 15.000)", round(v) == 240000, v)
    v = lap._nilai_hari(b, d(status="Hadir", scheduled_hours=8, overtime_minutes=0), 32500, 1)
    cek("B9", "Bulanan Hadir tidak berubah: 5.200.000 / 20 = 260.000", round(v) == 260000, v)
