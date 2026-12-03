from hris.hris_payroll.services.komponen_slip import hitung_tunjangan, kategori_hari

D = ["2026-06-01", "2026-06-02", "2026-06-03", "2026-06-04", "2026-06-05"]
HEC = [{"name": "HEC-UJI", "status": "Berlaku", "amount": 0, "date_from": D[0], "date_to": D[4]}]


def _hari():
    return [
        {"tanggal": D[0], "kategori": "Hadir"},
        {"tanggal": D[1], "kategori": "Hadir", "telat": True},
        {"tanggal": D[2], "kategori": "Cuti"},
        {"tanggal": D[3], "kategori": "Izin"},
        {"tanggal": D[4], "kategori": "Mangkir"},
    ]


def _hh(pay_type, basis, nilai, **kw):
    return hitung_tunjangan(pay_type, basis, {"nilai": nilai, "berlaku": True}, HEC, D[0], D[4], kw.pop("hadir", []), **kw)["jumlah"]


def jalankan():
    kasus = [
        ("T1 lama tanpa hari_status", _hh("Harian", "Per Hari Hadir", 20000, hadir=D[:2]), 40000),
        ("T2 aturan awal", _hh("Harian", "Per Hari Hadir", 20000, hari_status=_hari(), aturan={}), 60000),
        ("T3 uang makan", _hh("Harian", "Per Hari Hadir", 20000, hari_status=_hari(), aturan={"pay_on_cuti": 0, "pay_on_telat": 0}), 20000),
        ("T4 transport", _hh("Harian", "Per Hari Hadir", 20000, hari_status=_hari(), aturan={"pay_on_cuti": 0, "pay_on_telat": 1}), 40000),
        ("T5 semua ON", _hh("Harian", "Per Hari Hadir", 20000, hari_status=_hari(), aturan={"pay_on_izin": 1, "pay_on_mangkir": 1}), 100000),
        ("T6 Bulanan per hari", _hh("Bulanan", "Per Hari Hadir", 20000, hari_status=_hari(), aturan={"pay_on_cuti": 0}), 40000),
        ("T7 Per Bulan proporsional", _hh("Bulanan", "Per Bulan", 500000, hari_status=_hari(), aturan={}), 300000),
        ("T8 Per Bulan tanpa hari_status", _hh("Bulanan", "Per Bulan", 500000), 500000),
        ("T9 Per Bulan semua ON", _hh("Bulanan", "Per Bulan", 500000, hari_status=_hari(), aturan={"pay_on_izin": 1, "pay_on_mangkir": 1}), 500000),
        ("T10a TL Per Hari", _hh("Harian", "Per Hari Hadir", 20000, hari_status=[{"tanggal": D[0], "kategori": "TL"}, {"tanggal": D[1], "kategori": "Hadir"}]), 20000),
        ("T10b TL Per Bulan", _hh("Bulanan", "Per Bulan", 500000, hari_status=[{"tanggal": D[0], "kategori": "TL"}, {"tanggal": D[1], "kategori": "Hadir"}]), 500000),
        ("K1 Hadir", kategori_hari({"status": "Hadir"}), "Hadir"),
        ("K2 TL Dihitung Hadir", kategori_hari({"status": "Tidak Lengkap", "incomplete_outcome": "Dihitung Hadir"}), "Hadir"),
        ("K3 TL Dihitung Tidak Hadir", kategori_hari({"status": "Tidak Lengkap", "incomplete_outcome": "Dihitung Tidak Hadir"}), "Mangkir"),
        ("K4 TL belum ditinjau", kategori_hari({"status": "Tidak Lengkap"}), "TL"),
        ("K5 Cuti tidak dipotong", kategori_hari({"status": "Tidak Hadir", "absence_class": "Cuti", "absence_deducted": 0}), "Cuti"),
        ("K6 Cuti dipotong", kategori_hari({"status": "Tidak Hadir", "absence_class": "Cuti", "absence_deducted": 1}), "Mangkir"),
        ("K7 Sakit lengkap", kategori_hari({"status": "Tidak Hadir", "absence_class": "Sakit", "absence_deducted": 0}), "Sakit"),
        ("K8 Sakit dipotong", kategori_hari({"status": "Tidak Hadir", "absence_class": "Sakit", "absence_deducted": 1}), "Mangkir"),
        ("K9 Izin", kategori_hari({"status": "Tidak Hadir", "absence_class": "Izin", "absence_deducted": 1}), "Izin"),
        ("K10 Lainnya dan kosong", (kategori_hari({"status": "Tidak Hadir", "absence_class": "Lainnya"}), kategori_hari({"status": "Tidak Hadir"})), ("Mangkir", "Mangkir")),
    ]
    lulus = 0
    for nama, nyata, harap in kasus:
        ok = nyata == harap
        lulus += 1 if ok else 0
        print("%s  %s  nyata=%s harapan=%s" % ("LULUS" if ok else "GAGAL", nama, nyata, harap))
    print("HASIL: %d/%d lulus" % (lulus, len(kasus)))
