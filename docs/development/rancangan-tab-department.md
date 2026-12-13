# Rancangan Tab Department (Device Tool 0.9.17)

Status: rancangan disetujui 13 Des 2026; kode belum teruji.

## 1. Keputusan

| Hal | Keputusan |
|---|---|
| Letak | Tab kedua di Device Tool: Karyawan, Department, Kirim ke Mesin, dan seterusnya |
| Sumber utama | HRIS Department di server (K-136). Salinan lokal hanyalah cermin |
| Tulis ke HRIS | Cara A: token agen yang sama, ditambah saklar `hris_department_write` di site_config server (bawaan mati) |
| Boleh | Membuat department baru (Company wajib, induk wajib berstatus Is Group); mengubah induk dan status aktif |
| Tidak boleh | Mengubah nama atau Company, mengubah Is Group department yang ada, menghapus |
| Hak akses lokal | Lihat, ubah lokal, dan tarik: manager ke atas. Unggah: administrator |

## 2. Alasan batas

`HRIS Department` adalah NestedSet. Nama dokumen dibentuk server (`{nama} - {singkatan company}`). Nama dan Company dikunci setelah tersinkron ke Department ERPNext, dan setiap simpan memicu sinkron ke ERPNext (`department_sync`). Department baru dari Device Tool karena itu ikut membuat Department ERPNext.

## 3. Data lokal

- `department_hris` tetap cermin HRIS. Isinya diganti penuh setiap kali Tarik dari HRIS.
- Skema v12 menambah tabel `department_ubah` (perubahan lokal yang menunggu unggah): aksi (`baru` atau `ubah`), kode, nama, company, induk, is_group, aktif, status (`menunggu`, `gagal`, `terunggah`), pesan, dibuat, oleh, diunggah. Tabel lama tidak diubah.
- Perubahan lokal tidak hilang saat Tarik dari HRIS. Yang nilainya sudah sama dengan HRIS dibersihkan otomatis.

## 4. Alur unggah

1. Uji kering (`uji=1`): server memeriksa semua perubahan tanpa menulis.
2. Bila semua lolos dan pengguna mengonfirmasi, unggah sungguhan (`uji=0`).
3. Per perubahan memakai savepoint: satu gagal tidak membatalkan yang lain.
4. Setelah unggah, salinan ditarik ulang dari HRIS.

## 5. Server

Endpoint baru `karyawan_api.simpan_department` (POST, token agen). Logika inti `terapkan_department(perubahan, uji, oleh)` terpisah dari autentikasi supaya bisa diuji di bench console. Maksimal 100 perubahan per permintaan. Tiap perubahan tercatat sebagai Comment di dokumen department.

## 6. Batas versi pertama

- Induk department baru hanya dari department yang sudah ada di HRIS (dua tingkat department baru harus dua kali unggah).
- Tidak memindahkan karyawan antar department (menyentuh Employee, dibahas terpisah).
- Menulis dengan token agen berarti pemegang token bisa mengubah department bila saklar server menyala. Pindah ke API key per user bila risiko ini tidak dapat diterima.

## 7. Uji

1. Bench console `hris-uji.local`: panggil `terapkan_department` dengan `uji=True`, lalu `uji=False` pada department uji.
2. Device Tool diarahkan ke `hris-uji.local` untuk uji tambah, ubah, tarik, unggah.
3. Produksi: saklar tetap mati sampai uji lolos.
