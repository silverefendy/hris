from frappe.model.document import Document

from hris.hris_attendance.services import leave_request as svc


class HRISLeaveRequest(Document):
    def validate(self):
        svc.validasi(self)

    def before_submit(self):
        svc.sebelum_setujui(self)

    def on_submit(self):
        svc.terapkan(self)

    def on_cancel(self):
        svc.batalkan(self)

    def before_update_after_submit(self):
        svc.cek_ganti_bukti(self)

    def on_update_after_submit(self):
        svc.sinkron_bukti(self)
