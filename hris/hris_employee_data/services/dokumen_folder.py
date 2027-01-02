"""Dokumen karyawan: sambungan karyawan ke folder scan di file server (hanya membaca).

Folder akar diambil dari site config `hris_dokumen_root`, misalnya /mnt/hris_dokumen.
Berkas tidak disalin ke ERPNext. Satu folder hanya boleh dimiliki satu karyawan.
Yang ditampilkan hanya berkas langsung di dalam folder; subfolder disambungkan sendiri.
"""

import base64
import datetime
import difflib
import hashlib
import json
import os
import re
import time

import frappe
from frappe import _

# Tahap 1: HRD saja. Sebelum atasan diberi akses, pemeriksaan per karyawan wajib ditambahkan.
PERAN = ["HRIS HR Admin", "HRIS Employee Admin", "System Manager"]
DOCTYPE = "HRIS Employee Folder"
EKSTENSI = (".pdf", ".jpg", ".jpeg", ".png")
KECUALI = ("received files",)  # folder tingkat pertama yang tidak pernah ditampilkan
MAKS_BYTE = 50 * 1024 * 1024
SINGKATAN = {"M", "MHD", "MUH", "MOH", "MUHAMAD", "MOHAMMAD", "MOHAMAD"}
UMUR_INDEKS = 12 * 3600


# ---------- Lokasi berkas ----------
def akar():
	jalur = frappe.conf.get("hris_dokumen_root")
	if not jalur or not os.path.isdir(jalur):
		frappe.throw(_("Folder dokumen belum diatur atau tidak ditemukan (site config hris_dokumen_root)."))
	with os.scandir(jalur) as isi:
		if next(isi, None) is None:
			frappe.throw(_("Folder dokumen kosong. Kemungkinan share file server sedang tidak tersambung."))
	return os.path.realpath(jalur)


def rapi_jalur(folder):
	jalur = (folder or "").replace("\\", "/").strip().strip("/")
	bagian = jalur.split("/")
	if not jalur or any(b in ("", ".", "..") for b in bagian) or bagian[0].lower() in KECUALI:
		frappe.throw(_("Lokasi folder tidak sah."))
	return jalur


def lokasi(folder):
	"""Jalur penuh folder, dipastikan tetap berada di dalam folder akar."""
	dasar = akar()
	penuh = os.path.realpath(os.path.join(dasar, rapi_jalur(folder)))
	if not penuh.startswith(dasar + os.sep):
		frappe.throw(_("Lokasi folder tidak sah."))
	return penuh


def boleh_tampil(nama):
	return not nama.startswith((".", "~$")) and nama.lower().endswith(EKSTENSI)


def daftar_berkas(penuh):
	hasil = []
	with os.scandir(penuh) as isi:
		for e in isi:
			if boleh_tampil(e.name) and e.is_file(follow_symlinks=False):
				s = e.stat(follow_symlinks=False)
				hasil.append(
					{
						"nama": e.name,
						"ukuran": s.st_size,
						"tanggal": datetime.date.fromtimestamp(s.st_mtime).isoformat(),
					}
				)
	return sorted(hasil, key=lambda b: b["nama"].lower())


def sidik(berkas):
	"""Penanda isi folder (nama + ukuran berkas), untuk menemukan folder yang diganti namanya."""
	teks = "|".join(sorted("%s:%s" % (b["nama"].lower(), b["ukuran"]) for b in berkas))
	return hashlib.sha1(teks.encode("utf-8", "replace")).hexdigest() if berkas else ""


# ---------- Indeks seluruh folder ----------
def bangun_indeks(dasar):
	indeks = {}
	for induk, anak, _berkas in os.walk(dasar):
		if induk == dasar:
			anak[:] = [a for a in anak if a.lower() not in KECUALI]
		anak[:] = [a for a in anak if not a.startswith(".")]
		if induk == dasar:
			continue
		try:
			berkas = daftar_berkas(induk)
		except OSError:
			continue
		if berkas:
			rel = os.path.relpath(induk, dasar).replace(os.sep, "/")
			indeks[rel] = {"jumlah": len(berkas), "sidik": sidik(berkas)}
	return indeks


def berkas_indeks(dasar):
	kunci = hashlib.sha1(dasar.encode("utf-8")).hexdigest()[:10]
	return frappe.get_site_path("private", "hris_dokumen_indeks_%s.json" % kunci)


def indeks_folder(muat_ulang=False):
	"""Baca daftar tersimpan. muat_ulang=True memindai seluruh folder (lama)."""
	dasar = akar()
	berkas = berkas_indeks(dasar)
	if muat_ulang:
		data = bangun_indeks(dasar)
		akar()  # pastikan share masih tersambung sebelum menimpa daftar lama
		sementara = "%s.%s" % (berkas, os.getpid())
		with open(sementara, "w", encoding="utf-8") as f:
			json.dump(data, f)
		os.replace(sementara, berkas)
		return data
	if not os.path.isfile(berkas):
		return {}
	with open(berkas, encoding="utf-8") as f:
		return json.load(f)


