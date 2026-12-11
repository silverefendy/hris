# Device Tool: K1, K2, Tab Penempatan, dan Catatan SDK

Diperbarui: 11 Desember 2026. Berlaku untuk Device Tool 0.9.x (`tools/device_tool`).

Dokumen ini mencatat apa yang sudah terbukti, apa yang masih dugaan, dan aturan uji untuk jalur kirim (K1) dan hapus (K2) user dan jari ke dan dari mesin. Alamat dan nama mesin sengaja tidak dicantumkan.

## 1. Ringkasan

| Hal | Status |
|---|---|
| K1: kirim user dan jari ke satu mesin | Berjalan. Isi di mesin identik dengan master (terbukti lewat Ambil sidik jari pada lima mesin) |
| Verifikasi akhir jari K1 | **Terbukti di satu mesin (11 Des)**: Sukses 1 untuk ID uji. Menerima tiga bentuk: isi sama persis, ekor `AAAAAAAA`, atau sisipan 8 karakter di posisi (panjang tulis dikurangi 2) |
| Jari dikenali secara fisik | **Terbukti untuk satu kasus**: ID uji, satu jari, satu mesin. Tanpa user di mesin, tap gagal; setelah kiriman aplikasi, tap berhasil. Belum: jari user asli, mesin lain, lebih dari satu jari |
| K2: hapus user (dan jarinya) dari satu mesin | Berjalan untuk ID uji `999xx`. Tahap awal dikunci ke `999xx` di dua lapis (bagian 6) |
| Tab Penempatan | Sudah menjadi tab utama. Layar yang menulis ke mesin tetap dialog |
| Wajah | Dilewatkan (bagian 5) |
| Kirim karyawan asli | Belum. Rancangan pilot: [pilot-kirim-karyawan-asli.md](pilot-kirim-karyawan-asli.md) |

## 2. Dua bentuk bacaan template jari

SDK mengembalikan template jari yang sama dalam dua bentuk. Contoh satu jari milik ID uji:

| Cara baca | Panjang | Hash (SHA-256 UTF-8, 8 heks pertama) |
|---|---|---|
| Bacaan langsung (`GetUserTmpExStr`) | 1272 | `ab42d227` |
| Master di database (baca massal) | 1264 | `130ce13d` |

Temuan 11 Des 2026 (dua mesin berbeda, ID uji yang sama, jari yang sama):

- Bentuk 1272 = master (1264) **ditambah blok 8 karakter yang disisipkan di posisi 1262, yaitu 2 karakter sebelum ujung**. Bila blok itu dibuang, hash kembali `130ce13d`. Posisinya sama di kedua mesin.
- Isi 8 karakter sisipan **belum diketahui**.
- Karena itu bentuk 1272 bukan "master ditambah di ujung" dan bukan awalan dari master.
- `GetUserTmpExStr` dan `SSR_GetUserTmpStr` memberi hasil identik (panjang dan hash) pada mesin yang diuji.
- Pola ini baru teramati untuk satu jari (satu ID uji). Belum terbukti berlaku untuk semua jari atau user.

Dugaan yang gugur: "1272 = 1264 ditambah 6 byte nol (`AAAAAAAA`) di ujung". Uji 11 Des: 8 karakter terakhir bukan `AAAAAAAA`, dan potongan 1264 pertama berbeda hash dari master. Fungsi `EkorNol` di `KirimMesinTulis.cs` masih dipertahankan sebagai salah satu bentuk yang diterima dan boleh dibersihkan nanti.

## 3. Urutan baca dan verifikasi K1

Catatan 10 Des (mesin lain, ID uji yang sama, tiap urutan dimulai dari sambungan baru):

| Urutan | Panjang |
|---|---|
| `RefreshData`, baca | 1272 |
| `RefreshData`, `ReadAllTemplate`, `SSR_GetUserInfo`, baca | 1272 |
| `ReadAllTemplate`, baca | 1264 |
| lalu `SSR_GetUserInfo`, baca lagi | 1264 |

Catatan 11 Des (satu mesin produksi, sambungan baru, setelah user dikirim aplikasi):

| Urutan | Hasil |
|---|---|
| Baca langsung | Terbaca, 1272 |
| `RefreshData`, baca | Terbaca, 1272 |
| `SSR_GetUserInfo`, baca | Terbaca, 1272 |
| `ReadAllTemplate`, `SSR_GetUserInfo`, baca | Terbaca, 1272 |
| `ReadAllTemplate`, **langsung baca** | **Kosong** (`False`, panjang 0) |

Aturan yang dipegang: **`SSR_GetUserInfo` dipanggil sebelum jari dibaca.** Penyebab perbedaan perilaku antar mesin dan keadaan belum diketahui.

Riwayat perbaikan:

