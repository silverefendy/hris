"""Uji checklist dan pilih foto dengan folder sementara. Semua di-rollback."""

import os
import shutil
import tempfile

import frappe
from PIL import Image

from hris.hris_employee_data.services import cek_data, foto_pilih
from hris.hris_employee_data.services import dokumen_folder as df
from hris.hris_employee_data.tests.uji_dokumen_folder import _berkas, _ditolak, _karyawan


def jalankan():
	hasil = []
	lama = frappe.conf.get("hris_dokumen_root")
	tmp = tempfile.mkdtemp(prefix="zzuji_cek_")
	frappe.conf["hris_dokumen_root"] = tmp
	fisik = []

	def nilai(field):
		return int(frappe.db.get_value("HRIS Employee", a.name, field) or 0)

	try:
		os.makedirs(os.path.join(tmp, "PHOTO", "SUB"))
		Image.new("RGB", (900, 900), "blue").save(os.path.join(tmp, "PHOTO", "SUB", "ZZUJI CEK SATU OK.jpg"))
		_berkas(tmp, "A/ZZUJI CEK SATU/ktp.pdf")
		a = _karyawan("Zzuji Cek Satu")

		hasil.append(("1. centang foto ditolak tanpa foto", _ditolak(lambda: cek_data.tandai(a.name, "foto_dicek"))))
		u = foto_pilih.usulan(a.name)
		hasil.append(("2. foto di subfolder diusulkan", [x["berkas"] for x in u] == ["SUB/ZZUJI CEK SATU OK.jpg"]))
		hasil.append(("3. jalur keluar PHOTO ditolak", _ditolak(lambda: foto_pilih.pakai(a.name, "../A/x.jpg"))))
		foto_pilih.pakai(a.name, u[0]["berkas"])
		for f in frappe.get_all("File", filters={"attached_to_name": a.name}, pluck="name"):
			fisik.append(frappe.get_doc("File", f).get_full_path())
		cek_data.tandai(a.name, "foto_dicek")
		hasil.append(("4. foto bisa dicentang", nilai("foto_dicek") == 1))
		doc = frappe.get_doc("HRIS Employee", a.name)
		doc.image = None
		doc.flags.skip_sync = True
		doc.save(ignore_permissions=True)
		hasil.append(("5. foto diganti, centang batal", nilai("foto_dicek") == 0))
		hasil.append(("6. centang dokumen ditolak tanpa folder", _ditolak(lambda: cek_data.tandai(a.name, "dokumen_dicek"))))
		s = df.buat_sambungan(a.name, "A/ZZUJI CEK SATU", status="Otomatis")
		cek_data.tandai(a.name, "dokumen_dicek")
		hasil.append(("7. dokumen dicentang, folder jadi Sudah Dicek",
					  nilai("dokumen_dicek") == 1
					  and frappe.db.get_value(df.DOCTYPE, s.name, "status") == "Sudah Dicek"))
		df.lepas(s.name)
		hasil.append(("8. folder dilepas, centang batal", nilai("dokumen_dicek") == 0))
		frappe.set_user("Guest")
		hasil.append(("9. Guest ditolak", _ditolak(lambda: cek_data.tandai(a.name, "foto_dicek"))))
	finally:
		frappe.set_user("Administrator")
		frappe.db.rollback()
		for p in fisik:
			if os.path.exists(p):
				os.remove(p)
		frappe.conf["hris_dokumen_root"] = lama
		shutil.rmtree(tmp, ignore_errors=True)

	gagal = 0
	for nama, ok in hasil:
		print(("OK     " if ok else "GAGAL  ") + nama)
		gagal += 0 if ok else 1
	print("TOTAL: %d OK, GAGAL %d" % (len(hasil) - gagal, gagal))
