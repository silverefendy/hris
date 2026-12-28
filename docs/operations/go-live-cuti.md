# Go-live Cuti Bertahap di Produksi

Disusun 28 Desember 2026. Ganti `<SITE>` dengan nama site produksi (lihat `ls sites`).

## 0. Sebelum mulai
- [ ] Tahap 2 sudah dicoba lewat browser di site uji: buat Cuti Bersama, cek tombol "Terapkan Ulang ke Absensi", cek laporan Saldo Cuti, lalu cancel.
- [ ] Jam sepi, karena restart memutus pemakai sebentar.
- [ ] `migrate` juga menjalankan app lain di bench yang sama. Pastikan cabang setiap app memang yang diinginkan (`git -C apps/<app> status`).

## 1. Backup, migrate, restart (saklar tetap mati)
```bash
bash <<'END'
set -e
cd /home/it/erp
bench --site <SITE> backup --with-files
bench --site <SITE> migrate
bench --site <SITE> clear-cache
sudo supervisorctl restart all
END
```
Cek: berkas backup ada di `sites/<SITE>/private/backups`; `HRIS Attendance Settings` menampilkan field cuti bertahap dengan saklar mati.

## 2. Periksa data
- [ ] `HRIS Employee` status Aktif dengan Date of Joining kosong: minta HRD melengkapi.
- [ ] Jenis "Cuti Tahunan" ada dan memakai jatah tahunan.
- [ ] Hari Libur 2027 hanya berisi tanggal merah, **tanpa** tanggal cuti bersama.

## 3. Sisa cuti 2026
1. Saldo Cuti, **Unduh Template Sisa Cuti** (tahun 2027).
2. HRD mengisi kolom "Sisa Cuti".
3. **Impor Sisa Cuti**, **Periksa**, simpan.
4. Cocokkan 3 sampai 5 karyawan dengan catatan HRD.

Berkas berisi data pribadi: simpan di luar repo.

## 4. Aktifkan
`HRIS Attendance Settings`: tahun mulai 2027, perolehan 26, batas 26 bulan 3, masa kerja 12, minus mati, lalu centang **Aktifkan Cuti Bertahap**.

Cek laporan Saldo Cuti 2027. Cuti 2027 yang sudah disetujui sebelum saklar menyala perlu diperiksa ulang tandanya.

## 5. Cuti bersama Lebaran
1. Buat `HRIS Collective Leave`: rentang tanggal dan "Hari diambil" = jumlah hari kerja yang dipotong, lalu Submit.
2. Sesudah Lebaran dan log mesin lengkap, pastikan Working Hour tanggal itu sudah dihitung.
3. Sebelum slip gaji dibuat, buka Cuti Bersama itu, klik **Terapkan Ulang ke Absensi**.
4. Periksa beberapa karyawan: saldo cukup dibayar, saldo habis dipotong.

## Membatalkan
1. Cancel Cuti Bersama (klasifikasi absensi yang diisinya dikosongkan, kecuali periode Final).
2. Matikan saklar: hitungan kembali ke 12 hari sekaligus.

Field tambahan boleh tetap ada. Restore backup hanya bila benar-benar perlu, karena data sesudah backup akan hilang.
