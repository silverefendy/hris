import frappe
from frappe import _
from frappe.model.document import Document

from hris.hris_attendance.services import leave_request as svc


class HRISLeaveBalance(Document):
    def validate(self):
        if not self.year or self.year < 2000:
            frappe.throw(_("Tahun tidak valid."))
        if (self.allocated or 0) < 0:
            frappe.throw(_("Jatah tidak boleh negatif."))
        self.used = svc.terpakai_jatah(self.employee, self.year)
        self.remaining = (self.allocated or 0) - self.used
