"""Uji gaji Harian pokok + insentif dan aturan Sakit lengkap (G1). Tanpa data: fungsi murni.

Jalankan: bench --site hris-uji.local execute hris.hris_payroll.tests.uji_gaji_harian.jalankan
"""

from hris.hris_attendance.services.absence_rule import dibayar_harian, dipotong
from hris.hris_payroll.services.payroll_slip import hitung_komponen

hasil = []


def cek(nama, kondisi, info=""):
    hasil.append(bool(kondisi))
    print(("OK     " if kondisi else "GAGAL  ") + nama + ("" if kondisi or not info else "  " + str(info)))


def _hari(status="Hadir", **kw):
    b = {"status": status, "scheduled_hours": 8, "late_deduction_hours": 0, "early_leave_deduction_hours": 0,
         "overtime_minutes": 0, "absence_deducted": 0, "absence_class": "", "work_date": "2030-01-01"}
    b.update(kw)
    return b


def _jumlah(h, nama):
    return sum(k["jumlah"] for k in h["komponen"] if k["nama"] == nama)


def jalankan():
    hasil.clear()
    # aturan potong
    cek("A1 Sakit surat+foto tidak dipotong", dipotong("Sakit", 1, 0, 0, 0, ada_foto_dokter=1) == 0)
    cek("A2 Sakit surat tanpa foto dipotong", dipotong("Sakit", 1, 0, 0, 0, ada_foto_dokter=0) == 1)
    cek("A3 Sakit foto tanpa surat dipotong", dipotong("Sakit", 0, 0, 0, 0, ada_foto_dokter=1) == 1)
    cek("A4 Sakit tanpa keduanya dipotong", dipotong("Sakit", 0, 0, 0, 0, ada_foto_dokter=0) == 1)
    cek("A5 foto tidak diberikan: perilaku lama", dipotong("Sakit", 1) == 0 and dipotong("Sakit", 0) == 1)
    cek("A6 Cuti, Izin, Mangkir tetap", dipotong("Cuti") == 0 and dipotong("Cuti", cuti_tahunan_habis=1) == 1
        and dipotong("Izin", 0, 1) == 0 and dipotong("Mangkir") == 1)
    cek("B1 dibayar_harian Cuti = pokok saja", dibayar_harian("Cuti", 0) == (1, 0))
    cek("B2 dibayar_harian Sakit lengkap = pokok+insentif", dibayar_harian("Sakit", 0) == (1, 1))
    cek("B3 dibayar_harian dipotong/Izin/Mangkir = tidak", dibayar_harian("Cuti", 1) == (0, 0)
        and dibayar_harian("Sakit", 1) == (0, 0) and dibayar_harian("Izin", 0) == (0, 0)
        and dibayar_harian("Mangkir", 1) == (0, 0) and dibayar_harian("", 0) == (0, 0))

    # slip Harian: pokok 80.000, insentif 20.000; 4 hadir, 1 cuti, 1 sakit lengkap
    baris = [_hari() for _ in range(4)] + [
        _hari("Tidak Hadir", absence_class="Cuti", absence_deducted=0),
        _hari("Tidak Hadir", absence_class="Sakit", absence_deducted=0),
    ]
    h = hitung_komponen("Harian", 80000, baris, insentif=20000)
    cek("S1 tanpa galat", not h.get("error"), h.get("error"))
    cek("S2 upah pokok 6 hari = 480.000", _jumlah(h, "Upah Harian") == 480000, _jumlah(h, "Upah Harian"))
    cek("S3 insentif 5 hari = 100.000", _jumlah(h, "Insentif Harian") == 100000, _jumlah(h, "Insentif Harian"))

    baris2 = baris + [
        _hari("Tidak Hadir", absence_class="Cuti", absence_deducted=1),
        _hari("Tidak Hadir", absence_class="Sakit", absence_deducted=1),
        _hari("Tidak Hadir", absence_class="Izin", absence_deducted=0),
        _hari("Tidak Hadir", absence_class="Mangkir", absence_deducted=1),
        _hari("Tidak Hadir"),
    ]
    h2 = hitung_komponen("Harian", 80000, baris2, insentif=20000)
    cek("S4 cuti habis, sakit tidak lengkap, izin, mangkir, tanpa kelas tidak dibayar",
        _jumlah(h2, "Upah Harian") == 480000 and _jumlah(h2, "Insentif Harian") == 100000)

    h3 = hitung_komponen("Harian", 80000, [_hari(), _hari()], insentif=0)
    cek("S5 insentif 0: tanpa baris insentif", _jumlah(h3, "Insentif Harian") == 0 and _jumlah(h3, "Upah Harian") == 160000)
    h3b = hitung_komponen("Harian", 80000, [_hari(), _hari()])
    cek("S6 tanpa argumen insentif: sama dengan lama", _jumlah(h3b, "Upah Harian") == 160000)

    # Tidak Lengkap Dihitung Hadir ikut upah dan insentif
    h4 = hitung_komponen("Harian", 80000, [_hari(), _hari("Tidak Lengkap", incomplete_outcome="Dihitung Hadir")], insentif=20000)
    cek("S7 Tidak Lengkap Dihitung Hadir dapat pokok+insentif",
        _jumlah(h4, "Upah Harian") == 160000 and _jumlah(h4, "Insentif Harian") == 40000)

    # dasar lembur dan potongan = pokok + insentif: 100.000 / 8 jam = 12.500
    h5 = hitung_komponen("Harian", 80000, [_hari(overtime_minutes=120, late_deduction_hours=1)], insentif=20000, pengali=1.0)
    cek("S8 lembur 2 jam = 25.000", _jumlah(h5, "Lembur") == 25000, _jumlah(h5, "Lembur"))
    cek("S9 potongan telat 1 jam = 12.500", _jumlah(h5, "Potongan Telat") == 12500, _jumlah(h5, "Potongan Telat"))
    h6 = hitung_komponen("Harian", 80000, [_hari(overtime_minutes=120)], insentif=0, pengali=1.0)
    cek("S10 lembur tanpa insentif = 20.000", _jumlah(h6, "Lembur") == 20000)

    # Bulanan tidak berubah
    hb = hitung_komponen("Bulanan", 3000000, [_hari() for _ in range(25)], insentif=50000)
    cek("S11 Bulanan mengabaikan insentif", _jumlah(hb, "Gaji Pokok") == 3000000 and _jumlah(hb, "Insentif Harian") == 0)
    print("HASIL: OK %d, GAGAL %d" % (hasil.count(True), hasil.count(False)))
