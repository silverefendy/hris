# K3: Perbarui Nama User di Mesin

Tanggal uji: 12 Desember 2026. Tombol: Penempatan > Rencana kirim > Perbarui nama di mesin...

## Fungsi
Menyelaraskan NAMA user yang sudah ada di satu mesin dengan Master user (status dikonfirmasi). Privilege, password, status aktif, dan jari tidak diubah. Tidak bergantung pada aturan Penempatan.

## Pengaman
- Administrator saja. Batas bawaan 20 per klik, maksimum 100. Dua konfirmasi (ketik nama mesin).
- Tarik ulang user mesin wajib sebelum menulis. Berhenti di galat pertama. Mesin yang dinonaktifkan selalu diaktifkan lagi.
- Verifikasi dengan sambungan baru: nama, privilege, status aktif, dan jumlah serta hash tiap jari harus sama dengan sebelum.
- Tidak ada fungsi hapus atau tulis jari di kodenya (diperiksa oleh uji).
- Nama master lebih dari 24 huruf dilewati, tidak ditulis.

## Bukti
| Hal | Hasil |
|---|---|
| Uji tiruan `jalankan_ubah_nama.ps1` | 36 dari 36 lulus |
| Mesin Showroom, ID 11992, batas 1 | Diperbarui dan terverifikasi: 1; jari tetap 3 |
| Mesin Sizing | Nama 11992 diselaraskan; snapshot 12 Des 11:26 menunjukkan "Sufadli" di 6 mesin, jari 3 di semuanya |
| Batas nama (ID uji 99901, Showroom, model S30 firmware 6.60) | Kiriman 24, 25, 30, 40 huruf: semua diterima, tersimpan 24 huruf. Mesin memotong diam-diam tanpa galat |

## Belum terbukti
- Batas nama pada model atau firmware mesin lain.
- Huruf non-ASCII (batas bisa dalam byte).
- Pemakaian massal (lebih dari 1 sampai 2 ID per klik).

## Langkah berikutnya
Perluas bertahap: batas 5, lalu 20, per mesin, di luar jam masuk dan pulang. Setelah tiap tahap: Karyawan > Ambil user dari mesin, lalu cek "Nama berbeda" (sekarang 32).