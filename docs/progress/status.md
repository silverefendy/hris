# Status Proyek

Diperbarui: 28 Desember 2026 (cuti: lihat [session-log-2026-12-28.md](session-log-2026-12-28.md)). Ringkasan kondisi terkini. Rincian sesi: [session-log-2026-12-27.md](session-log-2026-12-27.md), [session-log-2026-12-25.md](session-log-2026-12-25.md), [serah-terima-2026-12-25.md](serah-terima-2026-12-25.md). Versi sebelumnya ada di riwayat git berkas ini.

Rujukan: [go-live.md](go-live.md) (migrasi K-102), [../operations/go-live-infrastruktur-erp.md](../operations/go-live-infrastruktur-erp.md), [../decisions/README.md](../decisions/README.md).

## 1. Gambaran

HRIS adalah custom app Frappe v16 (`hris`) yang berjalan bersama ERPNext. HRIS dibuat mandiri (K-18): dari ERPNext hanya `Employee` dan `Company` yang dipakai (ditambah sinkron Department); jembatan ke akuntansi ERPNext ditunda (K-19). Shift dan absensi memakai HRIS. HRMS tidak dipakai lagi (masih terpasang di site), lihat [../decisions/keputusan-2026-12-27.md](../decisions/keputusan-2026-12-27.md).

| Bagian | Isi |
|---|---|
| Modul | HRIS Core, HRIS Attendance, HRIS Employee Data, HRIS Payroll, HRIS Reports (masih kosong) |
| Aplikasi pendamping | Device Tool (Windows, C#) di [`tools/device_tool`](../../tools/device_tool/README.md), versi kode 0.9.26 |

## 2. Lingkungan

| Hal | Kondisi |
|---|---|
| Production | `erp.ciptamebel.co.id`, layanan dijalankan supervisor |
| Realtime | Berfungsi (6 Des) |
| Scheduler | Dijeda (`pause_scheduler`); 8 job HRMS berisiko sudah dihentikan (5 Des). HRIS tidak punya job terjadwal |
| Site uji | `hris-uji.local`, dijalankan manual di port 8001; jangan `bench start` |
| Cadangan | Otomatis harian (02:00 WIB). Uji restore di VM cadangan belum dilakukan |
| CI | Manual (27 Des); hasil jalan setelah diubah belum ada |
| Regresi site uji | 27 Des 21:37: 102 SAMA, 0 BEDA, 0 ERROR, 2 BARU, 1 UKUR; patokan disimpan (104 modul) |
| Cara restart | `sudo supervisorctl restart all` |

Data produksi per 4 sampai 5 Desember 2026 (belum diambil ulang):

| Data | Jumlah |
|---|---|
| HRIS Employee / Employee ERPNext | 1.078 / 1.078 |
| HRIS Working Hour / Raw Log | 1.081 / 38.612 |
| HRIS Holiday / Leave Type | 19 / 5 |
| HRIS Employee Pay, Payroll Period, Payroll Slip | 0, 0, 0 (penggajian belum dipakai) |

## 3. Fitur yang sudah ada

| Area | Isi (rujukan keputusan di `../decisions/`) |
|---|---|
| Attendance | HRIS Device, Raw Log, Shift, Employee Group, Rotasi, Shift Assignment, Holiday, Working Hour (hitung ulang, jam koreksi, klasifikasi absen, hapus massal), Konsol Mesin, jalur data (pull, agen Windows, Device Tool) |
| Employee Data | HRIS Employee (sinkron satu arah ke Employee ERPNext), HRIS Department dan Department Rule, Device User, kartu profil, generator ID Finger |
| Payroll | Jadwal gaji, Periode, Employee Pay, Slip, komponen gaji, BPJS angka tetap, PPh 21 TER (nonaktif), Payroll Summary |
| Cuti | Leave Type, Leave Request, Leave Balance (jatah bisa diatur), Collective Leave, lembur hari libur |
| Laporan | Ringkasan Working Hour, Rincian Telat dan Lembur, Saldo Cuti, Biaya Tenaga Kerja, Daftar Transfer Gaji, Perbandingan User Mesin dan Employee |

Sidebar berkelompok, jatah cuti, dan laporan 25 Des sudah di produksi dan lolos uji (27 Des).

## 4. Belum selesai

| Hal | Kondisi | Berwenang |
|---|---|---|
| Uji 0.9.23 (arsip) dan 0.9.24 (penyimpanan) | Belum dilaporkan | IT |
| Pilot kirim karyawan asli | Kirim sukses; tap fisik belum diuji (11 Des) | IT |
| Ubah nama di mesin asli (K3) | Belum dilaporkan | IT |
| Gaji per karyawan | HRIS Employee Pay 0; menunggu data HRD | HRD |
| Format slip gaji | Menunggu tinjauan cetak | HRD, IT |
| Uji asap dan per peran produksi | Daftar uji siap ([uji-asap-produksi.md](../operations/uji-asap-produksi.md)); belum dijalankan | IT |
| Aturan cuti: perolehan bulanan, Lebaran, hangus Maret | Tahap 1 dan 2 selesai di site uji, saklar mati ([aturan](../business/aturan-cuti.md)); data HRD dan produksi tertunda | HRD, Efendy |
| Uji restore cadangan, reboot VPS | Belum | IT |
| Uninstall HRMS dari site | Ditunda; langkah 1 (`required_apps`) sudah di-pull dan migrate site uji tanpa error | IT |
| Keamanan | Tinjau akun, kata sandi, dan akses | IT |
| PPh 21, wajah | Ditunda | Efendy, HRD |
| Keputusan terbuka | Payroll Manager, satu atau dua bench, lisensi dan merek, nasib `test.local` | Efendy, HRD |

Cuti bersama hanya dipakai saat Lebaran (koreksi 28 Des atas catatan 5 Des).

## 5. Langkah berikutnya

1. Kirim [pertanyaan dan permintaan data](../operations/permintaan-ke-hrd-2026-12-27.md) ke HRD.
2. Uji asap dan per peran di produksi.
3. Jalankan CI manual sekali untuk mencoba instalasi tanpa HRMS.
4. Setelah HRD menjawab: setujui rancangan sisa cuti.

## 6. Catatan verifikasi

Disusun dari dokumen repo dan hasil uji yang dilaporkan Efendy. Pembaruan ini tidak menguji ulang server, mesin absensi, atau aplikasi Windows.
