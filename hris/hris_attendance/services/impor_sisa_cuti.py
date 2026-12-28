"""Impor sisa cuti tahun lalu dari Excel (.xlsx) atau CSV ke HRIS Leave Balance.

Dipakai tombol di daftar Saldo Cuti. Kalau ada satu baris salah, tidak ada yang disimpan.
"""
import csv
import io

import frappe
from frappe import _
from frappe.utils import cint

DT = "HRIS Leave Balance"
KOLOM = ["Kode HRIS", "No Induk", "Nama", "Sisa Cuti"]
MAKS_SISA = 60


def _cek_akses():
    for ptype in ("create", "write"):
        if not frappe.has_permission(DT, ptype):
            frappe.throw(_("Anda tidak berhak mengimpor saldo cuti."), frappe.PermissionError)
    if not frappe.get_meta(DT).has_field("carry_manual"):
        frappe.throw(_("Field cuti bertahap belum ada di site ini. Jalankan bench migrate dulu."))


def _teks(v):
    """Angka Excel 123.0 menjadi '123'."""
    if v is None:
        return ""
    if isinstance(v, float) and v.is_integer():
        v = int(v)
    return str(v).strip()


def baca_berkas(isi, nama_berkas):
    """Kembalikan daftar baris (list berisi list)."""
    nama = (nama_berkas or "").lower()
    if nama.endswith(".xlsx"):
        from openpyxl import load_workbook

        wb = load_workbook(io.BytesIO(isi), read_only=True, data_only=True)
        return [list(r) for r in wb.worksheets[0].iter_rows(values_only=True)]
    if nama.endswith(".csv"):
        if isinstance(isi, bytes):
            isi = isi.decode("utf-8-sig", errors="replace")
        isi = isi.lstrip("\ufeff")
        kepala = isi.split("\n", 1)[0]
        pemisah = max((";", ",", "\t"), key=kepala.count)  # Excel Indonesia memakai ;
        return list(csv.reader(io.StringIO(isi), delimiter=pemisah))
    frappe.throw(_("Berkas harus .xlsx atau .csv."))


def proses(baris, tahun, terapkan=False):
    """Periksa semua baris; simpan hanya bila terapkan=True dan tidak ada kesalahan."""
    tahun = cint(tahun)
    if tahun < 2000 or tahun > 2100:
        frappe.throw(_("Tahun tidak valid."))
    if not baris:
        frappe.throw(_("Berkas kosong."))
    kepala = [_teks(k).lower() for k in baris[0]]
    idx = {k: kepala.index(k.lower()) for k in KOLOM if k.lower() in kepala}
    if "Sisa Cuti" not in idx or not ({"Kode HRIS", "No Induk"} & set(idx)):
        frappe.throw(_("Judul kolom harus memuat 'Sisa Cuti' dan 'Kode HRIS' atau 'No Induk'."))

    def ambil(r, k):
        i = idx.get(k)
        return _teks(r[i]) if i is not None and i < len(r) else ""

    rencana, galat, kosong, sudah = [], [], 0, set()
    for no, r in enumerate(baris[1:], start=2):
        sisa = ambil(r, "Sisa Cuti")
        if sisa == "":
            kosong += 1
            continue
        kode, induk = ambil(r, "Kode HRIS"), ambil(r, "No Induk")
        try:
            angka = float(sisa.replace(",", "."))
        except ValueError:
            angka = -1
        if not (0 <= angka <= MAKS_SISA) or angka != int(angka):
            galat.append(_("Baris {0}: sisa cuti '{1}' harus angka bulat 0 sampai {2}.").format(no, sisa, MAKS_SISA))
            continue
        if kode:
            emp = frappe.db.get_value("HRIS Employee", kode, "name")
        elif induk:
            cocok = frappe.get_all("HRIS Employee", filters={"employee_number": induk}, pluck="name")
            if len(cocok) > 1:
                galat.append(_("Baris {0}: No Induk {1} dipakai lebih dari satu karyawan.").format(no, induk))
                continue
            emp = cocok[0] if cocok else None
        else:
            emp = None
        if not emp:
            galat.append(_("Baris {0}: karyawan '{1}' tidak ditemukan.").format(no, kode or induk))
            continue
        if emp in sudah:
            galat.append(_("Baris {0}: karyawan {1} muncul dua kali.").format(no, emp))
            continue
        sudah.add(emp)
        rencana.append((emp, int(angka), frappe.db.get_value(DT, {"employee": emp, "year": tahun})))

    hasil = {"baru": len([x for x in rencana if not x[2]]), "diubah": len([x for x in rencana if x[2]]),
             "kosong": kosong, "galat": galat, "disimpan": 0}
    if terapkan and not galat:
        for emp, angka, nama in rencana:
            if nama:
                d = frappe.get_doc(DT, nama)
            else:
                d = frappe.get_doc({"doctype": DT, "employee": emp, "year": tahun, "allocated": 12})
            d.carry_manual, d.carry_opening = 1, angka
            d.save()
        hasil["disimpan"] = len(rencana)
    return hasil


@frappe.whitelist()
def impor(file_url, tahun, terapkan=0):
    _cek_akses()
    nama = frappe.db.get_value("File", {"file_url": file_url, "owner": frappe.session.user})
    if not nama:
        frappe.throw(_("Berkas tidak ditemukan. Unggah ulang."))
    berkas = frappe.get_doc("File", nama)
    hasil = proses(baca_berkas(berkas.get_content(), berkas.file_name), tahun, cint(terapkan))
    if hasil["disimpan"]:
        # Berkas berisi data pribadi: hapus setelah dipakai.
        frappe.delete_doc("File", nama, ignore_permissions=True)
    return hasil


@frappe.whitelist()
def unduh_template(tahun):
    """Excel berisi semua karyawan aktif; HRD tinggal mengisi kolom Sisa Cuti."""
    _cek_akses()
    from openpyxl import Workbook

    wb = Workbook()
    ws = wb.active
    ws.title = "Sisa Cuti"
    ws.append(KOLOM)
    for e in frappe.get_list("HRIS Employee", filters={"status": "Aktif"},
                             fields=["name", "employee_number", "employee_name"],
                             order_by="employee_name", limit_page_length=0):
        ws.append([e.name, e.employee_number or "", e.employee_name, None])
    for huruf, lebar in zip("ABCD", (14, 14, 36, 12)):
        ws.column_dimensions[huruf].width = lebar
    out = io.BytesIO()
    wb.save(out)
    frappe.response["type"] = "binary"
    frappe.response["filename"] = "template_sisa_cuti_%d.xlsx" % cint(tahun)
    frappe.response["filecontent"] = out.getvalue()
