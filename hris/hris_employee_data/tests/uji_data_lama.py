"""Uji karyawan masuk kembali dengan data baru. Semua di-rollback."""

import shutil
import tempfile

import frappe

from hris.hris_employee_data.services import cek_data
from hris.hris_employee_data.services import dokumen_folder as df
from hris.hris_employee_data.tests.uji_dokumen_folder import _berkas, _ditolak, _karyawan

KTP = "9999000011112222"


def _simpan(doc, **nilai):
	doc.update(nilai)
	doc.flags.skip_sync = True
	doc.save(ignore_permissions=True)


def jalankan():
	hasil = []
	lama_root = frappe.conf.get("hris_dokumen_root")
	tmp = tempfile.mkdtemp(prefix="zzuji_lama_")
	frappe.conf["hris_dokumen_root"] = tmp
	try:
		_berkas(tmp, "A/ZZUJI ULANG/kontrak.pdf", b"1")
		lama = _karyawan("Zzuji Ulang")
		_simpan(lama, ktp_number=KTP)
		baru = _karyawan("Zzuji Ulang")
		hasil.append(("1. KTP sama ditolak bila data lama masih Aktif", _ditolak(lambda: _simpan(baru, ktp_number=KTP))))
		lama.reload()
		_simpan(lama, status="Resign", resign_date="2026-06-01")
		contoh = _karyawan("Zzuji Ulang Contoh")
		baru = frappe.copy_doc(contoh)
		baru.update({"ktp_number": KTP, "erpnext_employee": None, "attendance_device_id": None,
					 "employee_number": None, "data_sebelumnya": None})
		baru.insert(ignore_permissions=True)
		hasil.append(("2. KTP sama diterima bila data lama Resign", bool(baru.name)))
		hasil.append(("3. Data Sebelumnya terisi otomatis", baru.data_sebelumnya == lama.name))
		s = df.buat_sambungan(lama.name, "A/ZZUJI ULANG")
		isi = df.data(baru.name)
		hasil.append(("4. dokumen data lama tampil di data baru", len(isi) == 1 and isi[0]["lama"] == lama.name))
		hasil.append(("5. folder tidak bisa disambungkan dua kali",
					  _ditolak(lambda: df.buat_sambungan(baru.name, "A/ZZUJI ULANG"))))
		cek_data.tandai(baru.name, "dokumen_dicek")
		hasil.append(("6. dokumen data baru bisa dicentang",
					  frappe.db.get_value("HRIS Employee", baru.name, "dokumen_dicek") == 1))
		lama.reload()
		hasil.append(("7. data lama tidak bisa diaktifkan selama data baru Aktif",
					  _ditolak(lambda: _simpan(lama, status="Aktif"))))
		_berkas(tmp, "A/ZZUJI ULANG/resign.pdf", b"22")
		df.data(lama.name)
		sidik = df.sidik(df.daftar_berkas(df.lokasi("A/ZZUJI ULANG")))
		hasil.append(("8. sidik folder diperbarui",
					  frappe.db.get_value(df.DOCTYPE, s.name, "fingerprint") == sidik))
	finally:
		frappe.db.rollback()
		frappe.conf["hris_dokumen_root"] = lama_root
		shutil.rmtree(tmp, ignore_errors=True)

	gagal = 0
	for nama, ok in hasil:
		print(("OK     " if ok else "GAGAL  ") + nama)
		gagal += 0 if ok else 1
	print("TOTAL: %d OK, GAGAL %d" % (len(hasil) - gagal, gagal))
