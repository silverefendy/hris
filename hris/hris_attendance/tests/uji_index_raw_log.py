"""Cek index Raw Log dan tampilan daftar. Hanya membaca.

    bench --site hris-uji.local execute hris.hris_attendance.tests.uji_index_raw_log.jalankan
"""
import frappe

gagal = 0


def cek(kode, uraian, ok, info=""):
    global gagal
    if not ok:
        gagal += 1
    print(("OK     " if ok else "GAGAL  ") + kode + " " + uraian + (("  |  " + str(info)) if info != "" else ""))


def run():
    global gagal
    gagal = 0
    ada = {}
    for r in frappe.db.sql("show index from `tabHRIS Raw Log`", as_dict=True):
        ada.setdefault(r["Key_name"], []).append(r["Column_name"])
    for kode, nama, kolom in (("X1", "idx_employee_punch", ["employee", "punch_time"]),
                              ("X2", "idx_punch_time", ["punch_time"]),
                              ("X3", "idx_device_punch", ["device", "punch_time"])):
        cek(kode, "index " + nama, ada.get(nama) == kolom, ada.get(nama))
    wh = frappe.get_meta("HRIS Working Hour")
    cek("X4", "daftar Working Hour: Masuk, Pulang, Telat",
        all(wh.get_field(f).in_list_view for f in ("check_in", "check_out", "late_minutes")))
    cek("X5", "filter Department", bool(wh.get_field("department").in_standard_filter))
    rl = frappe.get_meta("HRIS Raw Log")
    cek("X6", "Raw Log bisa dicari dengan No Induk", "employee_number" in (rl.search_fields or ""))
    print()
    print("SEMUA LULUS" if gagal == 0 else "ADA YANG GAGAL: %d" % gagal)


jalankan = run
