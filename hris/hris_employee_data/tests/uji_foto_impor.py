"""Uji impor foto dengan folder sementara. Semua di-rollback."""

import os
import shutil
import tempfile

import frappe
from PIL import Image

from hris.hris_employee_data.services import foto_impor as fi
from hris.hris_employee_data.tests.uji_dokumen_folder import _karyawan


def jalankan():
	hasil = []
	lama = frappe.conf.get("hris_dokumen_root")
	tmp = tempfile.mkdtemp(prefix="zzuji_foto_")
	frappe.conf["hris_dokumen_root"] = tmp
	fisik = None
	try:
		os.mkdir(os.path.join(tmp, "PHOTO"))
		for nama in ("ZZUJI FOTO SATU OK.jpg", "ZZUJI FOTO DUA.jpg", "ZZUJI FOTO DUA OK.png"):
			Image.new("RGB", (1600, 1200), "red").save(os.path.join(tmp, "PHOTO", nama))
		a = _karyawan("Zzuji Foto Satu")
		b = _karyawan("Zzuji Foto Dua")
		daftar = dict(fi._rencana()[0])
		hasil.append(("1. nama cocok akan diisi", a.name in daftar))
		hasil.append(("2. dua foto senama dilewati", b.name not in daftar))
		berkas = fi.pasang(a.name, daftar[a.name])
		fisik = berkas.get_full_path()
		with Image.open(fisik) as g:
			hasil.append(("3. foto diperkecil maksimal 600 px", max(g.size) == 600))
		url = frappe.db.get_value("HRIS Employee", a.name, "image")
		hasil.append(("4. field foto terisi file private", bool(url) and url.startswith("/private/")))
		hasil.append(("5. yang sudah punya foto tidak ditimpa", a.name not in dict(fi._rencana()[0])))
	finally:
		frappe.db.rollback()
		if fisik and os.path.exists(fisik):
			os.remove(fisik)
		frappe.conf["hris_dokumen_root"] = lama
		shutil.rmtree(tmp, ignore_errors=True)

	gagal = 0
	for nama, ok in hasil:
		print(("OK     " if ok else "GAGAL  ") + nama)
		gagal += 0 if ok else 1
	print("TOTAL: %d OK, GAGAL %d" % (len(hasil) - gagal, gagal))
