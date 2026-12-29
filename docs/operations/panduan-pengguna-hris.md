# Panduan Pengguna HRIS (draf)

Disusun 29 Desember 2026 dari menu dan tombol di kode. Belum dicoba oleh HRD; bila tampilan berbeda, perbarui dokumen ini.

## 1. Dasar
| Istilah | Arti |
|---|---|
| Raw Log | Satu kali tap di mesin |
| Working Hour | Ringkasan satu karyawan untuk satu hari (jam masuk, pulang, telat, lembur) |
| Periode Gaji | Rentang tanggal yang digaji |
| Slip Gaji | Hasil hitungan per karyawan |

Alur: tap di mesin, Raw Log, Working Hour, Periode Gaji, Slip.

## 2. Persiapan awal (sekali)
1. **Data Karyawan**: tanggal gabung, department, No Induk, dan ID mesin terisi.
2. **Shift**, **Shift Rotation**, **Grup Karyawan**, **Shift Assignment**: tiap karyawan punya jadwal.
3. **Hari Libur**: hanya tanggal merah.
4. **Device**: mesin absensi terdaftar.
5. **Komponen Gaji**, **Gaji Pokok**, **Jadwal Gaji**, **Tarif BPJS**.

Contoh: karyawan tanpa jadwal akan tampil "Tidak Terjadwal" di Working Hour.

## 3. Harian (HRD atau IT)
1. Ambil log: **Konsol Mesin**, tombol **Tarik Log**, atau kirim dari Device Tool. Penarikan tidak berjalan otomatis selama scheduler dijeda dan agen belum dipasang.
2. Cek **Riwayat Pull**.
3. **Working Hour**, tombol **Hitung Ulang** atau **Hitung Periode**.
4. Buka **Perlu Ditinjau**: klasifikasikan Tidak Hadir, perbaiki Tidak Lengkap.

## 4. Cuti
| Keperluan | Menu |
|---|---|
| Ajukan dan setujui | Pengajuan Cuti (Save, lalu Submit) |
| Lihat saldo | Laporan Saldo Cuti |
| Isi sisa tahun lalu | Saldo Cuti: Unduh Template Sisa Cuti, lalu Impor Sisa Cuti |
| Cuti Lebaran | Cuti Bersama; sebelum slip dibuat klik Terapkan Ulang ke Absensi |

Contoh: saldo 2 dan mengajukan 3 hari, maka 1 hari ditandai melebihi saldo dan dipotong. Aturan lengkap: [../business/aturan-cuti.md](../business/aturan-cuti.md).

## 5. Tiap periode gaji
| # | Menu | Tindakan |
|---|---|---|
| 1 | Working Hour | Hitung Periode untuk seluruh tanggal |
| 2 | Working Hour | Selesaikan yang Perlu Ditinjau |
| 3 | Periode Gaji | Periksa Kesiapan; status Draft |
| 4 | Periode Gaji atau Slip Gaji | Buat Slip |
| 5 | Slip Gaji | Periksa angka dan peringatan |
| 6 | Periode Gaji | Tinjau, lalu Finalkan |
| 7 | Laporan | Daftar Transfer Gaji, Biaya Tenaga Kerja |

Rincian: [panduan-hrd-periode-gaji.md](panduan-hrd-periode-gaji.md).

## 6. Masalah umum
| Gejala | Periksa |
|---|---|
| Working Hour kosong di daftar | Filter bulan berjalan; hapus filternya |
| Karyawan tidak punya jam | Raw Log ada? ID mesin cocok? (Perbandingan User Mesin) |
| Tidak Terjadwal | Shift Assignment atau Grup Karyawan |
| Slip tidak dibuat | Working Hour belum dihitung atau Gaji Pokok kosong |
| Cuti tahunan tidak bisa diajukan | Tanggal gabung karyawan kosong |

## 7. Penting
- Coba hal baru di site uji lebih dulu.
- Jangan memberi peran System Manager kepada pengguna biasa.
- Data gaji dan data karyawan bersifat rahasia; jangan disimpan di repo.
