import frappe
from frappe.utils import getdate

from hris.hris_payroll.services.komponen_slip import kategori_hari
from hris.hris_payroll.services.payroll_summary import ambil_data
from hris.hris_payroll.services.tunjangan_slip import susun_tunjangan

KODE = "ZZ_UJI_TOGGLE"
NAMA = "Uji Toggle"
NOMINAL = 20000
HARI_KERJA_UJI = ("Hadir", "Tidak Lengkap", "Tidak Hadir")
SEMUA = ("pay_on_cuti", "pay_on_izin", "pay_on_sakit", "pay_on_mangkir", "pay_on_telat", "pay_on_pulang_cepat")
ON = {k: 1 for k in SEMUA}
DASAR = {"pay_on_cuti": 0, "pay_on_izin": 0, "pay_on_sakit": 0, "pay_on_mangkir": 0, "pay_on_telat": 1, "pay_on_pulang_cepat": 1}
KOLOM_WH = ["status", "scheduled_hours", "late_deduction_hours", "early_leave_deduction_hours", "overtime_minutes",
            "absence_deducted", "absence_class", "work_date", "incomplete_outcome"]


def _wh(erp, awal, akhir):
    return [dict(r) for r in frappe.get_all(
        "HRIS Working Hour", filters={"employee": erp, "work_date": ["between", [str(awal), str(akhir)]]}, fields=KOLOM_WH)]


def _harap(rows, nilai):
    n = 0
    for r in rows:
        if r.get("status") not in HARI_KERJA_UJI:
            continue
        kat = kategori_hari(r)
        if kat == "TL":
            continue
        if kat == "Hadir":
            telat = float(r.get("late_deduction_hours") or 0) > 0
            cepat = float(r.get("early_leave_deduction_hours") or 0) > 0
            if (telat and not nilai["pay_on_telat"]) or (cepat and not nilai["pay_on_pulang_cepat"]):
                continue
            n += 1
        elif nilai.get({"Cuti": "pay_on_cuti", "Izin": "pay_on_izin", "Sakit": "pay_on_sakit"}.get(kat, "pay_on_mangkir")):
            n += 1
    return n * NOMINAL


# Uji data nyata, selalu di-rollback. Membandingkan Payroll Summary, slip (susun_tunjangan), dan hitungan independen.
def jalankan(periode=None):
    if not periode:
        periode = frappe.db.get_value("HRIS Payroll Period", {}, "name", order_by="period_start desc")
        if not periode:
            print("Tidak ada HRIS Payroll Period, uji dilewati.")
            return
        print("Periode bawaan:", periode)
    frappe.set_user("Administrator")
    p = frappe.db.get_value("HRIS Payroll Period", periode, ["period_start", "period_end"], as_dict=True)
    awal, akhir = getdate(p.period_start), getdate(p.period_end)
    lulus = total = 0
    try:
        frappe.get_doc({"doctype": "HRIS Pay Component", "component_code": KODE, "component_name": NAMA,
                        "component_type": "Pendapatan", "is_active": 1, "payment_basis": "Per Hari Hadir"}).insert(ignore_permissions=True)
        data = ambil_data(mode="Per Periode", periode=periode, semua=1)
        karyawan = {}
        for b in data["baris"]:
            erp = frappe.db.get_value("HRIS Employee", b["employee"], "erpnext_employee")
            karyawan[b["employee"]] = {"erp": erp, "pay_type": b["pay_type"]}
            frappe.get_doc({"doctype": "HRIS Employee Component", "employee": b["employee"], "component": KODE,
                            "status": "Berlaku", "amount": NOMINAL, "is_active": 1, "date_from": str(awal), "date_to": str(akhir),
                            "reason": "Uji toggle (rollback)"}).insert(ignore_permissions=True)
        for nama, nilai in (("SEMUA ON", ON), ("DASAR (Telat/Cepat ON)", DASAR), ("TELAT OFF", dict(DASAR, pay_on_telat=0))):
            frappe.db.set_value("HRIS Pay Component", KODE, nilai)
            d = ambil_data(mode="Per Periode", periode=periode, semua=1)
            per_summary = {b["employee"]: (b["sel"].get(KODE) or {}).get("jumlah") for b in d["baris"]}
            for emp, info in karyawan.items():
                rows = _wh(info["erp"], awal, akhir) if info["erp"] else []
                harap = _harap(rows, nilai)
                slip = susun_tunjangan(frappe._dict(name=emp), info["pay_type"], awal, akhir, rows, None)
                jumlah_slip = next((k["jumlah"] for k in slip["komponen"] if k["nama"] == NAMA), 0)
                jumlah_sum = per_summary.get(emp) or 0
                ok = harap == jumlah_slip == jumlah_sum
                total += 1
                lulus += 1 if ok else 0
                print("%s  %s  %s  harapan=%s slip=%s summary=%s" % ("LULUS" if ok else "GAGAL", nama, emp, harap, jumlah_slip, jumlah_sum))
    finally:
        frappe.db.rollback()
    print("HASIL: %d/%d lulus (semua perubahan di-rollback)" % (lulus, total))
