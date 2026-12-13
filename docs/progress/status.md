# Status Proyek

Diperbarui: 13 Desember 2026

Ringkasan kondisi terkini. Rincian sesi: [session-log-2026-12-13.md](session-log-2026-12-13.md) (Device Tool: tab Kirim ke Mesin, dialog Tambah Pembagian), [session-log-2026-12-12.md](session-log-2026-12-12.md) (Device Tool: tab Penempatan, K3, perbaikan uji), [session-log-2026-12-11.md](session-log-2026-12-11.md) (Device Tool: verifikasi K1, K2 hapus, bukti fisik), [session-log-2026-12-10.md](session-log-2026-12-10.md) (Device Tool: K1, verifikasi jari), [session-log-2026-12-08.md](session-log-2026-12-08.md) (Device Tool), [session-log-2026-12-05.md](session-log-2026-12-05.md) (server). Versi panjang sebelumnya ada di riwayat git berkas ini.

Rujukan: [go-live.md](go-live.md) (migrasi K-102), [../operations/go-live-infrastruktur-erp.md](../operations/go-live-infrastruktur-erp.md), [../decisions/keputusan-2026-12-04-jawaban-hrd.md](../decisions/keputusan-2026-12-04-jawaban-hrd.md), [../decisions/README.md](../decisions/README.md), [serah-terima-17nov2026.md](serah-terima-17nov2026.md).

## 1. Gambaran

HRIS adalah custom app Frappe v16 (`hris`) yang berdampingan dengan ERPNext dan HRMS. HRIS dibuat mandiri (K-18): dari HRMS hanya Employee dan Company yang dipakai; jembatan ke akuntansi ERPNext ditunda (K-19). Shift dan absensi memakai HRIS, bukan Shift Type HRMS.

