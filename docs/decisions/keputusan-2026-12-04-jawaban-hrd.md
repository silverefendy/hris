# Keputusan 2026-12-04: Jawaban atas Permintaan Konfirmasi HRD

Tanggal: 4 Desember 2026
Sumber: kolom "Jawaban HRD" pada dokumen permintaan (diisi Efendy).
Status: dicatat; belum diberi nomor K dan belum terdaftar di [README.md](README.md).

## Jawaban dan dampaknya

| No | Jawaban | Dampak pada sistem |
|---|---|---|
| A1 | Tidak ada contoh slip gaji | Format slip dirancang baru; perlu rancangan dan persetujuan |
| A2 | Tidak ada format berkas transfer bank; buat baru | Fitur berkas transfer belum ada; format dirancang sendiri |
| A3 | Buat laporan standar masing-masing | Daftar laporan HRD standar diusulkan IT, lalu disetujui |
| A4 | Jadwal gaji sesuai; harus tetap bisa diatur bila bertambah | Tidak ada perubahan; jadwal diatur lewat HRIS Payroll Schedule |
| A5 | Potongan lain boleh dibuat sebagai komponen nanti | Memakai komponen gaji tipe Potongan bila dibutuhkan |
| A6 | Ada beberapa jenis cuti (tahunan, hamil, meninggal, dan lain-lain); apakah bisa disetting | Jenis cuti lewat HRIS Leave Type (sudah ada, G2). Jatah tahunan sementara 12 hari per tahun dan sisa hangus (ada di kode, bukan pengaturan); perlu dijadikan pengaturan bila HRD menetapkan aturannya. Cara mengisi saldo awal dikonfirmasi saat rancangan |
| A7 | Lembur x1,0 sementara sudah ok; diubah di pengaturan bila manajemen berubah | Tidak ada perubahan; pengali diatur di Department Rule. Pengali lembur hari libur yang kosong dihitung 1 (menunggu HRD) |
| A8 | Aturan insentif Harian diatur lewat pengaturan nanti | Pengaturan tetap pada nilai awal sampai diubah |
| A9 | Payroll Manager: sementara seperti sekarang | Payroll Admin tetap memegang fungsi tersebut |
| B1 | BPJS dibuat seperti sekarang | Angka tetap per karyawan (K-133) tidak berubah |
| B2 | Kelas risiko JKK dilewati dulu | Tidak dipakai |
| B3 | PTKP dan NPWP diisi nanti | Slip tidak memotong PPh 21 sampai data lengkap |
| B4 | Verifikasi tabel TER ke konsultan pajak dilewati dulu | Tabel TER di produksi tetap kosong |
| B5 | Karyawan Harian dan Mingguan dikecualikan dari PPh 21 | Sesuai asumsi sistem; bisa diatur per karyawan |
| B6 | Fasilitas PPh 21 ditanggung pemerintah 2026: tidak sementara waktu | Tidak ada perhitungan di sistem |
| B7 | PPh 21 diaktifkan nanti saja | Pengaturan PPh 21 tetap nonaktif |
| C1 | Kelengkapan data karyawan lewat impor | Perlu fitur atau skrip impor data karyawan |
| C2 | Awalan No Induk nanti | Kolom tetap kosong |
| C3 | Peninjauan 9 konflik nama nanti | Tetap konflik di master user Device Tool |

## Konsekuensi untuk urutan kerja

1. Verifikasi tarif TER dan aktivasi PPh 21 ditunda; tidak lagi menjadi prioritas.
2. Kandidat fitur berikutnya (satu per sesi): laporan HRD standar, berkas transfer bank, format slip, jatah cuti sebagai pengaturan, impor data karyawan.
