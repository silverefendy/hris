"""Uji G3b: baris Lembur Hari Libur di slip (fungsi murni hitung_komponen + pengali).

    bench --site hris-uji.local execute hris.hris_payroll.tests.uji_lembur_libur_slip.jalankan
"""
import frappe

from hris.hris_payroll.services import payroll_slip as ps

gagal = 0


def cek(kode, uraian, ok, info=""):
    global gagal
    if not ok:
        gagal += 1
    print(("OK     " if ok else "GAGAL  ") + kode + " " + uraian + (("  |  " + str(info)) if info else ""))


def hari(n, status="Hadir", jam=8, lembur=0):
    return [{"status": status, "scheduled_hours": jam, "late_deduction_hours": 0, "early_leave_deduction_hours": 0,
             "overtime_minutes": lembur, "absence_deducted": 0, "absence_class": "",
             "work_date": "2026-11-%02d" % (i + 2)} for i in range(n)]


def libur(status, menit, pengali=None, tgl="2026-11-29"):
    b = {"status": "Tidak Terjadwal", "scheduled_hours": 0, "overtime_minutes": 0, "work_date": tgl,
         "holiday_ot_status": status, "holiday_ot_approved_minutes": menit}
    if pengali:
        b["pengali_libur"] = pengali
    return b


def komp(h, nama):
    return next((float(k["jumlah"]) for k in h.get("komponen", []) if k["nama"] == nama), None)


def run():
    global gagal
    gagal = 0
    try:
        _uji()
    except Exception:
        gagal += 1
        print("GAGAL  galat tak terduga:\n" + frappe.get_traceback())
    finally:
        frappe.db.rollback()
    print()
    print("SEMUA LULUS" if gagal == 0 else "ADA YANG GAGAL: %d" % gagal)


jalankan = run


def _uji():
    dasar = ps.hitung_komponen("Bulanan", 5200000, hari(20))
    cek("S1", "slip tanpa lembur libur tidak berubah", komp(dasar, "Lembur Hari Libur") is None and not dasar.get("error"),
        [k["nama"] for k in dasar.get("komponen", [])])

    h = ps.hitung_komponen("Bulanan", 5200000, hari(20) + [libur("Disetujui", 360, 2)])
    cek("S2", "Bulanan: 6 jam x 32.500 x 2 = 390.000", komp(h, "Lembur Hari Libur") == 390000, komp(h, "Lembur Hari Libur"))
    cek("S3", "Bulanan: Gaji Pokok tidak berubah", komp(h, "Gaji Pokok") == komp(dasar, "Gaji Pokok"))

    h = ps.hitung_komponen("Bulanan", 5200000, hari(20) + [libur("Menunggu", 0)])
    cek("S4", "Menunggu tidak dibayar dan dicatat",
        komp(h, "Lembur Hari Libur") is None and any("belum ditinjau HRD" in c for c in h["catatan"]), h["catatan"][-1:])

    h = ps.hitung_komponen("Bulanan", 5200000, hari(20) + [libur("Ditolak", 0)])
    cek("S5", "Ditolak tidak dibayar", komp(h, "Lembur Hari Libur") is None)

    h = ps.hitung_komponen("Harian", 100000, hari(20) + [libur("Disetujui", 240)], insentif=20000)
    cek("S6", "Harian: 4 jam x (100.000+20.000)/8 x 1 = 60.000", komp(h, "Lembur Hari Libur") == 60000, komp(h, "Lembur Hari Libur"))
    cek("S7", "Harian: Upah Harian tidak berubah", komp(h, "Upah Harian") == 2000000, komp(h, "Upah Harian"))

    hl = hari(20) + [dict(hari(1, lembur=60)[0], work_date="2026-11-30", holiday_ot_status="Disetujui",
                          holiday_ot_approved_minutes=480)]
    h = ps.hitung_komponen("Bulanan", 5200000, hl)
    cek("S8", "hari libur ber-shift: lembur biasa tidak dihitung dobel",
        komp(h, "Lembur") is None and komp(h, "Lembur Hari Libur") is not None,
        (komp(h, "Lembur"), komp(h, "Lembur Hari Libur")))

    h = ps.hitung_komponen("Bulanan", 5200000, hari(20, lembur=60))
    cek("S9", "lembur hari kerja biasa tetap dibayar", (komp(h, "Lembur") or 0) > 0, komp(h, "Lembur"))

    b = [libur("Disetujui", 120)]
    ps._pasang_pengali_libur(ps.DEPT_AKAR, b)
    cek("S10", "pengali libur kosong di aturan = 1", float(b[0].get("pengali_libur") or 0) == 1, b[0].get("pengali_libur"))
