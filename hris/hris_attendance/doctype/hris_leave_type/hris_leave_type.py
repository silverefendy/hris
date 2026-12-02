import frappe
from frappe import _
from frappe.model.document import Document


class HRISLeaveType(Document):
    def validate(self):
        if self.absence_class != "Sakit" and (self.requires_doctor_letter or self.requires_doctor_photo):
            frappe.throw(_("Surat dan foto dokter hanya untuk kelas Sakit."))
