# Catatan Sesi 11 Desember 2026: Device Tool (verifikasi K1, K2 hapus, bukti fisik)

Ringkasan keadaan: [status.md](status.md). Catatan teknis SDK: [../development/device-tool-k1-dan-catatan-sdk.md](../development/device-tool-k1-dan-catatan-sdk.md). Rancangan lanjutan: [../development/pilot-kirim-karyawan-asli.md](../development/pilot-kirim-karyawan-asli.md).

Semua klaim "terbukti" berasal dari keluaran yang ditempel pengguna. Nama dan alamat mesin tidak dicantumkan.

## 1. Hasil sesi

| Hal | Hasil |
|---|---|
| Penyebab verifikasi K1 "Gagal" | Dua hal: (1) urutan baca salah akibat commit sebelumnya, (2) bacaan 1272 dari mesin berbeda dari master 1264 oleh blok sisipan 8 karakter yang tidak dikenali aturan lama |
| Perbaikan | `SSR_GetUserInfo` kembali sebelum baca jari; `CocokJari.SisipanSebelumUjung` ditambahkan di samping `EkorNol` |
| Verifikasi di mesin | Sukses 1 (kiriman ID uji) |
| Jari dikenali fisik | Terbukti untuk satu kasus (ID uji, satu jari, satu mesin): tap gagal saat user tidak ada, tap berhasil setelah kiriman aplikasi |
| K2 hapus user dari mesin | Tahap 1 sampai 4 selesai untuk ID uji. Hapus lewat menu terverifikasi |
| Skrip uji mesin | Dipindah ke repo (`tools/device_tool/skrip_mesin`) agar bisa dipakai di PC rumah |

## 2. Kronologi

| Waktu (WIB) | Kejadian |
|---|---|
| 09:15 | Skrip bagian a dijalankan di mesin yang sudah bersih (`ada=False`): hasilnya tidak menjawab apa pun |
| 09:25 | Fungsi `Tambal` tidak ada di jendela PowerShell baru (fungsi hanya hidup di jendela tempat ia ditempel). Berkas tidak berubah; build "Berhasil" menyesatkan. Skrip berdiri sendiri dibuat. Tambalan urutan baca terpasang (`Hasil tambal: True`) |
| Sekitar 09:40 | Skrip cek ekor: 1272 dengan hash penuh benar, tetapi potongan 1264 berhash `afa9efc9` (bukan master) dan 8 karakter terakhir bukan `AAAAAAAA`. Dugaan ekor nol gugur |
| Sekitar 09:50 | Kirim ulang ID uji ke satu mesin produksi: dialog masih Gagal (panjang 1264/1272), tetapi jari terbaca di sambungan baru. Masalah urutan baca selesai |
| Sekitar 10:00 | `bandingkan_jari.ps1` di dua mesin: membuang 8 karakter di posisi 1262 memberi hash master. API `GetUserTmpExStr` dan `SSR_GetUserTmpStr` identik |
| 10:33 | Tambalan `CocokJari` di `Verifikasi` terpasang; build berhasil |
| Sekitar 10:40 | Hapus ID uji dengan `hapus_uji.ps1`: putaran pertama "Sesudah" masih `ada=True` (sambungan sama), putaran kedua `ada=False` |
| 10:48 | `hapus_uji.ps1` ditambal agar mencetak bukti dari sambungan baru |
| Sekitar 10:50 | Layar kirim: Sukses 1 setelah tambalan. Log mesin lokal memuat tap ID uji tanggal 7 dan 11 Des (sebelum kiriman ulang) |
| 12:32 | Layar hapus (K2 tahap 3) dan metode `HapusDariMesin` terpasang; build berhasil |
| 12:55 | Hapus ID uji lewat menu: terhapus dan terverifikasi; Cek user terpisah: tidak ada |
| 13:22 | Setelah kirim ulang lewat aplikasi: Cek user menyatakan ADA. Tap di mesin berhasil (sebelumnya gagal) |

## 3. Temuan teknis

