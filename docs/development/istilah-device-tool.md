# Istilah Device Tool

| Singkatan | Arti | Tombol |
|---|---|---|
| K1 | Kirim user dan jari ke satu mesin | Penempatan > Rencana kirim > Kirim user ke mesin... |
| K2 | Hapus user dari satu mesin (hanya ID uji 999xx) | Rencana kirim > Hapus user dari mesin... |
| K3 | Perbarui nama user di mesin (nama saja, jari tidak disentuh) | Rencana kirim > Perbarui nama di mesin... |
| Konfirmasi terpilih | Ubah status draf atau manual menjadi dikonfirmasi tanpa mengubah nama dan privilege | Master user > Konfirmasi terpilih... |

## Konfirmasi terpilih
- Hanya status draf atau manual, nama tidak kosong, privilege User. Konflik dan nonaktif ditolak.
- Maksimum 50 ID per klik; lebih dari itu seluruhnya ditolak.
- Tercatat di master_log dan log aplikasi.
- Hanya ID dengan status dikonfirmasi yang diproses K3.
- Uji: `jalankan_masterkonfirmasi.ps1` (12 pemeriksaan).