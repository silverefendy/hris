"""Endpoint pola shift: karyawan dengan jadwal identik digabung jadi satu pola.

Dasar: shift_api.bangun_jadwal (tidak diubah). Hanya membaca data.
"""
import frappe
from frappe import _

from hris.hris_attendance.integrations.shift_api import _detail_shift, bangun_jadwal
from hris.hris_attendance.services.agent_auth import verify_agent_request

KOLOM_POLA = ["tanggal", "shift", "wajib", "works", "libur", "off", "sumber"]


def bangun_pola(dari, sampai):
    """Logika inti tanpa autentikasi (dipakai uji)."""
    data = bangun_jadwal(dari, sampai)

    per_id = {}
    for kode, tgl, shift, wajib, works, libur, off, sumber in data["baris"]:
        per_id.setdefault(kode, []).append((tgl, shift, wajib, works, libur, off, sumber))

    kelompok = {}
    for kode, rows in per_id.items():
        rows.sort()
        kelompok.setdefault(tuple(rows), []).append(kode)

    urut = sorted(kelompok.items(), key=lambda kv: (-len(kv[1]), kv[0]))

    pola = []
    tautan = []
    for i, (rows, ids) in enumerate(urut, start=1):
        hitung = {}
        for r in rows:
            if r[1]:
                hitung[r[1]] = hitung.get(r[1], 0) + 1
        utama = max(hitung, key=lambda k: (hitung[k], k)) if hitung else "Tanpa shift"
        nama = "Pola %d - %s" % (i, utama)
        pola.append({"nama": nama, "jumlah": len(ids), "baris": [list(r) for r in rows]})
        for kode in sorted(ids):
            tautan.append([kode, nama])

    return {
        "dari": data["dari"],
        "sampai": data["sampai"],
        "kolom": KOLOM_POLA,
        "pola": pola,
        "tautan": tautan,
        "shift": _detail_shift(),
        "diproses": data["diproses"],
        "peringatan": data["peringatan"],
    }


@frappe.whitelist(allow_guest=True, methods=["POST"])
def get_pola_shift(dari=None, sampai=None):
    verify_agent_request()
    if not dari or not sampai:
        frappe.throw(_("Tanggal Dari dan Sampai wajib diisi."))
    return bangun_pola(dari, sampai)
