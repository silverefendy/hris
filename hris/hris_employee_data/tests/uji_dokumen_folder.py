"""Uji dokumen folder memakai folder sementara; tidak butuh file server. Semua di-rollback."""

import os
import shutil
import tempfile

import frappe

from hris.hris_employee_data.services import dokumen_folder as df


def _karyawan(nama):
	return frappe.get_doc(
		{
			"doctype": "HRIS Employee",
			"employee_name": nama,
			"company": frappe.db.get_value("Company", {}, "name"),
			"date_of_joining": "2026-01-01",
			"gender": "Laki-laki",
			"birth_date": "1990-01-01",
		}
	).insert(ignore_permissions=True)


def _ditolak(fn):
	try:
		fn()
	except Exception:
		return True
	return False


def _berkas(dasar, jalur, isi=b"%PDF-1.4 uji"):
	penuh = os.path.join(dasar, jalur)
	os.makedirs(os.path.dirname(penuh), exist_ok=True)
	with open(penuh, "wb") as f:
		f.write(isi)


def jalankan():
	hasil = []

	def cek(nama, kondisi):
		hasil.append((nama, bool(kondisi)))

	lama = frappe.conf.get("hris_dokumen_root")
	tmp = tempfile.mkdtemp(prefix="zzuji_dok_")
	frappe.conf["hris_dokumen_root"] = tmp
	try:
		_berkas(tmp, "A/T - 9 ZZUJI EFENDY SATU OK/ktp.pdf", b"1")
		_berkas(tmp, "A/ZZUJI EFENDY OK/ktp.pdf", b"22")
		_berkas(tmp, "B/ZZUJI EFENDY/ijazah.pdf", b"333")
		_berkas(tmp, "B/ZZUJI EFENDY/catatan.txt")
		_berkas(tmp, "Received Files/ZZUJI EFENDY/x.pdf")
		d1 = _karyawan("Zzuji Efendy")
		d2 = _karyawan("Zzuji Efendy")

		indeks = df.indeks_folder(muat_ulang=True)
		cek("1. folder Received Files tidak diindeks", not any(j.startswith("Received") for j in indeks))
		cek("14. daftar folder tersimpan dan terbaca ulang", df.indeks_folder() == indeks)
		awal = [h["folder"] for h in df.pilihan(d1.name)]
		cek("2. tiga folder diusulkan", len(awal) == 3)
		s1 = df.sambungkan(d1.name, "A/ZZUJI EFENDY OK")
		cek("3. folder tersambung tidak muncul untuk karyawan lain",
			"A/ZZUJI EFENDY OK" not in [h["folder"] for h in df.pilihan(d2.name)])
		cek("4. folder yang sama ditolak untuk karyawan kedua",
			_ditolak(lambda: df.sambungkan(d2.name, "A\\ZZUJI EFENDY OK")))
		df.sambungkan(d1.name, "B/ZZUJI EFENDY")
		isi = df.data(d1.name)
		cek("5. satu karyawan boleh dua folder", len(isi) == 2)
		cek("6. hanya PDF/gambar yang tampil",
			[b["nama"] for x in isi for b in x["berkas"]] == ["ktp.pdf", "ijazah.pdf"])
		cek("7. jalur keluar folder akar ditolak", _ditolak(lambda: df.isi("../..")))
		cek("8. nama berkas berisi jalur ditolak",
			_ditolak(lambda: df.buka("A/ZZUJI EFENDY OK", "../ktp.pdf")))
		cek("9. berkas selain PDF/gambar ditolak",
			_ditolak(lambda: df.buka("B/ZZUJI EFENDY", "catatan.txt")))
		df.buka("A/ZZUJI EFENDY OK", "ktp.pdf", employee=d1.name)
		cek("10. buka mengirim isi berkas, tampil di browser",
			frappe.local.response.filecontent == b"22"
			and frappe.local.response.display_content_as == "inline")
		cek("15. lihat mengirim isi sebagai base64, bukan unduhan",
			df.lihat("A/ZZUJI EFENDY OK", "ktp.pdf") == "MjI="
			and "filecontent" not in frappe.local.response)
		os.rename(os.path.join(tmp, "A/ZZUJI EFENDY OK"), os.path.join(tmp, "A/ZZUJI EFENDY BARU"))
		df.indeks_folder(muat_ulang=True)
		hilang = [x for x in df.data(d1.name) if x["hilang"]]
		cek("11. folder ganti nama terdeteksi dan diusulkan",
			len(hilang) == 1 and hilang[0]["pindahan"] == ["A/ZZUJI EFENDY BARU"])
		df.lepas(s1)
		cek("12. setelah dilepas, sambungan hilang", len(df.data(d1.name)) == 1)
		frappe.set_user("Guest")
		cek("13. Guest ditolak", _ditolak(lambda: df.data(d1.name)))
	finally:
		frappe.set_user("Administrator")
		frappe.db.rollback()
		frappe.local.response.pop("filecontent", None)
		frappe.local.response.pop("type", None)
		frappe.conf["hris_dokumen_root"] = lama
		if os.path.isfile(df.berkas_indeks(os.path.realpath(tmp))):
			os.remove(df.berkas_indeks(os.path.realpath(tmp)))
		shutil.rmtree(tmp, ignore_errors=True)

	gagal = 0
	for nama, ok in hasil:
		print(("OK     " if ok else "GAGAL  ") + nama)
		gagal += 0 if ok else 1
	ringkas = "TOTAL: %d OK, GAGAL %d" % (len(hasil) - gagal, gagal)
	print(ringkas)
	return ringkas
