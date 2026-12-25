import frappe
from frappe import _
from frappe.utils import date_diff, getdate

ALLOWED_ROLES = {"HRIS HR Admin", "HRIS Manager", "System Manager"}
MAX_DAYS = 93
JENIS = {"Telat": "late_minutes", "Pulang Cepat": "early_leave_minutes", "Lembur": "overtime_minutes"}


def execute(filters=None):
    filters = frappe._dict(filters or {})
    if not (ALLOWED_ROLES & set(frappe.get_roles())):
        frappe.throw(_("Anda tidak punya izin untuk membuka laporan ini."), frappe.PermissionError)
    if not filters.get("from_date") or not filters.get("to_date"):
        frappe.throw(_("Dari Tanggal dan Sampai Tanggal wajib diisi."))
    awal, akhir = getdate(filters.from_date), getdate(filters.to_date)
    if akhir < awal or date_diff(akhir, awal) + 1 > MAX_DAYS:
        frappe.throw(_("Rentang tanggal harus 1 sampai {0} hari.").format(MAX_DAYS))

    cari = [["work_date", "between", [awal, akhir]]]
    for key in ("company", "department", "employee"):
        if filters.get(key):
            cari.append([key, "=", filters[key]])
    kolom = JENIS.get(filters.get("jenis"))
    atau = [[k, ">", 0] for k in ([kolom] if kolom else JENIS.values())]

    data = frappe.get_list(
        "HRIS Working Hour", filters=cari, or_filters=atau, limit_page_length=0,
        order_by="work_date asc, employee_name asc",
        fields=["name", "work_date", "employee", "employee_name", "department", "status", "late_minutes",
                "early_leave_minutes", "overtime_minutes", "late_deduction_hours",
                "early_leave_deduction_hours", "review_status"],
    )
    return get_columns(), data


def get_columns():
    def k(nama, label, tipe, lebar, opsi=None):
        return {"fieldname": nama, "label": _(label), "fieldtype": tipe, "width": lebar, "options": opsi}

    return [
        k("work_date", "Tanggal", "Date", 100),
        k("employee", "Karyawan", "Link", 120, "Employee"),
        k("employee_name", "Nama", "Data", 180),
        k("department", "Department", "Link", 160, "HRIS Department"),
        k("status", "Status", "Data", 100),
        k("late_minutes", "Telat (menit)", "Int", 100),
        k("early_leave_minutes", "Pulang Cepat (menit)", "Int", 130),
        k("overtime_minutes", "Lembur (menit)", "Int", 110),
        k("late_deduction_hours", "Potongan Telat (jam)", "Float", 130),
        k("early_leave_deduction_hours", "Potongan Pulang Cepat (jam)", "Float", 170),
        k("review_status", "Tinjauan", "Data", 110),
        k("name", "Working Hour", "Link", 150, "HRIS Working Hour"),
    ]