- Commit `a8b4efd` (di origin; lokal `ecd19d1`) memindahkan `SSR_GetUserInfo` ke sesudah jari dibaca atas dugaan yang tidak terbukti. Akibatnya verifikasi di mesin itu kosong. **Perubahan itu salah.**
- Commit `2c0185f` mengembalikan `SSR_GetUserInfo` ke sebelum loop jari, dan menambah `CocokJari.SisipanSebelumUjung` di samping `EkorNol`.
- `CocokJari` (`d77c7aa`): logika murni, uji 15 dari 15. Mesin tiruan tidak menjangkau perilaku SDK; pembuktian sebenarnya adalah kiriman ID uji ke mesin.

Aturan penerimaan di `KirimMesinTulis.Verifikasi` (sambungan baru): isi sama persis, atau `EkorNol`, atau `CocokJari.SisipanSebelumUjung`. Selain itu Gagal.

Bacaan di **sambungan yang sama** setelah menulis atau menghapus menyesatkan. Yang dipercaya hanya sambungan baru.

## 4. Tab Penempatan

| Hal | Keputusan |
|---|---|
| Cara | `PenempatanForm` ditanam di halaman tab (`TopLevel = false`, mengisi halaman) lewat `Tanam(induk)`. Layar dimuat saat tab pertama dipilih dan dimuat ulang tiap kali dipilih lagi (`MuatUlang()`) |
| Hak akses | `Peran.Boleh` menampilkan pesan dan mencatat "Ditolak" bila peran kurang, sehingga dipanggil saat tab **dipilih**, bukan saat membangun tab. Bila ditolak, kembali ke tab Karyawan |
| Tombol "Penempatan..." di Karyawan | Tetap ada sebagai jalan kembali (dialog lama) |
| Tetap dialog | Layar kirim ke mesin dan layar hapus (menulis ke mesin, modal sebagai pengaman), login, konfirmasi, progres |
| Tahap berikutnya | Master user dan Lihat database, satu per sesi |

Tab Rencana kirim memuat tombol "Kirim user ke mesin..." dan "Hapus user dari mesin...".

## 5. Wajah

| Hal | Kondisi |
|---|---|
| Versi algoritma wajah antar mesin | Berbeda: 35, 7, dan 40 pada mesin yang berlainan. Setahu penulis, template wajah beda versi tidak saling kompatibel (belum diverifikasi) |
| Baca wajah (`GetUserFaceStr`, indeks 0 sampai 60) | Gagal pada dua mesin (versi 35 dan 7). `GetLastError` -4993, artinya belum diketahui |
| Kekuatan bukti | Uji pada mesin versi 7 **tidak konklusif**: ID yang dibaca belum tentu memiliki wajah di mesin itu |
| Keputusan 10 Des 2026 | Wajah dilewatkan. Bila perlu, wajah didaftarkan langsung di mesin absensi |
| Catatan hukum | Wajah dan sidik jari adalah data biometrik. Dasar hukum dan kewajiban (UU Pelindungan Data Pribadi) perlu dikonfirmasi ke sumber resmi atau konsultan hukum sebelum biometrik disimpan di aplikasi |

Bila dibuka lagi: daftarkan wajah untuk ID uji di mesin versi 7 lewat menu mesin, lalu baca dengan dua cara (langsung dan setelah `ReadAllTemplate`).

## 6. K2: hapus user dari satu mesin

Fungsi hapus sekarang ada, hanya lewat satu jalur: `HapusMesinTulis` (`src/HapusMesinTulis.cs`) dan layar `HapusMesinForm` (`src/HapusMesinForm.cs`), dibuka dari tab Rencana kirim. Hanya `SSR_DeleteEnrollData(1, id, 12)`. Fungsi "hapus semua data mesin" tidak dipakai.

| Tahap | Isi | Commit | Uji |
|---|---|---|---|
| 1 | `HapusMesinPilih` (logika memilih) | `d1556c9` | 23 dari 23 |
| 2 | `HapusMesinTulis` (penulis, mesin tiruan) | `f54aa81` | 21 dari 21 |
| 3 | `HapusMesinForm` dan tombol di `RencanaPanel.cs` | `be78b2a` dan commit tombol berikutnya | Compile-only di sandbox; dijalankan di PC pengembang |
| 4 | Uji di mesin | | 11 Des: 1 ID uji dihapus, terverifikasi (lihat bawah) |

Pengaman yang terpasang:

