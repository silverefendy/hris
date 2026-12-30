"""Isi foto HRIS Employee dari folder PHOTO di file server (hanya membaca server).

  cek()                  hanya menghitung; rincian ditulis ke CSV di folder private site
  jalankan(konfirmasi)   mengisi foto yang masih KOSONG
  batalkan(konfirmasi)   mencabut foto hasil impor yang belum diganti manual
`konfirmasi` harus sama dengan nama site. Foto tidak dikirim ke Employee ERPNext.
"""

import csv
import hashlib
import io
import json
import os
from collections import Counter

import frappe
from PIL import Image, ImageOps

from hris.hris_employee_data.services import dokumen_folder as df
from hris.hris_employee_data.services.cek_data import reset
from hris.hris_employee_data.services.dokumen_folder_impor import _cetak, _wajib_konfirmasi

DOCTYPE = "HRIS Employee"
AWALAN = "foto-impor-"
SISI_MAKS = 600
GAMBAR = (".jpg", ".jpeg", ".png")


def folder_foto():
	dasar = df.akar()
	for nama in os.listdir(dasar):
		if nama.lower() == "photo" and os.path.isdir(os.path.join(dasar, nama)):
			return os.path.join(dasar, nama)
	frappe.throw("Folder PHOTO tidak ditemukan.")


def kunci(nama):
	return df.rapikan(nama).replace(" ", "")


def semua_foto(folder):
	"""Semua berkas gambar di folder PHOTO termasuk subfolder."""
	for induk, anak, berkas in os.walk(folder):
		anak[:] = [a for a in anak if not a.startswith(".")]
		for b in berkas:
			jalur = os.path.join(induk, b)
			if b.lower().endswith(GAMBAR) and not b.startswith((".", "~$")) and not os.path.islink(jalur):
				yield jalur


def unik(berkas):
	"""Buang salinan yang isinya sama persis."""
	if len(berkas) < 2:
		return berkas
	hasil = {}
	for jalur in sorted(berkas):
		with open(jalur, "rb") as f:
			hasil.setdefault(hashlib.sha1(f.read()).hexdigest(), jalur)
	return list(hasil.values())


def _rencana():
	folder = folder_foto()
	per_nama, hitung = {}, Counter()
	for jalur in semua_foto(folder):
		batang = os.path.splitext(os.path.basename(jalur))[0]
		per_nama.setdefault(kunci(batang), []).append(jalur)
	karyawan = frappe.get_all(DOCTYPE, fields=["name", "employee_name", "status", "image"])
	jumlah = Counter(kunci(k.employee_name) for k in karyawan)
	daftar, rincian = [], []
	for k in karyawan:
		if k.status != "Aktif":
			continue
		berkas = unik(per_nama.get(kunci(k.employee_name), []))
		if k.image:
			alasan = "sudah punya foto"
		elif not berkas:
			alasan = "foto tidak ketemu"
		elif not df.dua_kata(k.employee_name):
			alasan = "nama satu kata (manual)"
		elif jumlah[kunci(k.employee_name)] > 1:
			alasan = "nama karyawan kembar (manual)"
		elif len(berkas) > 1:
			alasan = "foto lebih dari satu (manual)"
		else:
			alasan = "AKAN DIISI"
			daftar.append((k.name, berkas[0]))
		hitung[alasan] += 1
		rincian.append((k.name, k.employee_name, alasan, " | ".join(os.path.basename(b) for b in berkas)))
	return daftar, hitung, rincian


def cek():
	_daftar, hitung, rincian = _rencana()
	tujuan = frappe.get_site_path("private", "hris_foto_cek.csv")
	with open(tujuan, "w", encoding="utf-8-sig", newline="") as f:
		w = csv.writer(f, delimiter=";")
		w.writerow(["id", "nama", "hasil", "berkas"])
		w.writerows(rincian)
	_cetak(hitung)
	print("Rincian:", os.path.abspath(tujuan))


def kecilkan(jalur, sisi=SISI_MAKS):
	with Image.open(jalur) as asli:
		gambar = ImageOps.exif_transpose(asli).convert("RGB")
	gambar.thumbnail((sisi, sisi))
	hasil = io.BytesIO()
	gambar.save(hasil, "JPEG", quality=85, optimize=True)
	return hasil.getvalue()


def _catat(employee, lama, baru, alasan):
	"""Baris Audit Trail. Field diisi lewat set_value agar sinkron ERPNext tidak terpicu."""
	frappe.get_doc(
		{
			"doctype": "Version",
			"ref_doctype": DOCTYPE,
			"docname": employee,
			"data": json.dumps({"changed": [["image", lama, baru], ["change_reason", "", alasan]]}),
		}
	).insert(ignore_permissions=True)


def pasang(employee, jalur, lama="", alasan="Impor foto dari file server"):
	berkas = frappe.get_doc(
		{
			"doctype": "File",
			"file_name": AWALAN + employee + ".jpg",
			"attached_to_doctype": DOCTYPE,
			"attached_to_name": employee,
			"attached_to_field": "image",
			"is_private": 1,
			"content": kecilkan(jalur),
		}
	).insert(ignore_permissions=True)
	frappe.db.set_value(DOCTYPE, employee, "image", berkas.file_url)
	_catat(employee, lama, berkas.file_url, alasan)
	reset(employee, "foto_dicek", "Foto diganti")
	return berkas


def jalankan(konfirmasi=None):
	_wajib_konfirmasi(konfirmasi)
	daftar, hitung, _rincian = _rencana()
	berhasil = 0
	for employee, jalur in daftar:
		frappe.db.savepoint("foto")
		try:
			pasang(employee, jalur)
		except Exception:
			frappe.db.rollback(save_point="foto")
			frappe.log_error(title="Impor foto gagal: " + employee)
			continue
		berhasil += 1
		if berhasil % 50 == 0:
			frappe.db.commit()
	frappe.db.commit()
	_cetak(hitung)
	print("SELESAI: %d foto diisi, %d gagal (lihat Error Log)" % (berhasil, len(daftar) - berhasil))


def batalkan(konfirmasi=None):
	_wajib_konfirmasi(konfirmasi)
	jumlah = 0
	for f in frappe.get_all(
		"File",
		filters={"attached_to_doctype": DOCTYPE, "file_name": ["like", AWALAN + "%"]},
		fields=["name", "file_url", "attached_to_name"],
	):
		if frappe.db.get_value(DOCTYPE, f.attached_to_name, "image") != f.file_url:
			continue
		frappe.db.set_value(DOCTYPE, f.attached_to_name, "image", None)
		reset(f.attached_to_name, "foto_dicek", "Impor foto dibatalkan")
		_catat(f.attached_to_name, f.file_url, "", "Impor foto dibatalkan")
		frappe.delete_doc("File", f.name, ignore_permissions=True)
		jumlah += 1
	frappe.db.commit()
	print("Foto impor dicabut: %d" % jumlah)
