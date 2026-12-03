import frappe

from hris.hris_payroll.services.payroll_summary import ambil_data

SEMUA = ("pay_on_cuti", "pay_on_izin", "pay_on_sakit", "pay_on_mangkir", "pay_on_telat", "pay_on_pulang_cepat")
ON = {k: 1 for k in SEMUA}
OFF = {"pay_on_cuti": 0, "pay_on_izin": 0, "pay_on_sakit": 0, "pay_on_mangkir": 0, "pay_on_telat": 1, "pay_on_pulang_cepat": 1}


def _total(periode, employee):
    d = ambil_data(mode="Per Periode", periode=periode, employee=employee, semua=1)
    return d["total"]["per_komponen"], d["jumlah_baris"]


def _atur(nilai):
    kolom = ", ".join("`{0}`=%s".format(k) for k in SEMUA)
    frappe.db.sql("update `tabHRIS Pay Component` set " + kolom, tuple(nilai[k] for k in SEMUA))


# Uji invarian pada data nyata (selalu di-rollback):
# - awal (baseline) harus sama dengan semua-OFF untuk komponen Per Hari Hadir
# - awal (baseline) harus sama dengan semua-ON untuk komponen Per Bulan / Per Slip
def jalankan(periode=None, employee=None):
    if not periode:
        periode = frappe.db.get_value("HRIS Payroll Period", {}, "name", order_by="period_start desc")
        if not periode:
            print("Tidak ada HRIS Payroll Period, uji dilewati.")
            return
        print("Periode bawaan:", periode)
    frappe.set_user("Administrator")
    basis = {r.name: r.payment_basis for r in frappe.get_all("HRIS Pay Component", fields=["name", "payment_basis"])}
    try:
        s0, n = _total(periode, employee)
        _atur(ON)
        s1, _n1 = _total(periode, employee)
        _atur(OFF)
        s2, _n2 = _total(periode, employee)
    finally:
        frappe.db.rollback()
    lulus = 0
    for kode in sorted(s0):
        harap = s2.get(kode) if basis.get(kode) == "Per Hari Hadir" else s1.get(kode)
        ok = s0.get(kode) == harap
        lulus += 1 if ok else 0
        print("%s  %s (%s)  awal=%s semuaON=%s semuaOFF=%s" % (
            "LULUS" if ok else "GAGAL", kode, basis.get(kode), s0.get(kode), s1.get(kode), s2.get(kode)))
    print("Karyawan pada periode: %d" % n)
    print("HASIL: %d/%d komponen sesuai baseline" % (lulus, len(s0)))
