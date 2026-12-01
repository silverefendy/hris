"""Generator ID Finger untuk karyawan baru.

Aturan (30 Nov 2026): angka terbesar di bawah BATAS_ATAS + 1, hanya angka. ID 99000 ke atas
adalah ID uji dan diabaikan.

Hanya MEMBACA. Tidak menulis apa pun dan tidak memesan nomor. Perlindungan bentrok
ada di pengecekan unik saat simpan (HRISEmployee._cek_id_finger).
"""

import frappe
from frappe import _

PERAN = ("HRIS Employee Admin", "HRIS HR Admin", "System Manager")

BATAS_ATAS = 99000
NOMOR_AWAL = 10001

# (kunci, nama tampil, DocType, kolom)
SUMBER = (
    ("employee", "Employee ERPNext", "Employee", "attendance_device_id"),
    ("hris_employee", "HRIS Employee", "HRIS Employee", "attendance_device_id"),
    ("raw_log", "Raw Log mesin", "HRIS Raw Log", "device_user_id"),
    ("device_user", "User di mesin", "HRIS Device User", "device_user_id"),
)
ANGKA = "'^[0-9]+$'"


def sumber_aktif():
    """Sumber yang tabelnya ada di site ini (site yang belum di-migrate dilewati)."""
    return [s for s in SUMBER if frappe.db.table_exists(s[2])]


def _terbesar(doctype, kolom):
    nilai = frappe.db.sql(
        f"select max(cast(`{kolom}` as unsigned)) from `tab{doctype}` "
        f"where `{kolom}` regexp {ANGKA} and cast(`{kolom}` as unsigned) < %s",
        (BATAS_ATAS,),
    )[0][0]
    return int(nilai or 0)


def _diabaikan(doctype, kolom):
    nilai = frappe.db.sql(
        f"select count(distinct `{kolom}`) from `tab{doctype}` "
        f"where `{kolom}` regexp {ANGKA} and cast(`{kolom}` as unsigned) >= %s",
        (BATAS_ATAS,),
    )[0][0]
    return int(nilai or 0)


def _bukan_angka(doctype, kolom):
    nilai = frappe.db.sql(
        f"select count(distinct `{kolom}`) from `tab{doctype}` "
        f"where `{kolom}` is not null and `{kolom}` != '' and `{kolom}` not regexp {ANGKA}"
    )[0][0]
    return int(nilai or 0)


def _dipakai(nilai):
    for _kunci, _nama, doctype, kolom in sumber_aktif():
        if frappe.db.sql(f"select 1 from `tab{doctype}` where `{kolom}` = %s limit 1", (nilai,)):
            return True
    return False


def nomor_dari_terbesar(terbesar):
    """Murni (tanpa database). Menolak bila rentang di bawah BATAS_ATAS habis."""
    kandidat = terbesar + 1 if terbesar > 0 else NOMOR_AWAL
    if kandidat >= BATAS_ATAS:
        frappe.throw(_("Rentang ID Finger habis: nomor berikutnya tidak boleh {0} atau lebih.").format(BATAS_ATAS))
    return kandidat


def hitung_id_berikutnya():
    """Logika inti tanpa autentikasi. Pemanggil wajib sudah memeriksa hak akses."""
    sumber, terbesar, bukan_angka, diabaikan = [], 0, 0, 0
    for kunci, nama, doctype, kolom in sumber_aktif():
        t = _terbesar(doctype, kolom)
        b = _bukan_angka(doctype, kolom)
        d = _diabaikan(doctype, kolom)
        sumber.append({"kunci": kunci, "nama": nama, "terbesar": t, "bukan_angka": b, "diabaikan": d})
        terbesar = max(terbesar, t)
        bukan_angka += b
        diabaikan += d
    kandidat = nomor_dari_terbesar(terbesar)
    while _dipakai(str(kandidat)):
        kandidat = nomor_dari_terbesar(kandidat)
    return {
        "berikutnya": str(kandidat),
        "terbesar": terbesar,
        "sumber": sumber,
        "bukan_angka": bukan_angka,
        "diabaikan": diabaikan,
        "batas_atas": BATAS_ATAS,
    }


@frappe.whitelist()
def ambil_id_berikutnya():
    """ID Finger berikutnya untuk tombol di form HRIS Employee. Tidak menyimpan apa pun."""
    frappe.only_for(PERAN)
    return hitung_id_berikutnya()