Rincian di [device-tool-k1-dan-catatan-sdk.md](../development/device-tool-k1-dan-catatan-sdk.md). Ringkas:

- Bacaan jari 1272 = master 1264 dengan blok 8 karakter di posisi 1262 (2 karakter sebelum ujung). Isi blok belum diketahui. Teramati pada dua mesin untuk satu jari.
- `SSR_GetUserInfo` harus dipanggil sebelum jari dibaca. Pada satu mesin, `ReadAllTemplate` lalu langsung baca memberi hasil kosong.
- Bacaan di sambungan yang sama setelah menulis atau menghapus menyesatkan. Verifikasi memakai sambungan baru.

## 4. Commit

| Commit | Isi |
|---|---|
| `a8b4efd` (di origin; lokal `ecd19d1`) | K1: `SSR_GetUserInfo` sesudah jari dibaca. **Salah**, sudah dikoreksi |
| `d77c7aa` | `CocokJari.cs`, `UjiCocokJari.cs`, `jalankan_cocok_jari.ps1` (15 dari 15) |
| `0981a18` | Skrip mesin dipindah ke `skrip_mesin` |
| `2c0185f` | `KirimMesinTulis.cs`: `SSR_GetUserInfo` sebelum jari, `CocokJari` di `Verifikasi` |
| `478bc8d` | `hapus_uji.ps1`: bukti dari sambungan baru |
| `f54aa81` | K2 tahap 2: `HapusMesinTulis.cs` dan uji (21 dari 21) |
| `be78b2a` | K2 tahap 3: `HapusMesinForm.cs`, metode `HapusDariMesin` di `RencanaPanel.cs`. Tombol dipasang di commit berikutnya |

Sebelumnya pada rangkaian yang sama: `d1556c9` (K2 tahap 1), `2aac744` (penyaring department di Karyawan), `aa123ef` (label 0.9.14).

## 5. Kesalahan dan koreksi

| Kesalahan | Dampak | Koreksi |
|---|---|---|
| Memindahkan `SSR_GetUserInfo` ke sesudah baca jari atas dugaan tanpa bukti | Verifikasi kosong di satu mesin | Dikembalikan (`2c0185f`) |
| Menyebut "1272 = 1264 + `AAAAAAAA`" sebagai fakta; asalnya hanya komentar kode | Aturan `EkorNol` tidak menjangkau bentuk sebenarnya | Diuji dan digugurkan; `CocokJari` ditambahkan |
| Skrip tambalan memakai fungsi `Tambal` yang tidak ada di jendela baru | Tambalan tidak terpasang, "Berhasil" menyesatkan | Skrip berdiri sendiri; build hanya dijalankan bila `Hasil tambal: True` |

## 6. Keadaan akhir

| Hal | Keadaan |
|---|---|
| ID uji di mesin | Ada di sebagian mesin (hasil kiriman 9 dan 11 Des). Audit dan pembersihan lewat menu hapus belum dilakukan di semua mesin |
| Jari kiriman aplikasi | Dikenali fisik untuk satu kasus |
| Karyawan asli | Belum dikirim. Rancangan pilot disusun |
| Uji `T10` | Belum diperiksa terhadap `HapusMesinTulis.cs` |
| Log absensi lokal | Memuat tap ID uji; jangan dikirim ke HRIS |

## 7. Langkah berikutnya

1. Bersihkan ID uji di mesin-mesin yang masih memuatnya (menu hapus; Tarik ulang dulu; jauhi jam masuk dan pulang).
2. Tarik log mesin sesudah tap 13:22 untuk memastikan entri tercatat (tanpa dikirim ke HRIS).
3. Putuskan mesin dan orang pilot, lalu uji kering sesuai [pilot-kirim-karyawan-asli.md](../development/pilot-kirim-karyawan-asli.md).
4. Periksa uji `T10` dan sesuaikan.
5. Putuskan apakah kunci `999xx` pada layar hapus perlu pelonggaran terbatas (hanya bila disetujui).
