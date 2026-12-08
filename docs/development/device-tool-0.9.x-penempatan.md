# Device Tool 0.9.x: Penempatan, Rencana kirim, dan rancangan K1

Diperbarui: 8 Desember 2026. Berlaku untuk `tools/device_tool` sampai commit `68e7e92`.

## 1. Penempatan (aturan user ke mesin)

- Aturan disimpan di tabel lokal `penempatan_aturan` (skema v11). Tipe aturan: department, orang, kecuali.
- Hasil per ID dihitung dari aturan dan tidak disimpan.
- Pratinjau per orang memakai kotak centang dan tombol "Kecualikan yang dicentang". "Hapus" di pratinjau berarti menambah aturan `kecuali` (aturan sumber tidak dihapus).
- Tab Aturan: kolom No. dan Nama, hapus dan aktif/nonaktif massal.
- Hak akses: manager ke atas.

## 2. Rencana kirim

Tab yang membandingkan hasil aturan dengan snapshot user mesin. Hanya membaca database lokal.

| Kategori | Arti |
|---|---|
| Perlu ditambah | Ada di aturan, belum ada di mesin |
| Sudah sesuai | ID dan nama cocok |
| Nama berbeda | ID ada, nama berbeda (nama dibandingkan: huruf kecil, isi kurung dibuang, spasi dirapikan) |
| Di mesin, tidak di aturan | Ada di mesin, tidak ada di aturan |
| Tidak diketahui master | ID tidak ada di master user |

- Snapshot dianggap usang bila lebih dari 7 hari (`PenempatanRencana.BatasUsangHari`).
- Hasil dapat diekspor ke CSV.
- Berkas: `PenempatanDb.cs`, `PenempatanForm.cs`, `PenempatanRencana.cs`, `RencanaPanel.cs`. Uji: `uji_sqlite/UjiRencana.cs` dan `jalankan_rencana.ps1` (R1-R11).

## 3. Rancangan K1: kirim user dan jari ke satu mesin (disetujui, kode belum dibuat)

| Aspek | Isi |
|---|---|
| Isi | Kirim user kategori "Perlu ditambah" ke satu mesin, beserta sidik jari dari `template_master` (kotak centang "Sertakan sidik jari", bawaan tercentang) |
| Alur | Pilih mesin, tarik ulang user mesin tujuan (hanya membaca), hitung ulang rencana, daftar centang, konfirmasi dua kali, kirim, baca ulang dan cocokkan |
| Jari bermasalah | Jari yang isinya berbeda antar mesin dilewati dan ditandai; user tanpa jari di master tetap dikirim dan ditandai "tanpa jari" |
| Tidak dilakukan | Tidak menghapus apa pun; user yang sudah ada di mesin dilewati, tidak ditimpa |
| Batas | Maksimal 20 user per klik (angka awal) |
| Konfirmasi | Ringkasan jumlah dan contoh nama, lalu mengetik nama mesin tujuan |
| Pencatatan | Hasil dicatat di catatan aktivitas |
| Uji | Mulai dari ID uji (awalan 999), satu mesin dulu, satu ID uji per model mesin, lalu ID nyata satu per satu |

Jalur tulis yang dipakai ulang (sudah terbukti di uji pemindahan jari): urutan `EnableDevice(false)`, `SSR_SetUserInfo`, `SetUserTmpExStr`, `RefreshData`, `EnableDevice(true)` dalam `try/finally`.

### Belum terbukti

- Jari berfungsi bila dipindah antar model mesin berbeda (uji baru satu pasangan model).
- Batas panjang nama yang diterima mesin.
- Perilaku mesin bila ID sudah ada (K1 menghindarinya dengan melewati ID yang sudah ada).

## 4. Masalah terbuka

| Hal | Kondisi |
|---|---|
| Jari beda antar mesin | Perlu layar pilih manual; kolom waktu tarik bukan waktu daftar |
| Tampilan "Buka catatan" | Baris ekspor rencana tidak tampil, padahal berkas log benar; belum diselidiki |
| Cadangan database lokal | Folder `bin/data/db` membesar; usulan simpan 3 terbaru |
| Warning CS0649 `sibuk` | Di `DatabaseForm.cs`, tidak mengganggu, rapikan saat berkas disentuh |

## 5. Pengingat

- Aplikasi tidak menghapus data di mesin. Menulis ke mesin hanya dengan konfirmasi terpisah, dan awalnya hanya ID uji.
- Data biometrik sangat sensitif: template terenkripsi, akses terbatas, persetujuan karyawan. Dasar hukum (UU PDP) perlu dikonfirmasi ke legal atau HRD.
- Jangan commit `hdt.sqlite` atau folder `data`.
