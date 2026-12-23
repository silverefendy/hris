"""Uji rename HRIS Device. Jalankan HANYA di site uji:
bench --site hris-uji.local execute hris.hris_attendance.uji_rename_device.jalankan
"""
import frappe

from hris.hris_attendance.services.device_user_ingest import save_device_users

LAMA, BARU = "ZZ-UJI Mesin Lama", "ZZ-UJI Mesin Baru"
UID = "99990"
WAKTU = "2026-01-05 08:00:00"


def _bersihkan():
    for m in (LAMA, BARU):
        frappe.db.delete("HRIS Raw Log", {"device": m})
        frappe.db.delete("HRIS Device User", {"device": m})
        if frappe.db.exists("HRIS Device", m):
            frappe.delete_doc("HRIS Device", m, force=True, ignore_permissions=True)
    frappe.db.commit()


def jalankan():
    if frappe.local.site != "hris-uji.local":
        print("BERHENTI: uji ini hanya untuk hris-uji.local")
        return
    _bersihkan()
    try:
        frappe.get_doc({
            "doctype": "HRIS Device", "device_name": LAMA, "device_code": "ZZUJI",
            "company": frappe.db.get_value("Company", {}, "name"),
            "device_type": "Solution", "serial_number": "ZZ-UJI-SN",
        }).insert(ignore_permissions=True)
        log = frappe.get_doc({
            "doctype": "HRIS Raw Log", "device": LAMA, "device_user_id": UID,
            "punch_time": WAKTU, "source": "Pull pyzk",
        }).insert(ignore_permissions=True)
        save_device_users(LAMA, [{"device_user_id": UID, "name": "UJI"}], WAKTU, 0)

        frappe.rename_doc("HRIS Device", LAMA, BARU)

        baris = frappe.db.get_value("HRIS Raw Log", log.name, ["device", "punch_key"], as_dict=True)
        hasil = {
            "device_name ikut berganti": frappe.db.get_value("HRIS Device", BARU, "device_name") == BARU,
            "Raw Log menunjuk nama baru": baris.device == BARU,
            "punch_key memakai nama baru": baris.punch_key == BARU + "|" + UID + "|20260105080000",
            "Device User memakai kunci baru": bool(frappe.db.exists("HRIS Device User", BARU + "|" + UID)),
            "kirim ulang user tidak dobel": save_device_users(
                BARU, [{"device_user_id": UID, "name": "UJI"}], WAKTU, 0)["created"] == 0,
        }
        for nama, ok in hasil.items():
            print(("OK     " if ok else "GAGAL  ") + nama)
        print("== {0} OK dari {1} ==".format(sum(hasil.values()), len(hasil)))
    finally:
        _bersihkan()