def perbarui_indeks():
	"""Dijalankan oleh background job atau bench execute."""
	return "%d folder berisi dokumen" % len(indeks_folder(muat_ulang=True))


@frappe.whitelist(methods=["POST"])
def status_indeks(perbarui=0):
	"""Kapan daftar dibuat; minta job baru bila belum ada, sudah lama, atau diminta."""
	frappe.only_for(PERAN)
	berkas = berkas_indeks(akar())
	waktu = os.path.getmtime(berkas) if os.path.isfile(berkas) else None
	diminta = bool(int(perbarui or 0)) or waktu is None or time.time() - waktu > UMUR_INDEKS
	if diminta:
		frappe.enqueue(
			"hris.hris_employee_data.services.dokumen_folder.perbarui_indeks",
			queue="long",
			timeout=1800,
			job_id="hris_dokumen_indeks",
			deduplicate=True,
		)
	dibuat = None
	if waktu:
		wib = datetime.timezone(datetime.timedelta(hours=7))
		dibuat = datetime.datetime.fromtimestamp(waktu, wib).strftime("%d-%m-%Y %H:%M")
	return {"dibuat": dibuat, "diminta": diminta}


# ---------- Kecocokan nama ----------
def rapikan(nama):
	sisa = re.sub(r"^\s*(T|PL)\s*[-.]?\s*\d+\s*[-.]?\s*", " ", (nama or "").upper())
	sisa = re.sub(r"\([^)]*\)", " ", sisa)
	sisa = re.sub(r"^\s*(ANGGOTA\s+)?BR\b", " ", sisa)
	kata = re.sub(r"[^0-9A-Z]+", " ", sisa).split()
	kata = [k for k in kata if k not in ("OK", "RESIGN") and not k.isdigit()]
	if len(kata) > 1 and kata[0] in SINGKATAN:
		kata[0] = "MUHAMMAD"
	return " ".join(kata)


def dua_kata(nama):
	return len([k for k in rapikan(nama).split() if len(k) > 1 and k not in SINGKATAN]) >= 2


def skor(nama_karyawan, nama_folder):
	a, b = rapikan(nama_karyawan), rapikan(nama_folder)
	if not a or not b:
		return 0
	if a == b or a.replace(" ", "") == b.replace(" ", ""):
		return 1.0
	ka, kb = set(a.split()), set(b.split())
	nilai = difflib.SequenceMatcher(None, a, b).ratio()
	if ka <= kb or kb <= ka:
		nilai = max(nilai, 0.85)
	return nilai if nilai >= 0.8 else 0


def usulan(nama, indeks, terpakai, milik_sendiri=(), cari=""):
	"""Folder yang belum tersambung. Folder milik karyawan mana pun tidak pernah ikut."""
	kata = (cari or "").upper().split()
	hasil = []
	for jalur, info in indeks.items():
		if jalur in terpakai:
			continue
		if kata:
			if not all(k in jalur.upper() for k in kata):
				continue
			nilai = skor(nama, jalur.rsplit("/", 1)[-1])
		elif any(jalur.startswith(m + "/") for m in milik_sendiri):
			nilai = 0.9  # subfolder dari folder yang sudah disambungkan ke karyawan ini
		else:
			nilai = skor(nama, jalur.rsplit("/", 1)[-1])
			if not nilai:
				continue
		hasil.append(
			{
				"folder": jalur,
				"jumlah": info["jumlah"],
				"resign": "RESIGN" in jalur.upper(),
				"skor": round(nilai, 2),
			}
		)
	hasil.sort(key=lambda h: (-h["skor"], h["resign"], h["folder"]))
	return hasil[: 50 if kata else 20]


# ---------- API untuk form ----------
def rantai(employee):
	"""Data ini diikuti data-data sebelumnya (orang yang sama)."""
	hasil = [employee]
	if frappe.get_meta("HRIS Employee").has_field("data_sebelumnya"):
		while True:
			lama = frappe.db.get_value("HRIS Employee", hasil[-1], "data_sebelumnya")
			if not lama or lama in hasil:
				break
			hasil.append(lama)
	return hasil


def _karyawan(employee):
	nama = frappe.db.get_value("HRIS Employee", employee, "employee_name")
	if nama is None:
		frappe.throw(_("Karyawan tidak ditemukan."))
	return nama


