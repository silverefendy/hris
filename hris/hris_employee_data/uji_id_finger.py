"""Uji generator ID Finger. Data uji sementara dibuang lewat rollback.

Jalankan: bench --site <site> execute hris.hris_employee_data.uji_id_finger.jalankan
"""

import frappe
from frappe.utils import now_datetime

from hris.hris_attendance.integrations import id_finger_api
from hris.hris_employee_data.services import id_finger

DEVICE_USER = "HRIS Device User"


def jalankan():
    hasil = {"ok": 0, "gagal": 0}

    def cek(nama, kondisi, info=""):
        if kondisi:
            hasil["ok"] += 1
            print("OK    ", nama)
        else:
            hasil["gagal"] += 1
            print("GAGAL ", nama, info)

    def ditolak(fungsi, jenis=Exception):
        try:
            fungsi()
        except jenis:
            return True
        return False

    frappe.set_user("Administrator")
    n = id_finger.nomor_dari_terbesar
    cek("U1 kosong = nomor awal 10001", n(0) == 10001)
    cek("U2 12273 menjadi 12274", n(12273) == 12274)
    cek("U3 98998 menjadi 98999", n(98998) == 98999)
    cek("U4 rentang habis ditolak", ditolak(lambda: n(98999)))

    aktif = id_finger.sumber_aktif()
    h = id_finger.ambil_id_berikutnya()
    maks = max(id_finger._terbesar(t, k) for _a, _b, t, k in aktif)
    cek("T1 nomor = terbesar di bawah batas + 1", int(h["berikutnya"]) == id_finger.nomor_dari_terbesar(maks),
        f"{h['berikutnya']} vs terbesar {maks}")
    cek("T2 nomor belum dipakai", not id_finger._dipakai(h["berikutnya"]))
    cek("T3 nomor di bawah batas", int(h["berikutnya"]) < id_finger.BATAS_ATAS)
    cek("T4 sumber yang dilaporkan = sumber aktif", len(h["sumber"]) == len(aktif), f"{len(h['sumber'])} vs {len(aktif)}")

    frappe.set_user("Guest")
    try:
        cek("T5 Guest ditolak", ditolak(id_finger.ambil_id_berikutnya, frappe.PermissionError))
    finally:
        frappe.set_user("Administrator")

    device = frappe.db.get_value("HRIS Device", {"is_active": 1}, "name")
    if frappe.db.table_exists(DEVICE_USER) and device:
        def tambah(uid):
            frappe.get_doc({
                "doctype": DEVICE_USER, "user_key": f"{device}|{uid}", "device": device,
                "device_user_id": uid, "snapshot_at": now_datetime(),
            }).insert(ignore_permissions=True)

        try:
            dasar = int(h["berikutnya"])
            tambah(str(dasar + 5))
            h2 = id_finger.hitung_id_berikutnya()
            cek("D1 ID yang hanya ada di mesin ikut dihitung", int(h2["berikutnya"]) == dasar + 6,
                f"{h2['berikutnya']} vs {dasar + 6}")
            tambah("99950")
            h3 = id_finger.hitung_id_berikutnya()
            cek("D2 ID uji 99950 diabaikan", h3["berikutnya"] == h2["berikutnya"], f"{h3['berikutnya']}")
            cek("D3 jumlah ID diabaikan dilaporkan", h3["diabaikan"] >= 1, str(h3["diabaikan"]))
        finally:
            frappe.db.rollback()
        cek("D4 data uji terhapus (rollback)", not frappe.db.exists(DEVICE_USER, f"{device}|99950"))
    else:
        print("INFO   D1-D4 dilewati: tabel HRIS Device User atau HRIS Device aktif tidak ada")

    asli = id_finger_api.verify_agent_request

    def tolak():
        raise frappe.AuthenticationError

    try:
        id_finger_api.verify_agent_request = tolak
        cek("A1 endpoint tanpa token ditolak",
            ditolak(id_finger_api.get_id_finger_berikutnya, frappe.AuthenticationError))
        id_finger_api.verify_agent_request = lambda: None
        a = id_finger_api.get_id_finger_berikutnya()
        cek("A2 endpoint memberi nomor dan nama site",
            a["site"] == frappe.local.site and a["berikutnya"].isdigit(), str(a.get("site")))
    finally:
        id_finger_api.verify_agent_request = asli

    print("Lulus %d dari %d" % (hasil["ok"], hasil["ok"] + hasil["gagal"]))


periksa = jalankan
