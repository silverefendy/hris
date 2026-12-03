from hris.hris_payroll.services.payroll_slip import ATURAN_INSENTIF_AWAL, hitung_komponen


def _b(status="Hadir", **kw):
    r = {
        "status": status, "scheduled_hours": 8, "late_deduction_hours": 0, "early_leave_deduction_hours": 0,
        "overtime_minutes": 0, "absence_deducted": 0, "absence_class": "",
    }
    r.update(kw)
    return r


def _baris():
    return [
        _b(), _b(), _b(), _b(late_deduction_hours=1),
        _b("Tidak Hadir", absence_class="Cuti"),
        _b("Tidak Hadir", absence_class="Sakit"),
        _b("Tidak Hadir", absence_class="Izin", absence_deducted=1),
        _b("Tidak Hadir", absence_class="Mangkir", absence_deducted=1),
    ]


def _ins(aturan):
    h = hitung_komponen("Harian", 80000, _baris(), insentif=20000, aturan_insentif=aturan)
    return next((k for k in h["komponen"] if k["nama"] == "Insentif Harian"), {"jumlah": 0, "dasar": ""})


def _a(**kw):
    a = dict(ATURAN_INSENTIF_AWAL)
    a.update(kw)
    return a


def jalankan():
    kasus = [
        ("D1 aturan lama (None)", _ins(None)["jumlah"], 100000),
        ("D2 nilai awal = lama", _ins(_a())["jumlah"], 100000),
        ("D2b teks nilai awal", _ins(_a())["dasar"], "5 hari (Hadir + Sakit lengkap) x 20.000"),
        ("D3 Cuti ON", _ins(_a(pay_on_cuti=1))["jumlah"], 120000),
        ("D4 Telat OFF", _ins(_a(pay_on_telat=0))["jumlah"], 80000),
        ("D5 Sakit OFF", _ins(_a(pay_on_sakit=0))["jumlah"], 80000),
        ("D6 Izin dan Mangkir ON", _ins(_a(pay_on_izin=1, pay_on_mangkir=1))["jumlah"], 140000),
        ("D7 hanya Hadir", _ins(_a(pay_on_sakit=0))["jumlah"], 80000),
    ]
    lulus = 0
    for nama, nyata, harap in kasus:
        ok = nyata == harap
        lulus += 1 if ok else 0
        print("%s  %s  nyata=%s harapan=%s" % ("LULUS" if ok else "GAGAL", nama, nyata, harap))
    print("HASIL: %d/%d lulus" % (lulus, len(kasus)))