@frappe.whitelist()
def data(employee):
	"""Folder yang tersambung ke satu karyawan beserta daftar berkasnya."""
	frappe.only_for(PERAN)
	_karyawan(employee)
	akar()
	hasil = []
	for f in frappe.get_all(
		DOCTYPE,
		filters={"employee": ["in", rantai(employee)]},
		fields=["name", "employee", "folder_path", "status", "fingerprint"],
		order_by="folder_path asc",
	):
		baris = {"lama": f.employee if f.employee != employee else "", "name": f.name, "folder": f.folder_path, "status": f.status, "hilang": False, "pindahan": [], "berkas": []}
		try:
			baris["berkas"] = daftar_berkas(lokasi(f.folder_path))
			baru = sidik(baris["berkas"])
			if baru and baru != f.fingerprint:
				frappe.db.set_value(DOCTYPE, f.name, "fingerprint", baru, update_modified=False)
		except FileNotFoundError:
			baris["hilang"] = True
			terpakai = set(frappe.get_all(DOCTYPE, pluck="folder_path"))
			baris["pindahan"] = [
				j for j, i in indeks_folder().items() if f.fingerprint and i["sidik"] == f.fingerprint and j not in terpakai
			][:5]
		hasil.append(baris)
	return hasil


@frappe.whitelist()
def pilihan(employee, cari="", muat_ulang=0):
	frappe.only_for(PERAN)
	nama = _karyawan(employee)
	sambungan = frappe.get_all(DOCTYPE, fields=["employee", "folder_path"])
	return usulan(
		nama,
		indeks_folder(),
		terpakai={s.folder_path for s in sambungan},
		milik_sendiri=[s.folder_path for s in sambungan if s.employee in rantai(employee)],
		cari=cari,
	)


@frappe.whitelist()
def isi(folder):
	"""Daftar berkas satu folder, untuk dilihat dulu sebelum disambungkan."""
	frappe.only_for(PERAN)
	return daftar_berkas(lokasi(folder))


def buat_sambungan(employee, folder, status="Sudah Dicek"):
	jalur = rapi_jalur(folder)
	penuh = lokasi(jalur)
	if not os.path.isdir(penuh):
		frappe.throw(_("Folder tidak ditemukan di file server."))
	return frappe.get_doc(
		{
			"doctype": DOCTYPE,
			"employee": employee,
			"folder_path": jalur,
			"status": status,
			"fingerprint": sidik(daftar_berkas(penuh)),
		}
	).insert()


@frappe.whitelist(methods=["POST"])
def sambungkan(employee, folder):
	frappe.only_for(PERAN)
	_karyawan(employee)
	return buat_sambungan(employee, folder).name


@frappe.whitelist(methods=["POST"])
def lepas(sambungan):
	frappe.only_for(PERAN)
	frappe.delete_doc(DOCTYPE, sambungan)


@frappe.whitelist(methods=["POST"])
def tandai_dicek(sambungan):
	frappe.only_for(PERAN)
	doc = frappe.get_doc(DOCTYPE, sambungan)
	doc.status = "Sudah Dicek"
	doc.save()


@frappe.whitelist(methods=["GET"])
def buka(folder, nama, employee=None, unduh=0):
	"""Kirim satu berkas ke browser: tampil (unduh=0) atau diunduh (unduh=1)."""
	frappe.only_for(PERAN)
	if not nama or os.path.basename(nama) != nama or "\\" in nama or not boleh_tampil(nama):
		frappe.throw(_("Nama berkas tidak sah."))
	induk = lokasi(folder)
	penuh = os.path.join(induk, nama)
	if os.path.islink(penuh) or not os.path.isfile(penuh):
		frappe.throw(_("Berkas tidak ditemukan."))
	if os.path.getsize(penuh) > MAKS_BYTE:
		frappe.throw(_("Berkas terlalu besar untuk dibuka lewat ERPNext."))
	with open(penuh, "rb") as f:
		isi_berkas = f.read()
	_catat_akses(employee, rapi_jalur(folder) + "/" + nama)
	frappe.local.response.filename = nama
	frappe.local.response.filecontent = isi_berkas
	frappe.local.response.type = "download"
	frappe.local.response.display_content_as = "attachment" if int(unduh or 0) else "inline"


@frappe.whitelist(methods=["POST"])
def lihat(folder, nama, employee=None):
	"""Isi berkas sebagai teks base64, untuk ditampilkan di dalam halaman.

	Pemeriksaan akses, nama berkas, dan pencatatan memakai buka().
	"""
	buka(folder, nama, employee=employee)
	respons = frappe.local.response
	isi_berkas = respons.pop("filecontent")
	for kunci in ("filename", "type", "display_content_as"):
		respons.pop(kunci, None)
	return base64.b64encode(isi_berkas).decode()


def _catat_akses(employee, keterangan):
	"""Catat siapa membuka berkas apa (Access Log). Gagal mencatat tidak menghalangi."""
	try:
		from frappe.core.doctype.access_log.access_log import make_access_log

		make_access_log(doctype="HRIS Employee", document=employee, method=keterangan[:500], file_type="Dokumen")
	except Exception:
		frappe.log_error(title="Gagal mencatat akses dokumen karyawan")
