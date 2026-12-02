import frappe
from frappe import _
from frappe.model.document import Document
from frappe.model.naming import make_autoname
from frappe.utils import flt, get_datetime, getdate, now_datetime

EDIT_ROLES = {"HRIS HR Admin", "HRIS Manager", "System Manager"}
# Hanya ini yang boleh diubah manusia (K-42). Sisanya hasil layanan hitung.
EDITABLE = {
	"review_status", "review_note", "adjustment_hours", "adjustment_reason",
	"absence_class", "has_doctor_note", "has_doctor_photo", "has_supervisor_instruction", "annual_leave_exhausted",
	"absence_deducted", "absence_note", "incomplete_outcome", "manual_check_in", "manual_check_out",
}
# Diisi controller sendiri.
DERIVED = {
	"final_effective_hours", "reviewed_by", "reviewed_on", "employee_name", "company",
	"classified_by", "classified_on",
}
LOCKED = ("employee", "work_date")
LAYOUT = ("Section Break", "Column Break", "Tab Break", "HTML", "Button")
NON_NEGATIVE = (
	"break_minutes", "scheduled_minutes", "late_tolerance_min", "early_leave_tolerance_min",
	"window_before_min", "late_limit_min", "window_after_min", "min_out_after_in_min",
	"overtime_min_minutes", "deduction_block_min", "deduction_hours_per_block", "punch_count",
	"late_minutes", "early_leave_minutes", "late_deduction_hours", "early_leave_deduction_hours",
	"scheduled_hours", "effective_hours", "overtime_minutes",
)


