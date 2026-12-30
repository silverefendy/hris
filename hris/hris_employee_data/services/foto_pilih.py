"""Pilih foto karyawan secara manual dari folder PHOTO (termasuk subfolder)."""

import base64
import os

import frappe
from frappe import _

from hris.hris_employee_data.services import dokumen_folder as df
from hris.hris_employee_data.services import foto_impor as fi


def _nama(employee):
	nama = frappe.db.get_value(fi.DOCTYPE, employee, "employee_name")
	if nama is None:
		frappe.throw(_("Karyawan tidak ditemukan."))
	return nama


@frappe.whitelist()
def usulan(employee, cari=""):
	frappe.only_for(df.PERAN)
	nama = _nama(employee)
	folder = fi.folder_foto()
	kata = (cari or "").upper().split()
	calon = []
	for jalur in fi.semua_foto(folder):
		rel = os.path.relpath(jalur, folder).replace(os.sep, "/")
		batang = os.path.splitext(os.path.basename(jalur))[0]
		nilai = df.skor(nama, batang)
		cocok = all(k in rel.upper() for k in kata) if kata else nilai > 0
		if cocok:
			calon.append((-nilai, rel, jalur))
	hasil = []
	for _nilai, rel, jalur in sorted(calon)[: 24 if kata else 12]:
		try:
			kecil = base64.b64encode(fi.kecilkan(jalur, 160)).decode()
		except Exception:
			continue
		hasil.append({"berkas": rel, "gambar": kecil})
	return hasil


@frappe.whitelist(methods=["POST"])
def pakai(employee, berkas):
	frappe.only_for(df.PERAN)
	_nama(employee)
	folder = os.path.realpath(fi.folder_foto())
	jalur = os.path.realpath(os.path.join(folder, berkas or ""))
	if not jalur.startswith(folder + os.sep) or not jalur.lower().endswith(fi.GAMBAR) or not os.path.isfile(jalur):
		frappe.throw(_("Berkas foto tidak sah."))
	lama = frappe.db.get_value(fi.DOCTYPE, employee, "image") or ""
	terdahulu = frappe.get_all(
		"File",
		filters={
			"attached_to_doctype": fi.DOCTYPE,
			"attached_to_name": employee,
			"file_name": ["like", fi.AWALAN + "%"],
		},
		pluck="name",
	)
	baru = fi.pasang(employee, jalur, lama=lama, alasan="Foto dipilih dari file server")
	for n in terdahulu:
		if n != baru.name:
			frappe.delete_doc("File", n, ignore_permissions=True)