| No | Pengaman | Status |
|---|---|---|
| 1 | Cadangan wajib: ID ada di `user_master` **dan** punya minimal satu baris di `template_master` | Ada. Tanpa cadangan dilewati kecuali kotak "hapus walau belum ada cadangan" dicentang |
| 2 | Daftar eksplisit (kotak centang), tidak ada "hapus semua kecuali" | Ada |
| 3 | Pratinjau sebelum hapus | Ada (konfirmasi pertama memuat ID, nama, jumlah) |
| 4 | Konfirmasi ganda | Ada: ringkasan (tombol bawaan Tidak), lalu ketik nama mesin. Dialog kedua tanpa tombol Enter-untuk-lanjut |
| 5 | Batas per klik | Ada: bawaan 50, maksimum 100 |
| 6 | Hanya administrator | Ada: `Peran.Boleh("OnHapusMesin")` (aksi tak terdaftar otomatis level 5) dan `Peran.Level >= 5` di layar |
| 7 | Verifikasi baca ulang | Ada: **sambungan baru** setelah jeda 2 detik. `Sukses` hanya bila user terbukti sudah tidak ada |
| 8 | Catatan aktivitas | Ada: MULAI, satu baris per ID, SELESAI |
| 9 | Fungsi hapus di berkas tersendiri | Ada (`HapusMesinTulis.cs`). **Uji `T10` (kode sumber tidak boleh memuat fungsi penghapus) belum diperiksa terhadap berkas baru ini** dan perlu disesuaikan agar hanya berkas itu yang diizinkan |
| 10 | Mesin dinonaktifkan selama proses | Ada, tercentang bawaan. Selalu diaktifkan lagi di blok `finally`; kegagalan mengaktifkan dicatat sebagai PERINGATAN |
| 11 | Berhenti di galat pertama | Ada |

Kunci tahap awal (dua lapis, jangan dilepas tanpa persetujuan): `HapusMesinPilih.TahapAwalHanyaIdUji = true` dan `HapusMesinTulis.Periksa(..., hanyaIdUji)` menolak **seluruh daftar** bila ada ID yang bukan `999xx`.

Hasil uji mesin 11 Des 2026 (satu mesin produksi, satu ID uji): hapus lewat menu, terhapus dan terverifikasi (1, tanpa belum terverifikasi, gagal, atau tidak diproses). Cek user terpisah juga menyatakan tidak ada. Catatan aktivitas lengkap, tanpa PERINGATAN, dan mesin kembali aktif (tap berfungsi setelahnya).

Catatan perilaku SDK: setelah `SSR_DeleteEnrollData` bernilai `True`, `SSR_GetUserInfo` di sambungan yang sama masih bisa `True` padahal sambungan baru menunjukkan user sudah tidak ada. Selalu pakai sambungan baru.

Belum ada: hapus ID asli, pemilihan per department di layar hapus.

## 7. Aturan uji menulis ke mesin

- Hanya ID uji berawalan `999`, sampai pilot karyawan asli disetujui.
- Satu mesin, batas kecil per klik, jam sepi.
- Layar kirim mesin yang belum diuji lintas model tidak dibuka.
- Jangan menampilkan isi template jari. Cukup panjang dan hash.
- Jangan menempel Comm Key atau sandi ke obrolan atau dokumen.
- Setiap PC memiliki database terpisah. Uji yang membutuhkan master jari dijalankan di PC yang memegangnya, setelah `git pull` dan build.
- Log absensi ID uji yang ditarik ke database lokal tidak boleh dikirim ke HRIS.

## 8. Skrip uji

Skrip PowerShell 32-bit (COM `zkemkeeper.ZKEM`) ada di `tools/device_tool/skrip_mesin/`:

| Skrip | Fungsi |
|---|---|
| `bandingkan_jari.ps1` | Baca saja: bandingkan bacaan jari dengan hash master, cari blok sisipan |
| `cek_jari_ekor.ps1` | Baca saja: uji dugaan ekor `AAAAAAAA` (dugaan itu sudah gugur; nama berkas dipertahankan) |
| `cek_jari_uji.ps1` | Baca saja: lima urutan baca jari dan pindai jari 0 sampai 9 |
| `hapus_uji.ps1` | Hapus satu ID uji `999xx` di satu mesin, mencetak bukti dari sambungan baru |

Skrip meminta alamat mesin dan Comm Key saat dijalankan; keduanya tidak disimpan. Semuanya hanya menerima ID `999xx`. Logika murni diuji lewat `tools/device_tool/uji_sqlite` (`jalankan_cocok_jari.ps1`, `jalankan_hapus_pilih.ps1`, `jalankan_hapus_tulis.ps1`).

## 9. Rujukan

- [pilot-kirim-karyawan-asli.md](pilot-kirim-karyawan-asli.md)
- [device-tool-0.9.x-penempatan.md](device-tool-0.9.x-penempatan.md)
- [device-tool-0.9.x-master-user.md](device-tool-0.9.x-master-user.md)
- [device-tool-peran-dan-comm-key.md](device-tool-peran-dan-comm-key.md)
- [../progress/session-log-2026-12-11.md](../progress/session-log-2026-12-11.md)
- [../progress/session-log-2026-12-10.md](../progress/session-log-2026-12-10.md)
