"""Uji impor sisa cuti. Semua perubahan di-rollback.

    bench --site hris-uji.local execute hris.hris_attendance.tests.uji_impor_sisa_cuti.jalankan
"""
import frappe

from hris.hris_attendance.services import impor_sisa_cuti as imp

gagal = 0
TAHUN = 2099


def cek(kode, uraian, ok, info=""):
    global gagal
    if not ok:
        gagal += 1
    print(("OK     " if ok else "GAGAL  ") + kode + " " + uraian + (("  |  " + str(info)) if info != "" else ""))


def _csv(*baris):
    return imp.baca_berkas(("\n".join(["Kode HRIS;No Induk;Nama;Sisa Cuti", *baris])).encode("utf-8-sig"), "a.csv")


def _ambil(emp):
    return frappe.db.get_value("HRIS Leave Balance", {"employee": emp, "year": TAHUN},
                               ["carry_manual", "carry_opening"])


def run():
    global gagal
    gagal = 0
    frappe.set_user("Administrator")
    try:
        emp = frappe.get_all("HRIS Employee", filters={"status": "Aktif"}, pluck="name", limit_page_length=1)[0]
        h = imp.proses(_csv("%s;;x;8" % emp), TAHUN)
        cek("I1", "periksa saja tidak menyimpan", h["baru"] == 1 and not _ambil(emp), h)
        h = imp.proses(_csv("%s;;x;8" % emp), TAHUN, True)
        cek("I2", "impor membuat dokumen", h["disimpan"] == 1 and tuple(_ambil(emp)) == (1, 8), _ambil(emp))
        h = imp.proses(_csv("%s;;x;5" % emp), TAHUN, True)
        cek("I3", "impor ulang mengubah, tidak menggandakan", h["diubah"] == 1 and tuple(_ambil(emp)) == (1, 5), h)
        h = imp.proses(_csv("%s;;x;3" % emp, "TIDAK-ADA;;y;2"), TAHUN, True)
        cek("I4", "satu baris salah: tidak ada yang disimpan",
            h["disimpan"] == 0 and len(h["galat"]) == 1 and tuple(_ambil(emp)) == (1, 5), h["galat"])
        h = imp.proses(_csv("%s;;x;" % emp), TAHUN, True)
        cek("I5", "sisa kosong dilewati", h["kosong"] == 1 and h["disimpan"] == 0, h)
        h = imp.proses(_csv("%s;;x;2,5" % emp), TAHUN, True)
        cek("I6", "angka pecahan ditolak", len(h["galat"]) == 1, h["galat"])
    except Exception:
        gagal += 1
        print("GAGAL  galat tak terduga:\n" + frappe.get_traceback())
    finally:
        frappe.db.rollback()
        frappe.clear_messages()
    print()
    print("SEMUA LULUS" if gagal == 0 else "ADA YANG GAGAL: %d" % gagal)


jalankan = run
