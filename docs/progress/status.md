# Status Proyek

Diperbarui: 10 Desember 2026

Ringkasan kondisi terkini. Rincian sesi: [session-log-2026-12-10.md](session-log-2026-12-10.md) (Device Tool: K1, verifikasi jari), [session-log-2026-12-08.md](session-log-2026-12-08.md) (Device Tool), [session-log-2026-12-05.md](session-log-2026-12-05.md) (server). Versi panjang sebelumnya ada di riwayat git berkas ini.

Rujukan: [go-live.md](go-live.md) (migrasi K-102), [../operations/go-live-infrastruktur-erp.md](../operations/go-live-infrastruktur-erp.md), [../decisions/keputusan-2026-12-04-jawaban-hrd.md](../decisions/keputusan-2026-12-04-jawaban-hrd.md), [../decisions/README.md](../decisions/README.md), [serah-terima-17nov2026.md](serah-terima-17nov2026.md).

## 1. Gambaran

HRIS adalah custom app Frappe v16 (`hris`) yang berdampingan dengan ERPNext dan HRMS. HRIS dibuat mandiri (K-18): dari HRMS hanya Employee dan Company yang dipakai; jembatan ke akuntansi ERPNext ditunda (K-19). Shift dan absensi memakai HRIS, bukan Shift Type HRMS.

| Bagian | Isi |
|---|---|
| Modul | HRIS Core, HRIS Attendance, HRIS Employee Data, HRIS Payroll, HRIS Reports |
| Aplikasi pendamping | Device Tool (Windows, C#) di `tools/device_tool`; ringkasan di [../development/device-tool-0.9.x-master-user.md](../development/device-tool-0.9.x-master-user.md), [../development/device-tool-0.9.x-penempatan.md](../development/device-tool-0.9.x-penempatan.md), dan [../development/device-tool-k1-dan-catatan-sdk.md](../development/device-tool-k1-dan-catatan-sdk.md) |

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
| Device Tool | Penempatan, Rencana kirim, dan K1 (kirim user dan jari ke satu mesin) berjalan; tab Penempatan terpasang. Perbaikan urutan baca verifikasi jari terpasang di PC pengembang tetapi belum dibuktikan di mesin. Jari ditulis lewat jalur baru belum terbukti dikenali secara fisik. Wajah dilewatkan. Belum ada: kirim karyawan asli, hapus banyak ID, penyaring department di Karyawan, layar pilih jari konflik, uji lintas model mesin. Rincian: [../development/device-tool-k1-dan-catatan-sdk.md](../development/device-tool-k1-dan-catatan-sdk.md) | IT |
| Keputusan terbuka | Payroll Manager, satu atau dua bench, lisensi dan merek, nasib `test.local` | Efendy, HRD |
| Dokumentasi | `data-model.md`, `api.md`, nomor K keputusan 4 Des, `SECURITY.md` (kontak menunggu konfirmasi) | IT |

## 5. Langkah berikutnya

1. Uji realtime di browser.
2. Putuskan model cuti bersama, lalu impor 24 Des 2026.
3. Jalankan penghentian 8 job HRMS, lalu putuskan aktivasi scheduler.
4. Templat Employee Pay untuk HRD.
5. Uji asap dan per peran di produksi.
6. Device Tool: buktikan perbaikan verifikasi di mesin (kirim ulang ID uji), buktikan jari dikenali secara fisik, lalu kirim karyawan asli bertahap.

## 6. Catatan verifikasi

Disusun dari keluaran skrip yang dilaporkan sampai 10 Des 2026; belum diverifikasi ulang terhadap kode di luar `apps/frappe/realtime/utils.js` dan `tools/device_tool` (bagian Penempatan, K1, verifikasi jari). Bagian Device Tool tanggal 9 sampai 10 Des berdasarkan keluaran uji di PC pengembang dan mesin absensi; perubahan kode terakhir (urutan baca verifikasi) belum dikonfirmasi ter-commit pada saat catatan ini ditulis.
