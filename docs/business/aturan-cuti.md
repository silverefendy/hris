# Aturan Cuti Tahunan

Diperbarui: 28 Desember 2026.

## Aturan

| # | Aturan | Keadaan |
|---|---|---|
| 1 | Bertambah 1 hari tiap tanggal 26, mulai Januari, maksimal 12 setahun | Ada |
| 2 | Saldo = sisa tahun lalu + akrual tahun berjalan | Ada |
| 3 | Sisa lama dipakai lebih dulu, hangus mulai 27 Maret (bisa diatur) | Ada |
| 4 | Belum 12 bulan bekerja: tidak ada cuti | Ada |
| 5 | Sesudah 12 bulan: mulai dari 1, bukan langsung 12 | Ada |
| 6 | Cuti bersama (hanya Lebaran) memotong saldo | Ada |
| 7 | Melebihi saldo: potong gaji | Ada (cuti biasa dan Lebaran) |
| 8 | Saldo minus: tersedia sebagai saklar, awalnya mati | Ada |

Berlaku untuk karyawan Bulanan dan Harian. Saldo dinilai pada **tanggal cuti**.
Tanggal gabung kosong: pengajuan cuti tahunan ditahan sampai diisi.

## Pengaturan (HRIS Attendance Settings)
Saklar "Aktifkan Cuti Bertahap" (awal mati), tahun mulai 2027, tanggal perolehan 26,
sisa lama berlaku sampai 26 Maret, masa kerja 12 bulan, izinkan minus (mati).

## Mengisi sisa tahun lalu
1. Menu Saldo Cuti, tombol **Unduh Template Sisa Cuti**.
2. HRD mengisi kolom "Sisa Cuti". Baris kosong dilewati.
3. Tombol **Impor Sisa Cuti**, pilih berkas, **Periksa**, lalu simpan.

Berkas berisi data pribadi: jangan dimasukkan ke repo.

Sesudah tahun mulai, sisa lama dihitung otomatis selama semua cuti tercatat di HRIS.

## Batasan
- Tanda "cuti habis" disimpan saat cuti diterapkan ke Working Hour dan tidak dihitung ulang otomatis.
- Kolom Sisa = saldo hari ini dikurangi cuti disetujui yang belum terjadi (tidak di bawah nol).
- Dokumen Saldo Cuti tidak dibuat otomatis; laporan Saldo Cuti tetap menghitung semua karyawan.

## Cuti bersama Lebaran (tahap 2)
- Tanggal cuti bersama jangan dimasukkan ke Hari Libur; Hari Libur hanya untuk tanggal merah.
- Hari kerja tanpa tap dalam rentang diisi Cuti; yang melebihi saldo dipotong gaji.
- Karyawan yang masuk tidak dipotong saldonya.
- Tombol "Terapkan Ulang ke Absensi" menghitung ulang, misalnya sesudah sisa cuti diimpor.
