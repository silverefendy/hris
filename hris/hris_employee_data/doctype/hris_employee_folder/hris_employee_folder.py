import frappe
from frappe import _
from frappe.model.document import Document


class HRISEmployeeFolder(Document):
	def validate(self):
		jalur = (self.folder_path or "").replace("\\", "/").strip().strip("/")
		if not jalur or any(b in ("", ".", "..") for b in jalur.split("/")):
			frappe.throw(_("Lokasi folder tidak sah."))
		self.folder_path = jalur
		lain = frappe.db.get_value(
			"HRIS Employee Folder",
			{"folder_path": jalur, "name": ["!=", self.name or ""]},
			["employee", "employee_name"],
			as_dict=True,
		)
		if lain:
			frappe.throw(
				_("Folder ini sudah tersambung ke {0} ({1}). Lepas dulu di karyawan tersebut.").format(
					lain.employee_name, lain.employee
				)
			)
