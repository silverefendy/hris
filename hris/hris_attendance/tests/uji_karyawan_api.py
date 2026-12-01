"""Uji endpoint karyawan dan department untuk Device Tool. Hanya membaca.

Jalankan: bench --site <site> execute hris.hris_attendance.tests.uji_karyawan_api.jalankan
"""
import frappe

from hris.hris_attendance.integrations import karyawan_api as api

KOLOM = ["dokumen", "id_finger", "no_induk", "nama", "jabatan", "department", "grup"]


def jalankan():
    hasil = {"ok": 0, "gagal": 0}

    def cek(nama, kondisi, info=""):
        if kondisi:
            hasil["ok"] += 1
            print("OK    ", nama)
        else:
            hasil["gagal"] += 1
            print("GAGAL ", nama, info)

    ada_kolom = all(frappe.db.has_column("HRIS Employee", k) for k in ("employee_number", "job_title"))
    cek("K0 kolom No Induk dan Jabatan sudah di-migrate", ada_kolom, "jalankan migrate di site uji")
    if ada_kolom:
        data = api.bangun_karyawan()
        baris = data["baris"]
        cek("K1 kolom persis (tanpa data sensitif)", data["kolom"] == KOLOM, str(data["kolom"]))
        cek("K2 kunci respons hanya kolom, baris, peringatan", set(data) == {"kolom", "baris", "peringatan"}, str(set(data)))
        cek("K3 setiap baris berisi 7 nilai", all(len(b) == len(KOLOM) for b in baris))
        ids = [b[1] for b in baris]
        cek("K4 ID Finger unik dan tidak kosong", len(ids) == len(set(ids)) and all(ids))
        harap = frappe.db.sql(
            "select count(*) from (select trim(attendance_device_id) k from `tabHRIS Employee` "
            "where status = 'Aktif' and ifnull(trim(attendance_device_id), '') != '' "
            "group by trim(attendance_device_id) having count(*) = 1) t"
        )[0][0]
        cek("K5 jumlah baris sama dengan hitungan SQL", len(baris) == harap, f"{len(baris)} vs {harap}")
        aktif = set(frappe.get_all("HRIS Employee", filters={"status": "Aktif"}, pluck="name"))
        cek("K6 hanya karyawan Aktif", all(b[0] in aktif for b in baris))

    dept = api.bangun_department()
    cek("D1 kolom department persis", dept["kolom"] == ["kode", "nama", "company", "induk", "is_group", "is_active"])
    cek("D2 jumlah department sama dengan tabel", len(dept["baris"]) == frappe.db.count("HRIS Department"))
    kode = {b[0] for b in dept["baris"]}
    cek("D3 setiap induk ada di daftar", all(not b[3] or b[3] in kode for b in dept["baris"]))

    asli = api.verify_agent_request

    def tolak():
        raise frappe.AuthenticationError

    try:
        api.verify_agent_request = tolak
        for kode_uji, fungsi in (("A1", api.get_karyawan), ("A2", api.get_department)):
            try:
                fungsi()
                aman = False
            except frappe.AuthenticationError:
                aman = True
            cek(f"{kode_uji} {fungsi.__name__} tanpa token ditolak", aman)
    finally:
        api.verify_agent_request = asli

    print("Lulus %d dari %d" % (hasil["ok"], hasil["ok"] + hasil["gagal"]))
