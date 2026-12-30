"""Sambung otomatis dari CSV hasil uji pencocokan (cocok_*.csv).

Jalankan lewat bench execute:
  cek(berkas)                  hanya menghitung, tidak menulis apa pun
  jalankan(berkas, konfirmasi) membuat sambungan berstatus "Otomatis"
  batalkan(konfirmasi)         menghapus semua sambungan yang masih "Otomatis"
`konfirmasi` harus sama dengan nama site.
"""

import csv
from collections import Counter

import frappe
from frappe import _

from hris.hris_employee_data.services import dokumen_folder as df


def _baca(berkas):
	with open(berkas, encoding="utf-8-sig", newline="") as f:
		pertama = f.readline()
		if not pertama.startswith("sep="):
			f.seek(0)
		return list(csv.DictReader(f, delimiter=";"))


def _rencana(berkas):
	dasar = df.akar()
	karyawan = frappe.get_all("HRIS Employee", fields=["name", "employee_name", "erpnext_employee", "status"])
	per_erp = {k.erpnext_employee: k for k in karyawan if k.erpnext_employee}
	jumlah_nama = Counter(df.rapikan(k.employee_name) for k in karyawan)
	terpakai = set(frappe.get_all(df.DOCTYPE, pluck="folder_path"))
	hitung, daftar = Counter(), []
	for r in _baca(berkas):
		if r.get("hasil") not in ("SAMA", "SINGKATAN", "GANDA"):
			continue
		k = per_erp.get(r.get("id_usulan"))
		jalur = (r.get("folder") or "").replace("\\", "/").strip("/")
		if not k:
			hitung["lewati: karyawan tidak ada di HRIS"] += 1
		elif k.status != "Aktif":
			hitung["lewati: karyawan tidak Aktif"] += 1
		elif "RESIGN" in jalur.upper():
			hitung["lewati: folder RESIGN (cek manual)"] += 1
		elif not df.dua_kata(k.employee_name):
			hitung["lewati: nama satu kata (cek manual)"] += 1
		elif jumlah_nama[df.rapikan(k.employee_name)] > 1:
			hitung["lewati: nama kembar (cek manual)"] += 1
		elif jalur in terpakai:
			hitung["lewati: folder sudah tersambung"] += 1
		else:
			try:
				ada = bool(df.daftar_berkas(df.lokasi(jalur)))
			except (OSError, frappe.ValidationError):
				ada = False
			if not ada:
				hitung["lewati: folder tidak ada atau tanpa PDF"] += 1
				continue
			terpakai.add(jalur)
			daftar.append((k.name, jalur))
	hitung["AKAN DISAMBUNGKAN (folder)"] = len(daftar)
	hitung["AKAN DISAMBUNGKAN (karyawan)"] = len({e for e, _j in daftar})
	return daftar, hitung


def _cetak(hitung):
	for kunci in sorted(hitung):
		print("%-45s%7d" % (kunci, hitung[kunci]))


def cek(berkas):
	_daftar, hitung = _rencana(berkas)
	_cetak(hitung)


def jalankan(berkas, konfirmasi=None):
	_wajib_konfirmasi(konfirmasi)
	daftar, hitung = _rencana(berkas)
	for employee, jalur in daftar:
		df.buat_sambungan(employee, jalur, status="Otomatis")
	frappe.db.commit()
	_cetak(hitung)
	print("SELESAI: %d sambungan dibuat" % len(daftar))


def batalkan(konfirmasi=None):
	_wajib_konfirmasi(konfirmasi)
	nama = frappe.get_all(df.DOCTYPE, filters={"status": "Otomatis"}, pluck="name")
	for n in nama:
		frappe.delete_doc(df.DOCTYPE, n, ignore_permissions=True, delete_permanently=True)
	frappe.db.commit()
	print("Sambungan otomatis dihapus: %d" % len(nama))


def _wajib_konfirmasi(konfirmasi):
	if konfirmasi != frappe.local.site:
		frappe.throw(_("Isi konfirmasi dengan nama site: {0}").format(frappe.local.site))