class HRISWorkingHour(Document):
	def autoname(self):
		# K-40: nomor dari TANGGAL KERJA, bukan tanggal dibuat.
		if not self.employee or not self.work_date:
			frappe.throw(_("Karyawan dan Tanggal Kerja wajib diisi."))
		day = getdate(self.work_date)
		self.unique_key = "{0}|{1}".format(self.employee, day)
		existing = frappe.db.get_value("HRIS Working Hour", {"unique_key": self.unique_key}, "name")
		if existing:
			frappe.throw(
				_("Working Hour karyawan {0} tanggal {1} sudah ada: {2}.").format(self.employee, day, existing)
			)
		self.name = make_autoname("WH-{0}-.####".format(day.strftime("%y%m%d")))

	def on_trash(self):
		"""Tolak hapus bawaan bila terkunci slip Final atau periode Final (6b-3b)."""
		from hris.hris_attendance.services.working_hour_hapus import dokumen_terblokir

		if dokumen_terblokir(self.employee, self.work_date):
			frappe.throw(_("Working Hour ini berada di periode gaji atau slip yang sudah Final dan tidak dapat dihapus. Minta Payroll Manager membuka kembali periodenya bila perlu."))

	def before_validate(self):
		if not self.employee:
			return
		emp = frappe.db.get_value("Employee", self.employee, ["employee_name", "company"], as_dict=True)
		if not emp:
			frappe.throw(_("Karyawan {0} tidak ditemukan.").format(self.employee))
		self.employee_name = emp.employee_name
		self.company = emp.company

	def validate(self):
		self.guard_edits()
		self.check_period_lock()
		self.validate_punch()
		self.validate_numbers()
		self.apply_adjustment()
		self.classify_absence()
		self.check_jam_koreksi()
		self.check_incomplete_outcome()
		self.stamp_review()

	def guard_edits(self):
		if self.is_new():
			return
		for fieldname in LOCKED:
			if self.has_value_changed(fieldname):
				frappe.throw(_("Karyawan dan Tanggal Kerja tidak dapat diubah. Buat ulang barisnya bila salah."))
		if self.flags.from_calculation:
			return
		blocked = []
		edited = []
		for df in self.meta.fields:
			name = df.fieldname
			if df.fieldtype in LAYOUT or name in DERIVED or name in LOCKED:
				continue
			if not self.has_value_changed(name):
				continue
			if name in EDITABLE:
				edited.append(name)
			else:
				blocked.append(df.label or name)
		if blocked:
			frappe.throw(
				_("Field hasil hitung tidak dapat diubah langsung: {0}. Ubah lewat Penyesuaian HRD atau hitung ulang.").format(
					", ".join(blocked)
				)
			)
		if edited and not (EDIT_ROLES & set(frappe.get_roles())):
			frappe.throw(
				_("Hanya HRIS HR Admin, HRIS Manager, atau System Manager yang boleh mengubah tinjauan dan penyesuaian."),
				frappe.PermissionError,
			)

	def check_period_lock(self):
		"""Tolak edit manual bila tanggal kerja ada di periode gaji Final (K-128)."""
		if self.is_new() or self.flags.from_calculation:
			return
		if not any(self.has_value_changed(f) for f in EDITABLE):
			return
		from hris.hris_payroll.services.period_lock import is_locked

		if is_locked(self.employee, self.work_date):
			frappe.throw(_("Tanggal kerja ini berada di periode gaji yang sudah Final. Minta Payroll Manager membuka kembali periodenya bila perlu koreksi."))

	def validate_punch(self):
		if self.check_in and self.check_out and get_datetime(self.check_out) < get_datetime(self.check_in):
			frappe.throw(_("Jam pulang tidak boleh sebelum jam masuk."))

	def validate_numbers(self):
		for fieldname in NON_NEGATIVE:
			if flt(self.get(fieldname)) < 0:
				frappe.throw(_("{0} tidak boleh negatif.").format(self.meta.get_label(fieldname)))

	def apply_adjustment(self):
		adjustment = flt(self.adjustment_hours)
		if adjustment and not (self.adjustment_reason or "").strip():
			frappe.throw(_("Alasan Penyesuaian wajib diisi bila ada penyesuaian jam."))
		self.final_effective_hours = max(0.0, flt(self.effective_hours) + adjustment)

	def classify_absence(self):
		"""Klasifikasi absen oleh HRD (K-131): menentukan apakah hari Tidak Hadir memotong gaji."""
		from hris.hris_attendance.services.absence_rule import FIELD_CEK, FIELD_TEKS, dipotong

		if self.status != "Tidak Hadir":
			if self.absence_class and not self.flags.from_calculation:
				frappe.throw(_("Klasifikasi Absen hanya untuk hari berstatus Tidak Hadir."))
			for fieldname in FIELD_CEK:
				self.set(fieldname, 0)
			for fieldname in FIELD_TEKS:
				self.set(fieldname, None)
			self.classified_by = None
			self.classified_on = None
			return

		if not self.absence_class:
			if self.needs_review and self.review_status == "Sudah Ditinjau" and not self.flags.from_calculation and not (self.get("manual_check_in") or self.get("manual_check_out")):
				frappe.throw(_("Klasifikasi Absen wajib diisi sebelum tinjauan ditandai Sudah Ditinjau."))
			self.absence_deducted = 0
			return

		if self.absence_class == "Lainnya" and not (self.absence_note or "").strip() and not self.flags.from_calculation:
			frappe.throw(_("Catatan Klasifikasi wajib diisi untuk klasifikasi Lainnya."))

		self.absence_deducted = dipotong(
			self.absence_class,
			ada_surat_dokter=self.has_doctor_note,
			ada_foto_dokter=(self.get("has_doctor_photo") if self.meta.has_field("has_doctor_photo") else None),
			ada_instruksi_atasan=self.has_supervisor_instruction,
			cuti_tahunan_habis=self.annual_leave_exhausted,
			manual=self.absence_deducted,
		)
		if self.is_new() or self.has_value_changed("absence_class"):
			self.classified_by = frappe.session.user
			self.classified_on = now_datetime()
		if self.review_status == "Menunggu":
			self.review_status = "Sudah Ditinjau"

	def check_incomplete_outcome(self):
		"""Hasil tinjauan hari Tidak Lengkap (C1): HRD memutuskan Dihitung Hadir atau Dihitung Tidak Hadir."""
		if not self.meta.has_field("incomplete_outcome"):
			return
		hasil = (self.get("incomplete_outcome") or "").strip()
		if self.get("manual_check_in") or self.get("manual_check_out"):
			self.incomplete_outcome = None
			return
		if self.status != "Tidak Lengkap":
			self.incomplete_outcome = None
			return
		if self.flags.from_calculation:
			if self.review_status != "Sudah Ditinjau":
				self.incomplete_outcome = None
			return
		if hasil and self.review_status == "Menunggu" and self.has_value_changed("incomplete_outcome"):
			self.review_status = "Sudah Ditinjau"
		if self.review_status != "Sudah Ditinjau":
			self.incomplete_outcome = None
			return
		if not hasil:
			frappe.throw(_("Hasil Tinjauan Tidak Lengkap wajib diisi sebelum tinjauan ditandai Sudah Ditinjau: pilih Dihitung Hadir atau Dihitung Tidak Hadir."))
		if not (self.review_note or "").strip():
			frappe.throw(_("Catatan Tinjauan wajib diisi: tulis alasan dari karyawan (misalnya lupa tap atau pulang awal) sebelum tinjauan ditandai Sudah Ditinjau."))

	def check_jam_koreksi(self):
		"""Jam koreksi HRD (C4): jam masuk atau pulang yang dilengkapi HRD untuk hari Tidak Lengkap atau Tidak Hadir."""
		if not self.meta.has_field("manual_check_in"):
			return
		masuk = get_datetime(self.get("manual_check_in")) if self.get("manual_check_in") else None
		pulang = get_datetime(self.get("manual_check_out")) if self.get("manual_check_out") else None
		if not masuk and not pulang:
			return
		if self.flags.from_calculation:
			return
		sebelumnya = self.get_doc_before_save()
		pernah = bool(sebelumnya and (sebelumnya.get("manual_check_in") or sebelumnya.get("manual_check_out")))
		if self.status not in ("Tidak Lengkap", "Tidak Hadir") and not pernah:
			frappe.throw(_("Jam koreksi hanya untuk hari berstatus Tidak Lengkap atau Tidak Hadir."))
		if (self.get("incomplete_outcome") or "").strip():
			frappe.throw(_("Pilih salah satu: Hasil Tinjauan Tidak Lengkap atau jam koreksi, tidak keduanya."))
		if (self.get("absence_class") or "").strip():
			frappe.throw(_("Hari ini punya Klasifikasi Absen terisi: kosongkan Klasifikasi Absen atau hapus jam koreksi."))
		if flt(self.adjustment_hours):
			frappe.throw(_("Penyesuaian (jam) tidak dipakai bersama jam koreksi: kosongkan Penyesuaian atau hapus jam koreksi."))
		if not self.shift_start:
			frappe.throw(_("Hari ini tidak punya jadwal shift; jam koreksi tidak dapat dipakai."))
		from frappe.utils import get_time
		from hris.hris_attendance.services.jam_koreksi import cek_jam_koreksi
		rule = {
			"start_time": get_time(self.shift_start),
			"duration_minutes": int(self.scheduled_minutes or 0) + int(self.break_minutes or 0),
			"window_before_min": int(self.window_before_min or 0),
			"late_limit_min": int(self.late_limit_min or 0),
			"window_after_min": int(self.window_after_min or 0),
			"min_out_after_in_min": int(self.min_out_after_in_min or 0),
		}
		masuk_asli = get_datetime(self.check_in) if (self.check_in and not pernah) else None
		galat = cek_jam_koreksi(rule, getdate(self.work_date), masuk, pulang, masuk_asli)
		if galat:
			frappe.throw("<br>".join(galat))
		if not (self.review_note or "").strip():
			frappe.throw(_("Catatan Tinjauan wajib diisi: tulis alasan jam koreksi (misalnya lupa tap atau mesin bermasalah) sebelum menyimpan."))
		if self.review_status != "Sudah Ditinjau":
			self.review_status = "Sudah Ditinjau"

	def stamp_review(self):
		if self.is_new() or not self.has_value_changed("review_status"):
			return
		if self.review_status == "Sudah Ditinjau":
			self.reviewed_by = frappe.session.user
			self.reviewed_on = now_datetime()
		else:
			self.reviewed_by = None
			self.reviewed_on = None


# G3a: field lembur hari libur. Tercatat dan Status diisi hook (lembur_libur.catat);
# Disetujui dan Catatan diubah HRD. Pemeriksaan role Disetujui/Ditolak ada di lembur_libur.validasi.
DERIVED = set(DERIVED) | {"holiday_ot_recorded_minutes", "holiday_ot_status"}
EDITABLE = set(EDITABLE) | {"holiday_ot_approved_minutes", "holiday_ot_note"}
