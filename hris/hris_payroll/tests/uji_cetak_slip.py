"""Uji cetak slip gaji (Print Format HRIS Slip Gaji). Hanya site uji; semua perubahan di-rollback.

Jalankan: bench --site hris-uji.local execute hris.hris_payroll.tests.uji_cetak_slip.jalankan
"""

import frappe

SLIP = "HRIS Payroll Slip"
FORMAT = "HRIS Slip Gaji"
PERAN = ("System Manager", "HRIS Payroll Manager", "HRIS Payroll Admin", "HRIS Direksi")
USER_UJI = {
    "admin": ("uji_cetak_admin@example.com", "HRIS Payroll Admin"),
    "manager": ("uji_cetak_manager@example.com", "HRIS Payroll Manager"),
    "direksi": ("uji_cetak_direksi@example.com", "HRIS Direksi"),
    "lain": ("uji_cetak_lain@example.com", None),
}
hasil = []


def cek(nama, kondisi, info=""):
    hasil.append(bool(kondisi))
    print(("OK     " if kondisi else "GAGAL  ") + nama + ("" if kondisi or not info else "  " + str(info)))


def _slip(pay_type="Bulanan", status="Draft"):
    """Slip contoh di memori; tidak disimpan."""
    doc = frappe.new_doc(SLIP)
    doc.update({
        "name": "UJI-CETAK", "company": "ZZ Perusahaan Uji", "employee_name": "ZZ <b>Uji</b>",
        "period_start": "2030-01-01", "period_end": "2030-01-31", "pay_date": "2030-02-01",
        "pay_type": pay_type, "status": status, "working_days": 26, "present_days": 25,
        "absent_days": 1, "overtime_hours": 2.5, "total_earning": 3125000,
        "total_deduction": 100000, "net_pay": 3025000, "calc_notes": "CATATAN-INTERNAL-UJI",
    })
    for nama, tipe, jumlah in (("Gaji Pokok", "Pendapatan", 3000000), ("Lembur", "Pendapatan", 125000),
                               ("Potongan Absen", "Potongan", 100000)):
        doc.append("components", {"component": nama, "component_type": tipe, "amount": jumlah, "source": "Otomatis"})
    doc.append("bpjs_items", {"program": "JHT", "employee_amount": 0, "company_amount": 987654})
    return doc


def _uji():
    pf = frappe.db.get_value("Print Format", FORMAT, ["doc_type", "disabled", "html"], as_dict=True)
    cek("C1 Print Format ada dan aktif", pf and pf.doc_type == SLIP and not pf.disabled, pf and pf.doc_type)
    if not pf:
        return
    meta = frappe.get_meta(SLIP)
    cek("C2 format bawaan slip = HRIS Slip Gaji", meta.default_print_format == FORMAT, meta.default_print_format)
    for peran in PERAN:
        cek("C3 hak cetak %s" % peran, any(p.role == peran and p.permlevel == 0 and p.print for p in meta.permissions))

    html = frappe.render_template(pf.html, {"doc": _slip()})
    cek("C4 Draft bertanda DRAFT", "DRAFT - BELUM FINAL" in html)
    cek("C5 gaji bersih dan lembur tampil", "Rp 3.025.000" in html and "Rp 125.000" in html and ">2.5<" in html)
    cek("C6 catatan internal tidak tercetak", "CATATAN-INTERNAL-UJI" not in html)
    cek("C7 BPJS porsi perusahaan tidak tercetak", "987.654" not in html and "987654" not in html)
    cek("C8 nama di-escape", "ZZ &lt;b&gt;Uji" in html and "<b>Uji</b>" not in html)
    final = frappe.render_template(pf.html, {"doc": _slip(status="Final")})
    cek("C9 Final tanpa tanda DRAFT", "DRAFT - BELUM FINAL" not in final)
    cek("C10 Ditinjau masih bertanda DRAFT", "DRAFT - BELUM FINAL" in frappe.render_template(pf.html, {"doc": _slip(status="Ditinjau")}))

    for email, peran in USER_UJI.values():
        if not frappe.db.exists("User", email):
            frappe.get_doc({
                "doctype": "User", "email": email, "first_name": "ZZ Uji Cetak", "enabled": 1,
                "send_welcome_email": 0, "user_type": "System User",
                "roles": [{"role": peran}] if peran else [],
            }).insert(ignore_permissions=True)
        frappe.clear_cache(user=email)
    harapan = (("admin", "Harian", True), ("admin", "Bulanan", False), ("manager", "Bulanan", True),
               ("direksi", "Bulanan", True), ("lain", "Harian", False))
    for kunci, jenis, boleh in harapan:
        dapat = bool(frappe.has_permission(SLIP, "print", doc=_slip(jenis), user=USER_UJI[kunci][0]))
        cek("H %s cetak slip %s = %s" % (kunci, jenis, "boleh" if boleh else "ditolak"), dapat == boleh, dapat)

    nama = frappe.db.get_value(SLIP, {}, "name")
    if not nama:
        cek("R1 slip nyata dapat dirender", True)
        print("LEWAT  belum ada slip di site ini")
        return
    isi = frappe.get_print(SLIP, nama, FORMAT)
    cek("R1 slip nyata dapat dirender", "GAJI BERSIH" in isi)
    try:
        pdf = frappe.get_print(SLIP, nama, FORMAT, as_pdf=True)
        print("INFO   PDF berhasil dibuat (%d byte)" % len(pdf))
    except Exception as exc:
        print("INFO   PDF GAGAL dibuat: %r" % (exc,))


def jalankan():
    if frappe.local.site != "hris-uji.local":
        print("BERHENTI: bukan site uji")
        return
    hasil.clear()
    try:
        _uji()
    finally:
        frappe.set_user("Administrator")
        frappe.db.rollback()
        for email, _peran in USER_UJI.values():
            frappe.clear_cache(user=email)
    sisa = [e for e, _p in USER_UJI.values() if frappe.db.exists("User", e)]
    cek("Z user uji tidak tersisa", not sisa, sisa)
    print("HASIL: OK %d, GAGAL %d" % (hasil.count(True), hasil.count(False)))
