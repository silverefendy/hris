"""Uji endpoint pola shift: pola yang digabung harus sama persis dengan jadwal asal. Hanya membaca.

Jalankan: bench --site <site> execute hris.hris_attendance.tests.uji_pola_shift_api.jalankan
"""
import frappe
from frappe.utils import add_days, getdate, nowdate

from hris.hris_attendance.integrations import pola_shift_api as api


def jalankan():
    hasil = {"ok": 0, "gagal": 0}

    def cek(nama, kondisi, info=""):
        if kondisi:
            hasil["ok"] += 1
            print("OK    ", nama)
        else:
            hasil["gagal"] += 1
            print("GAGAL ", nama, info)

    sampai = getdate(nowdate())
    dari = add_days(sampai, -27)
    asal = api.bangun_jadwal(dari, sampai)
    pola = api.bangun_pola(dari, sampai)

    harap = {}
    for baris in asal["baris"]:
        harap.setdefault(baris[0], []).append(tuple(baris[1:]))
    isi = {p["nama"]: [tuple(b) for b in p["baris"]] for p in pola["pola"]}
    dapat = {kode: isi.get(nama) for kode, nama in pola["tautan"]}

    cek("P1 ada data untuk dibandingkan", len(harap) > 0, "jadwal kosong pada 28 hari terakhir")
    cek("P2 setiap ID tertaut tepat satu kali", len(pola["tautan"]) == len(dapat) == len(harap),
        f"{len(pola['tautan'])} tautan, {len(harap)} ID")
    beda = [k for k in harap if sorted(harap[k]) != dapat.get(k)]
    cek("P3 jadwal tiap ID sama dengan jadwal asal", not beda, f"{len(beda)} ID beda, contoh {beda[:5]}")
    cek("P4 nama pola unik", len(isi) == len(pola["pola"]))
    jumlah = {}
    for _kode, nama in pola["tautan"]:
        jumlah[nama] = jumlah.get(nama, 0) + 1
    cek("P5 jumlah per pola benar", all(p["jumlah"] == jumlah.get(p["nama"]) for p in pola["pola"]))
    urut = [p["jumlah"] for p in pola["pola"]]
    cek("P6 pola terbanyak di urutan pertama", urut == sorted(urut, reverse=True))
    cek("P7 respons tanpa kunci nama karyawan",
        set(pola) == {"dari", "sampai", "kolom", "pola", "tautan", "shift", "diproses", "peringatan"}, str(set(pola)))

    asli = api.verify_agent_request

    def tolak():
        raise frappe.AuthenticationError

    try:
        api.verify_agent_request = tolak
        try:
            api.get_pola_shift(str(dari), str(sampai))
            aman = False
        except frappe.AuthenticationError:
            aman = True
        cek("P8 tanpa token ditolak", aman)
    finally:
        api.verify_agent_request = asli

    print("Lulus %d dari %d" % (hasil["ok"], hasil["ok"] + hasil["gagal"]))
