# Session Log 2026-12-09 dan 2026-12-10

Fokus: Device Tool (`tools/device_tool`). Sisi server tidak disentuh.

## Selesai
- K1 (kirim user dan jari ke satu mesin) dengan verifikasi akhir sambungan baru: commit `a020ad3`. Logo, ikon, dan tampilan login: `8f02070`. Perbaikan tema dan ikon hilang setelah Keluar akun: `f5afc8e`. Warna tombol filter lebih terang dan `ReadAllTemplate` di verifikasi: `de56db4`.
- Tab utama **Penempatan** (layar ditanam, bukan jendela terpisah). Terpasang di PC pengembang.
- Penyebab verifikasi jari "Gagal" ditemukan lewat uji baca-saja: urutan panggilan SDK (`SSR_GetUserInfo` sebelum pembacaan jari pertama mengembalikan bacaan ke bentuk 1272). Rincian: [../development/device-tool-k1-dan-catatan-sdk.md](../development/device-tool-k1-dan-catatan-sdk.md).
- Perbaikan verifikasi (`SSR_GetUserInfo` dipindah ke setelah loop jari) terpasang di PC pengembang. Uji tulis dengan mesin tiruan lulus 16 dari 16.
- Uji hapus satu ID uji di satu mesin lewat skrip terpisah: fungsi mengembalikan `True` dan jumlah user turun satu.

## Temuan
- Isi jari di mesin identik dengan master (terbukti lewat Ambil sidik jari pada lima mesin). Dialog "Gagal" adalah alarm palsu dari cara membaca.
- Dugaan ekor nol, sisa karakter kosong, dan kebutuhan `ReadAllUserID` gugur.
- Versi algoritma wajah berbeda antar mesin. Baca wajah lewat SDK gagal pada dua mesin (kode galat -4993). Belum konklusif untuk mesin versi 7.
- Setelah hapus, `SSR_GetUserInfo` masih mengembalikan `True` walau jumlah user turun. Belum dijelaskan.

## Keputusan
- Wajah dilewatkan dulu. Bila perlu, wajah didaftarkan langsung di mesin absensi.
- Aplikasi tetap tanpa fungsi hapus. Hapus ID uji hanya lewat skrip terpisah.
- Tombol "Penempatan..." di Karyawan dipertahankan sebagai cadangan sampai tab terbukti stabil.

## Tertunda
- Bukti perbaikan verifikasi di mesin (kirim ulang ID uji ke satu mesin).
- Bukti jari dikenali secara fisik untuk jalur 1264.
- Pemeriksaan isi tab Penempatan secara lengkap.
- Pengiriman karyawan asli (menunggu bukti jari), fitur hapus banyak ID, penyaring department di Karyawan, layar pilih 21 jari beda antar mesin, tab Master user dan Lihat database.
- Selisih jumlah template yang dilaporkan mesin dengan yang tersimpan (beberapa mesin berbeda dua sampai delapan).
- Label versi, warna tombol "Ambil user dari mesin", pembersihan cadangan lama database, catatan aktivitas "Penempatan ekspor rencana" yang tidak tampil.
- Pengingat: kata sandi bawaan akun aplikasi, repo terbaca publik dengan pola alamat privat di beberapa berkas `tools/device_tool`, dasar hukum data biometrik.

## Langkah berikutnya
1. Kirim ulang ID uji ke satu mesin yang sudah dikosongkan dari ID itu. Hasil benar: sukses, "diverifikasi dengan sambungan baru".
2. Tempel jari ID uji di mesin itu (bukti fisik).
3. Commit `KirimMesinTulis.cs` per berkas, lalu kirim karyawan asli bertahap: satu mesin kecil, batas 5, mulai dari orang IT.
4. Rancang fitur hapus banyak ID dan penyaring department (sesi terpisah).
