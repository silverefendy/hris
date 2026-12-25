import frappe
from frappe import _
from frappe.utils import cint, getdate, today

from hris.hris_attendance.services import saldo_cuti

ALLOWED_ROLES = {"HRIS HR Admin", "HRIS Manager", "HRIS Payroll Admin", "HRIS Direksi", "System Manager"}


def execute(filters=None):
    filters = frappe._dict(filters or {})
    if not (ALLOWED_ROLES & set(frappe.get_roles())):
        frappe.throw(_("Anda tidak punya izin untuk membuka laporan ini."), frappe.PermissionError)
    tahun = cint(filters.get("year")) or getdate(today()).year

    cari = {"status": "Aktif"}
    for key in ("company", "department"):
        if filters.get(key):
            cari[key] = filters[key]
    if filters.get("employee"):
        cari["name"] = filters.employee

    data = []
    # get_list, bukan get_all: batasan izin user ikut berlaku.
    for e in frappe.get_list("HRIS Employee", filters=cari, fields=["name", "employee_name", "department"],
                             order_by="employee_name asc", limit_page_length=0):
        s = saldo_cuti.saldo(e.name, tahun)
        data.append({"employee": e.name, "employee_name": e.employee_name, "department": e.department,
                     "jatah": s.jatah, "terpakai": s.terpakai, "ditahan": s.ditahan, "sisa": s.sisa})
    return get_columns(), data


def get_columns():
    return [
        {"fieldname": "employee", "label": _("Karyawan"), "fieldtype": "Link", "options": "HRIS Employee", "width": 120},
        {"fieldname": "employee_name", "label": _("Nama"), "fieldtype": "Data", "width": 200},
        {"fieldname": "department", "label": _("Department"), "fieldtype": "Link", "options": "HRIS Department", "width": 180},
        {"fieldname": "jatah", "label": _("Jatah"), "fieldtype": "Int", "width": 80},
        {"fieldname": "terpakai", "label": _("Terpakai"), "fieldtype": "Int", "width": 90},
        {"fieldname": "ditahan", "label": _("Ditahan"), "fieldtype": "Int", "width": 90},
        {"fieldname": "sisa", "label": _("Sisa"), "fieldtype": "Int", "width": 80},
    ]
