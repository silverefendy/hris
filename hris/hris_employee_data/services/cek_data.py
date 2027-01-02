"""Centang "Sudah Dicek" untuk foto dan dokumen HRIS Employee.

Nilai diisi lewat db.set_value agar sinkron ERPNext tidak terpicu; jejaknya ditulis ke Version.
Site yang belum migrate (field belum ada) dilewati tanpa error.
"""

import json

import frappe
from frappe import _

from hris.hris_employee_data.services import dokumen_folder as df

DOCTYPE = "HRIS Employee"
BAGIAN = {"foto_dicek", "dokumen_dicek"}


def _isi(employee, field, nilai, alasan):
	lama = frappe.db.get_value(DOCTYPE, employee, field)
	if lama is None or int(lama) == nilai:
		return
	frappe.db.set_value(DOCTYPE, employee, field, nilai)
	frappe.get_doc(
		{
			"doctype": "Version",
			"ref_doctype": DOCTYPE,
			"docname": employee,
			"data": json.dumps({"changed": [[field, int(lama), nilai], ["change_reason", "", alasan]]}),
		}
	).insert(ignore_permissions=True)


def reset(employee, field, alasan):
	if frappe.get_meta(DOCTYPE).has_field(field):
		_isi(employee, field, 0, alasan)


@frappe.whitelist(methods=["POST"])
def tandai(employee, bagian, nilai=1):
	frappe.only_for(df.PERAN)
	if bagian not in BAGIAN or not frappe.db.exists(DOCTYPE, employee):
		frappe.throw(_("Permintaan tidak sah."))
	nilai = 1 if int(nilai) else 0
	if nilai and bagian == "foto_dicek" and not frappe.db.get_value(DOCTYPE, employee, "image"):
		frappe.throw(_("Karyawan ini belum punya foto."))
	if nilai and bagian == "dokumen_dicek":
		folder = frappe.get_all(df.DOCTYPE, filters={"employee": ["in", df.rantai(employee)]}, pluck="name")
		if not folder:
			frappe.throw(_("Belum ada folder dokumen yang disambungkan."))
		for nama in folder:
			doc = frappe.get_doc(df.DOCTYPE, nama)
			if doc.status != "Sudah Dicek":
				doc.status = "Sudah Dicek"
				doc.save()
	_isi(employee, bagian, nilai, "Ditandai sudah dicek" if nilai else "Tanda cek dibatalkan")
