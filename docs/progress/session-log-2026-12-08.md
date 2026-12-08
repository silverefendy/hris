# Session Log 2026-12-08

Fokus: Device Tool (`tools/device_tool`). Sisi server tidak disentuh.

## Selesai
- Commit `8954396`, `24665ef`, `67e0099`, `68e7e92`: Penempatan 1a/1b, panel Karyawan dilebarkan, pratinjau per orang dan aturan massal, tab Rencana kirim. Uji R1-R11 lulus.
- Rancangan K1 (kirim user beserta jari ke satu mesin) direvisi dan disetujui.
- Perintah baca-saja dijalankan: jalur tulis yang sudah terbukti teridentifikasi (`Dev.CreateUser`, urutan tulis jari pada skrip uji).

## Keputusan
- Rencana kirim bersumber dari snapshot database lokal.
- "Hapus" di pratinjau = aturan `kecuali`.
- Kirim user selalu sekalian jari (opsional lewat kotak centang).
- K1: tarik ulang mesin tujuan sebelum kirim, jari konflik dilewati, user yang sudah ada tidak ditimpa, batas 20 per klik, konfirmasi dua kali, mulai dari ID uji.

## Tertunda
- Kode K1 (belum dibuat), layar pilih jari konflik, uji lintas model mesin.
- Penyelidikan tampilan "Buka catatan".

## Langkah berikutnya
1. K1 tahap 1: logika pemilihan dan batas, diuji dengan data fiktif tanpa menulis ke mesin.
2. Pengirim memakai jalur tulis yang terbukti, lalu layar kirim.
3. Uji dengan ID uji di satu mesin.

Rincian: [../development/device-tool-0.9.x-penempatan.md](../development/device-tool-0.9.x-penempatan.md).
