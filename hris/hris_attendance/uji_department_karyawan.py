"""Uji tulis department karyawan. Semua perubahan di-rollback. Hanya untuk hris-uji.local."""
import frappe

from hris.hris_attendance.integrations.karyawan_department_api import terapkan


def jalankan():
    if frappe.local.site != "hris-uji.local":
        print("BERHENTI: uji ini hanya untuk hris-uji.local")
        return
    karyawan = frappe.get_all(
        "HRIS Employee",
        filters={"status": "Aktif", "attendance_device_id": ["is", "set"],
                 "erpnext_employee": ["is", "set"], "sync_status": "Berhasil"},
        fields=["name", "attendance_device_id", "company", "department", "erpnext_employee"],
        limit=1,
    )
    if not karyawan:
        print("BERHENTI: tidak ada karyawan yang cocok untuk diuji")
        return
    k = karyawan[0]
    lama = k.department or ""
    tujuan = frappe.get_all(
        "HRIS Department",
        filters={"company": k.company, "is_active": 1, "is_group": 0, "name": ["!=", lama]},
        pluck="name", limit=1,
    )
    if not tujuan:
        print("BERHENTI: tidak ada department lain untuk diuji")
        return

    baris = {"dokumen": k.name, "id_finger": k.attendance_device_id, "department": tujuan[0], "lama": lama}

    def status(uji, **ganti):
        return terapkan([dict(baris, **ganti)], uji=uji, oleh="uji")["hasil"][0]

    def isi():
        return frappe.db.get_value("HRIS Employee", k.name, "department") or ""

    try:
        hasil = {}
        hasil["mode cek tidak menulis"] = status(True)["status"] == "akan_diubah" and isi() == lama
        hasil["nilai lama basi = bentrok"] = status(False, lama="X-BASI")["status"] == "bentrok" and isi() == lama
        hasil["ID Finger salah ditolak"] = status(False, id_finger="X-SALAH")["status"] == "ditolak"
        hasil["department kosong ditolak"] = status(False, department="")["status"] == "ditolak"
        r = status(False)
        hasil["tersimpan di HRIS"] = r["status"] == "diubah" and isi() == tujuan[0]
        hasil["tersinkron ke Employee ERPNext"] = (
            frappe.db.get_value("Employee", k.erpnext_employee, "department") == tujuan[0])
        hasil["kirim ulang = sama"] = status(False)["status"] == "sama"
        for nama, ok in hasil.items():
            print(("OK     " if ok else "GAGAL  ") + nama)
        if not all(hasil.values()):
            print("Detail simpan:", r)
        print("== {0} OK dari {1} ==".format(sum(hasil.values()), len(hasil)))
    finally:
        frappe.db.rollback()
