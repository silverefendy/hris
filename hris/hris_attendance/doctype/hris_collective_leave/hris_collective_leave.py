import frappe
from frappe import _
from frappe.model.document import Document
from frappe.utils import date_diff, getdate

from hris.hris_attendance.services import saldo_cuti


class HRISCollectiveLeave(Document):
    def validate(self):
        if getdate(self.to_date) < getdate(self.from_date):
            frappe.throw(_("Tanggal Sampai tidak boleh sebelum Tanggal Dari."))
        if getdate(self.from_date).year != getdate(self.to_date).year:
            frappe.throw(_("Cuti bersama harus dalam satu tahun jatah."))
        if (self.days or 0) <= 0:
            frappe.throw(_("Hari diambil dari jatah harus lebih dari 0."))
        if self.days > date_diff(self.to_date, self.from_date) + 1:
            frappe.throw(_("Hari diambil tidak boleh melebihi jumlah hari kalender."))
        self.year = getdate(self.from_date).year

    def on_submit(self):
        n = saldo_cuti.jumlah_terkena(self)
        self.db_set("affected_count", n)
        frappe.msgprint(_("{0} karyawan aktif terkena; saldo cuti tahunan {1} berkurang {2} hari.").format(
            n, self.year, self.days))
        self._terapkan("terapkan")

    def on_cancel(self):
        self._terapkan("batalkan")

    def _terapkan(self, aksi):
        from hris.hris_attendance.services import cuti_lebaran

        cuti_lebaran.jalankan(self.name, aksi)
