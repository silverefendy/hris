# Sesi 13 Desember 2026: Device Tool, tab Kirim ke Mesin

Catatan sesi. Kode Device Tool di bawah ini baru terpasang di PC pengembang dan belum di-commit saat catatan ini ditulis.

## 1. Latar

Efendy menilai tampilan tab Penempatan (Device Tool 0.9.14) berantakan: tombol ganda di tab Karyawan, header kolom terpotong, istilah "Penempatan" dan "Aturan" rancu, dan dialog tambah hanya menerima ID yang diketik.

## 2. Keputusan Efendy

| Hal | Keputusan |
|---|---|
| Nama tab | "Kirim ke Mesin" (bukan "Sebar ke Mesin") |
| Tombol "Penempatan..." di tab Karyawan | Dihapus |
| Urutan tab | Karyawan, Department, Kirim ke Mesin, dan seterusnya |
| Tab Department | Bisa input dan ubah department. Simpan lokal dan tarik dari HRIS dan unggah ke HRIS (opsi A dan B sekaligus) |
| Pilih user | Cari berdasarkan ID, nama, atau department; blok dengan Ctrl atau Shift |
| Ketik manual | Dipisah titik koma (;), bukan koma, karena nama bisa memuat gelar seperti ",SE" |
| Daftar "Dipilih" terpisah | Disetujui (mengikuti saran): pilihan tidak hilang saat kata pencarian berganti |

## 3. Perubahan kode (tools/device_tool, belum di-commit)

| Berkas | Perubahan |
|---|---|
| `src/KaryawanPanel.cs` | Tombol "Penempatan..." dihapus |
| `src/MainForm.cs` | Tab menjadi "Kirim ke Mesin"; versi 0.9.15, lalu 0.9.16 |
| `src/PenempatanForm.cs` | Sub-tab: Daftar Pembagian, Cek per Orang, Ringkasan, Rencana Kirim. Tombol "Tambah Pembagian...". Kolom "Target". Tinggi header grid dikunci 32 px tanpa bungkus teks |
| `src/PenempatanBanyak.cs` | Ditulis ulang: dialog Tambah Pembagian dengan pencarian, pilih banyak, daftar Dipilih, ketik manual dipisah `;`. `PecahId` tidak lagi memisah dengan koma dan spasi |

Tidak berubah: nama class, nama hak akses (`OnLihatPenempatan`, `OnUbahPenempatan`), struktur SQLite (`penempatan_aturan` tetap memakai nilai `department`, `orang`, `kecuali`; label tampilan dipetakan di dialog).

## 4. Hasil uji (13 Des 2026)

| Hal | Hasil |
|---|---|
| Skrip tahap 1 dan label sub-tab | Terpasang, `git diff --stat` 4 berkas |
| Dialog Tambah Pembagian | Tampil; pencarian, pilih banyak, dan daftar Dipilih bekerja (dua ID dipilih terlihat) |
| Kolom Nama dan Department di dialog | **Kosong** untuk ID yang hanya ada di mesin |

## 5. Temuan

- View `v_karyawan_lokal` mengambil nama dan departemen dari `induk_aplikasi_lama`, sehingga kosong untuk ID tanpa data aplikasi lama. Sumber yang lebih lengkap: `karyawan_hris` (salinan HRIS), lalu `nama_di_mesin`. Perbaikan disiapkan di sesi yang sama; hasilnya belum dilaporkan.
- `HRIS Department` adalah NestedSet. Nama dokumen `{department_name} - {abbr}`; Company wajib selain akar; induk harus Is Group; nama dan Company tidak boleh diubah setelah tersinkron ke Department ERPNext; setiap simpan memicu sinkron ke ERPNext (`department_sync`). Ini membatasi apa yang boleh diubah dari Device Tool.
- Endpoint `get_department` saat ini baca-saja dan memakai token agen. Belum ada endpoint tulis.
- Tabel lokal `department_hris` sudah ada (nama, induk, aktif, disalin, nama_tampil, company, is_group); tahap Department akan memakainya.

## 6. Belum dikerjakan

| Tahap | Isi |
|---|---|
| 3 | Tab Department lokal (tambah dan ubah), kemungkinan skema SQLite v12 (kolom status ubah) |
| 4 | Tarik dan unggah ke HRIS, termasuk endpoint tulis di server dengan cek role dan model autentikasi yang masih harus diputuskan |
| Pembersihan | Dialog lama `PenempatanDialog` di `PenempatanForm.cs` tidak terpakai |

## 7. Langkah berikutnya

1. Jalankan perbaikan kolom Nama dan Department, lalu uji 10 langkah dialog dan sub-tab Cek per Orang.
2. Commit kode setelah uji lolos.
3. Putuskan model autentikasi tulis dan batas ubah department, lalu kerjakan tahap 3 dan 4.
