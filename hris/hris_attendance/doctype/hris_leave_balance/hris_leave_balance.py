import frappe
from frappe import _
from frappe.model.document import Document

from hris.hris_attendance.services import saldo_cuti


class HRISLeaveBalance(Document):
    def validate(self):
        if not self.year or self.year < 2000:
            frappe.throw(_("Tahun tidak valid."))
        if (self.allocated or 0) < 0:
            frappe.throw(_("Jatah tidak boleh negatif."))
        self.isi_saldo()

    def onload(self):
        if self.employee and self.year:
            self.isi_saldo()

    def isi_saldo(self):
        s = saldo_cuti.saldo(self.employee, self.year, jatah_override=self.allocated)
        self.used, self.held, self.remaining = s.terpakai, s.ditahan, s.sisa
        self.set("details", [])
        for r in s.rincian:
            self.append("details", r)
