import frappe
from frappe import _
from frappe.utils import formatdate

ALLOWED_ROLES = {"HRIS Payroll Manager", "HRIS Payroll Admin", "HRIS Direksi", "System Manager"}


def execute(filters=None):
    filters = frappe._dict(filters or {})
    if not (ALLOWED_ROLES & set(frappe.get_roles())):
        frappe.throw(_("Anda tidak punya izin untuk membuka laporan ini."), frappe.PermissionError)
    if not filters.get("payroll_period"):
        frappe.throw(_("Pilih Periode Gaji."))
    periode = frappe.get_doc("HRIS Payroll Period", filters.payroll_period)
    periode.check_permission("read")
    if periode.status != "Final":
        frappe.throw(_("Daftar transfer hanya untuk periode berstatus Final."))

    # get_list menjalankan permission_query_conditions (Payroll Admin hanya melihat slip Harian).
    slips = frappe.get_list("HRIS Payroll Slip", filters={"payroll_period": periode.name},
                            fields=["name", "employee", "employee_name", "net_pay"],
                            order_by="employee_name asc", limit_page_length=0)
    rek = {}
    if slips:
        for r in frappe.get_all("HRIS Employee", filters={"name": ["in", [s.employee for s in slips]]},
                                fields=["name", "bank_name", "bank_account_number", "bank_account_holder"]):
            rek[r.name] = r

    ket = "Gaji {0} sd {1}".format(formatdate(periode.period_start), formatdate(periode.period_end))
    data, bermasalah = [], 0
    for s in slips:
        r = rek.get(s.employee) or frappe._dict()
        masalah = []
        if not r.bank_name or not r.bank_account_number:
            masalah.append("Rekening belum lengkap")
        if (s.net_pay or 0) <= 0:
            masalah.append("Jumlah nol atau minus")
        bermasalah += 1 if masalah else 0
        data.append({"bank_name": r.bank_name, "account_number": r.bank_account_number,
                     "account_holder": r.bank_account_holder or s.employee_name, "amount": s.net_pay,
                     "remark": ket, "slip": s.name, "problem": ", ".join(masalah)})

    pesan = _("{0} baris, total {1}. Baris bermasalah: {2}.").format(
        len(data), frappe.format_value(sum(d["amount"] or 0 for d in data), {"fieldtype": "Currency"}), bermasalah)
    return get_columns(), data, pesan


def get_columns():
    def k(nama, label, tipe, lebar, opsi=None):
        return {"fieldname": nama, "label": _(label), "fieldtype": tipe, "width": lebar, "options": opsi}

    return [
        k("bank_name", "Nama Bank", "Data", 120),
        k("account_number", "Nomor Rekening", "Data", 160),
        k("account_holder", "Nama Pemilik", "Data", 200),
        k("amount", "Jumlah", "Currency", 140),
        k("remark", "Keterangan", "Data", 220),
        k("slip", "Slip", "Link", 140, "HRIS Payroll Slip"),
        k("problem", "Masalah", "Data", 200),
    ]
