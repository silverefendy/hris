"""Aturan potongan gaji untuk hari Tidak Hadir yang diklasifikasi HRD (K-131).

Murni (tanpa database). G1 (2 Des 2026): Sakit tidak dipotong hanya bila ada surat dokter DAN
foto bersama dokter; gaji Harian untuk Cuti dan Sakit lengkap lewat dibayar_harian().
"""

KELAS = ("Mangkir", "Cuti", "Sakit", "Izin", "Lainnya")
FIELD_CEK = ("has_doctor_note", "has_doctor_photo", "has_supervisor_instruction", "annual_leave_exhausted", "absence_deducted")
FIELD_TEKS = ("absence_class", "absence_note")


def dipotong(kelas, ada_surat_dokter=0, ada_instruksi_atasan=0, cuti_tahunan_habis=0, manual=0, ada_foto_dokter=None):
	"""Mengembalikan 1 bila hari itu memotong gaji Bulanan, 0 bila tidak.

	ada_foto_dokter=None berarti foto tidak dipertimbangkan (perilaku lama, dipakai bila kolom foto belum ada).
	"""
	if kelas == "Mangkir":
		return 1
	if kelas == "Cuti":
		return 1 if cuti_tahunan_habis else 0
	if kelas == "Izin":
		return 0 if ada_instruksi_atasan else 1
	if kelas == "Sakit":
		lengkap = bool(ada_surat_dokter) and (ada_foto_dokter is None or bool(ada_foto_dokter))
		return 0 if lengkap else 1
	if kelas == "Lainnya":
		return 1 if manual else 0
	return 0


def dibayar_harian(kelas, sudah_dipotong):
	"""Hari Tidak Hadir karyawan Harian: (upah pokok dibayar, insentif dibayar), masing-masing 0 atau 1.

	Cuti yang tidak dipotong = pokok saja; Sakit lengkap (tidak dipotong) = pokok dan insentif.
	Izin, Mangkir, Lainnya, dan hari tanpa klasifikasi tidak dibayar.
	"""
	if sudah_dipotong:
		return 0, 0
	if kelas == "Cuti":
		return 1, 0
	if kelas == "Sakit":
		return 1, 1
	return 0, 0