| Bagian | Isi |
|---|---|
| Modul | HRIS Core, HRIS Attendance, HRIS Employee Data, HRIS Payroll, HRIS Reports |
| Aplikasi pendamping | Device Tool (Windows, C#) di `tools/device_tool`; ringkasan di [../development/device-tool-0.9.x-master-user.md](../development/device-tool-0.9.x-master-user.md), [../development/device-tool-0.9.x-penempatan.md](../development/device-tool-0.9.x-penempatan.md), [../development/device-tool-k1-dan-catatan-sdk.md](../development/device-tool-k1-dan-catatan-sdk.md), dan rancangan [../development/pilot-kirim-karyawan-asli.md](../development/pilot-kirim-karyawan-asli.md) |

## 2. Lingkungan

| Hal | Kondisi |
|---|---|
| Production | `erp.ciptamebel.co.id`: VPS nginx (SSL, berlaku s/d 3 Mar 2027, perpanjangan teruji) ke tailnet ke nginx VM ke gunicorn; layanan dijalankan supervisor |
| Layanan | 7 dari 7 program supervisor `RUNNING`. socketio diperbaiki 5 Des (PATH node nvm di `config/supervisor.conf`; hilang bila `bench setup supervisor` diulang atau versi node berganti) |
| Realtime | WebSocket 101. Galat autentikasi `Unauthorized: fetch failed` disebabkan `developer_mode` 1 di `common_site_config` (Node memanggil domain:8000); diperbaiki 5 Des. Uji ulang browser belum dilaporkan |
| developer_mode | common 0; `hris-uji.local` 1 (site_config); erp 0 |
| Scheduler | `pause_scheduler` 1 (common). Enable Scheduler erp 1, hris-uji 0. HRIS tidak punya job terjadwal. Aktivasi belum diputuskan |
| Site uji | `hris-uji.local`, dijalankan manual `bench --site hris-uji.local serve --port 8001`, hanya lokal; jangan `bench start` (bentrok port supervisor) |
| Bench | Satu bench dipakai bersama; satu atau dua bench belum diputuskan |
| Versi | frappe 16.53.0, erpnext 16.52.1, hrms 16.52.0; app `wms` masih di cabang fitur |
| Cara restart | `sudo supervisorctl restart all` (bukan `bench start`) |

Data produksi (4 sampai 5 Des 2026):

| Data | Jumlah |
|---|---|
| HRIS Employee / Employee ERPNext | 1.078 / 1.078 (semua sinkron Berhasil) |
| HRIS Working Hour / Raw Log | 1.081 / 38.612 |
| HRIS Holiday | 19 (libur nasional 25 Des 2026 dan 2027; cuti bersama belum) |
| HRIS Leave Type | 5 |
| HRIS Employee Pay, Payroll Period, Payroll Slip | 0, 0, 0 (penggajian belum dipakai) |
| HRIS Payroll Schedule / Pay Component / Department Rule | 2 / 6 / 1 |
| HRIS PPh21 TER Rate | 0 |

Tabel G1 sampai G4 sudah ada di produksi (koreksi dari catatan sebelumnya yang menyebut "perlu verifikasi").

## 3. Fitur yang sudah ada

| Area | Isi (rujukan keputusan di `../decisions/`) |
|---|---|
| Attendance | HRIS Device, Raw Log, Shift, Employee Group, Rotasi, Shift Assignment, Holiday, Working Hour (hitung, hitung ulang massal, jam koreksi C4, klasifikasi absen K-131, hapus massal 6b), Konsol Mesin, jalur data (pull, agen Windows, Device Tool) |
| Employee Data | HRIS Employee (sinkron satu arah ke Employee ERPNext, K-102), HRIS Department dan Department Rule (K-136), Device User, kartu profil, generator ID Finger |
| Payroll | Jadwal gaji, Periode (K-128), Employee Pay (K-127), Slip (K-130), komponen gaji (K-140, K-141), BPJS angka tetap (K-133), PPh 21 TER (K-134, K-142), Payroll Summary, laporan biaya tenaga kerja |
| Cuti dan lembur libur (G1 sampai G4) | Leave Type, Leave Request, Leave Balance, Collective Leave, lembur hari libur; [g1-g4-2des2026.md](g1-g4-2des2026.md) |

## 4. Belum selesai atau menggantung

| Hal | Kondisi | Berwenang |
|---|---|---|
| Uji realtime | Ulangi di browser setelah perbaikan developer_mode | IT |
| Cuti bersama | Model belum diputuskan: Holiday (tidak memotong cuti) atau Collective Leave (memotong 12 hari); 24 Des 2026 mendesak | Efendy, HRD |
| Gaji per karyawan | HRIS Employee Pay 0; templat dari HRD | HRD |
| Scheduler | Hentikan 8 job HRMS berisiko (uji kering selesai, SIMPAN belum), lalu putuskan aktivasi | Efendy |
| PPh 21 | Ditunda (keputusan 4 Des) | Efendy, HRD |
| Fitur dari jawaban HRD | Format slip, berkas transfer bank, laporan HRD standar, jatah cuti sebagai pengaturan | Sesi berikutnya |
| Uji asap dan per peran produksi | Belum dilaporkan | IT |
| Keamanan | 2FA peran sensitif; kata sandi bawaan Device Tool; reboot VPS (63 pembaruan) di luar jam kerja | IT |
| Device Tool | Penempatan, Rencana kirim, K1 (kirim user dan jari ke satu mesin), dan K2 (hapus user dari satu mesin, hanya ID uji `999xx`) berjalan. Verifikasi jari K1 terbukti Sukses di satu mesin (11 Des) dan jari kiriman aplikasi terbukti dikenali fisik untuk satu kasus (ID uji, satu jari, satu mesin). Penyaring department di Karyawan sudah ada. Sejak 12 Des: Penempatan tampil sebagai tab (tombol di Karyawan berpindah ke tab), K3 (perbarui nama user di mesin sesuai master) terbukti di mesin (11992 diselaraskan di 6 mesin, jari utuh) dan batas nama 24 huruf terbukti di satu model mesin; rincian [../development/k3-ubah-nama-mesin.md](../development/k3-ubah-nama-mesin.md). Tombol Konfirmasi terpilih di Master user (maks 50 ID, hanya draf atau manual, privilege User) terbukti di layar dan 12 uji tiruan; istilah di [../development/istilah-device-tool.md](../development/istilah-device-tool.md). Sejak 13 Des (versi 0.9.16, di PC pengembang, belum di-commit): tab Penempatan berganti nama Kirim ke Mesin, tombol Penempatan di Karyawan dihapus, dialog Tambah Pembagian dengan pencarian, pilih banyak, dan pemisah `;`; kolom Nama dan Department di dialog masih kosong untuk ID tanpa data aplikasi lama (perbaikan disiapkan, belum teruji). Tab Department (tarik dari dan unggah ke HRIS) sudah dirancang, belum dibuat; rincian [session-log-2026-12-13.md](session-log-2026-12-13.md). Belum: K3 massal, kirim karyawan asli (rancangan pilot ada), hapus ID asli, layar pilih jari konflik, uji lintas model mesin, penyesuaian uji `T10`. Wajah dilewatkan. Rincian: [../development/device-tool-k1-dan-catatan-sdk.md](../development/device-tool-k1-dan-catatan-sdk.md) | IT |
| Keputusan terbuka | Payroll Manager, satu atau dua bench, lisensi dan merek, nasib `test.local` | Efendy, HRD |
| Dokumentasi | `data-model.md`, `api.md`, nomor K keputusan 4 Des, `SECURITY.md` (kontak menunggu konfirmasi) | IT |

## 5. Langkah berikutnya

1. Uji realtime di browser.
2. Putuskan model cuti bersama, lalu impor 24 Des 2026.
3. Jalankan penghentian 8 job HRMS, lalu putuskan aktivasi scheduler.
4. Templat Employee Pay untuk HRD.
5. Uji asap dan per peran di produksi.
6. Device Tool: bersihkan ID uji di mesin yang masih memuatnya (menu hapus), putuskan mesin dan orang pilot, uji kering, lalu kirim karyawan asli bertahap sesuai [../development/pilot-kirim-karyawan-asli.md](../development/pilot-kirim-karyawan-asli.md).
7. Device Tool: uji dialog Tambah Pembagian, commit 0.9.16, lalu tab Department (tahap 3 dan 4, lihat [session-log-2026-12-13.md](session-log-2026-12-13.md)).

## 6. Catatan verifikasi

Disusun dari keluaran skrip dan tangkapan layar yang dilaporkan sampai 13 Des 2026; belum diverifikasi ulang terhadap kode di luar `apps/frappe/realtime/utils.js` dan `tools/device_tool` (Penempatan, K1, K2, verifikasi jari, dialog Tambah Pembagian). Bagian Device Tool berdasarkan uji di PC pengembang dan mesin absensi. Perubahan kode Device Tool sampai K2 tahap 3 dan tombol hapus sudah ter-commit dan ter-push; perubahan 13 Des (0.9.15 dan 0.9.16) belum.
