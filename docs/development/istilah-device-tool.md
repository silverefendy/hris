# Istilah Device Tool

| Singkatan | Arti | Tombol |
|---|---|---|
| K1 | Kirim user dan jari ke satu mesin | Kirim ke Mesin > Rencana Kirim > Kirim user ke mesin... |
| K2 | Hapus user dari satu mesin (hanya ID uji 999xx) | Rencana Kirim > Hapus user dari mesin... |
| K3 | Perbarui nama user di mesin (nama saja, jari tidak disentuh) | Rencana Kirim > Perbarui nama di mesin... |
| Konfirmasi terpilih | Ubah status draf atau manual menjadi dikonfirmasi tanpa mengubah nama dan privilege | Master user > Konfirmasi terpilih... |

## Perubahan istilah (13 Des 2026, versi 0.9.15 dan 0.9.16)

| Dulu | Sekarang |
|---|---|
| Tab Penempatan | Tab **Kirim ke Mesin** |
| Sub-tab Aturan | **Daftar Pembagian** |
| Sub-tab Pratinjau per orang | **Cek per Orang** |
| Sub-tab Rencana kirim | **Rencana Kirim** |
| Tambah aturan | **Tambah Pembagian** |
| Tipe department, orang, kecuali | **Per Department, Per Orang, Kecualikan** (nilai di database tetap `department`, `orang`, `kecuali`) |
| Kolom Department / ID Finger | **Target** |

Tombol "Penempatan..." di tab Karyawan dihapus; semua lewat tab Kirim ke Mesin. Nama class dan hak akses di kode (`Penempatan*`, `OnLihatPenempatan`) tidak diganti.

## Ketik manual di dialog Tambah Pembagian
- Pemisah: titik koma (;) atau baris baru. Koma dan spasi bukan pemisah, supaya nama bergelar seperti `BUDI SANTOSO, SE` tetap satu entri.
- `*` berarti semua orang.

## Konfirmasi terpilih
- Hanya status draf atau manual, nama tidak kosong, privilege User. Konflik dan nonaktif ditolak.
- Maksimum 50 ID per klik; lebih dari itu seluruhnya ditolak.
- Tercatat di master_log dan log aplikasi.
- Hanya ID dengan status dikonfirmasi yang diproses K3.
- Uji: `jalankan_masterkonfirmasi.ps1` (12 pemeriksaan).
