# Status Proyek

Diperbarui: 4 Desember 2026 (setelah audit server)

Ringkasan kondisi terkini. Versi panjang sebelumnya (tabel per tanggal, 28 Oktober sampai 3 Desember 2026) ada di riwayat git berkas ini. Rincian per fitur ada di `../decisions/` dan `session-log-*.md`.

Rujukan: [go-live.md](go-live.md) (migrasi K-102), [../operations/go-live-infrastruktur-erp.md](../operations/go-live-infrastruktur-erp.md) (production lewat internet), [../decisions/keputusan-2026-12-04-jawaban-hrd.md](../decisions/keputusan-2026-12-04-jawaban-hrd.md), [../decisions/README.md](../decisions/README.md), [serah-terima-17nov2026.md](serah-terima-17nov2026.md).

## 1. Gambaran

HRIS adalah custom app Frappe v16 (`hris`) yang berdampingan dengan ERPNext dan HRMS. HRIS dibuat mandiri (K-18): dari HRMS hanya Employee dan Company yang dipakai; jembatan ke akuntansi ERPNext ditunda (K-19).

| Bagian | Isi |
|---|---|
| Modul | HRIS Core, HRIS Attendance, HRIS Employee Data, HRIS Payroll, HRIS Reports |
| Aplikasi pendamping | Device Tool (Windows, C#) di `tools/device_tool`; ringkasan di [../development/device-tool-0.9.x-master-user.md](../development/device-tool-0.9.x-master-user.md) |

## 2. Lingkungan

| Hal | Kondisi |
|---|---|
| Production | `erp.ciptamebel.co.id` lewat internet: VPS nginx (SSL) ke tailnet ke nginx VM ke gunicorn; layanan dijalankan supervisor (sejak 4 Des 2026) |
| Layanan (audit 4 Des) | 6 dari 7 program supervisor `RUNNING` (web, worker, schedule, redis). **`erp-node-socketio` berstatus `FATAL` (exited too quickly): realtime belum berfungsi**; penyebab belum didiagnosis |
| Mode site erp | `developer_mode` 0 (di `site_config`); scheduler dijeda (`pause_scheduler` di `common_site_config`) |
| Site uji | `hris-uji.local`, `developer_mode` 1, dijalankan manual dengan `bench --site hris-uji.local serve --port 8001`, hanya jaringan lokal |
| Bench | Satu bench dipakai bersama (kode dan aset); satu atau dua bench belum diputuskan |
| Versi (3 sampai 4 Des 2026) | frappe 16.53.0, erpnext 16.52.1, hrms 16.52.0; app `wms` masih di cabang fitur |
| Cara restart | `sudo supervisorctl restart all` (bukan `bench start`) |

Data produksi (audit 4 Des 2026):

| Data | Jumlah |
|---|---|
| HRIS Employee / Employee ERPNext | 1.078 / 1.078 (semua `sync_status` Berhasil) |
| HRIS Working Hour | 1.081 |
| HRIS Raw Log | 38.612 |
| HRIS Payroll Slip | 0 (penggajian belum dipakai di produksi) |
| HRIS PPh21 TER Rate | 0 |
| Error Log 24 jam | 0 |

## 3. Fitur yang sudah ada

| Area | Isi (rujukan keputusan di `../decisions/`) |
|---|---|
| Attendance | HRIS Device, Raw Log (tinjauan dan audit trail), Shift, Employee Group, Rotasi, Shift Assignment, Holiday, Working Hour (hitung, hitung ulang massal, jam koreksi C4, klasifikasi absen K-131, hapus massal 6b), Konsol Mesin, jalur data (pull, agen Windows, Device Tool) |
| Employee Data | HRIS Employee (sinkron satu arah ke Employee ERPNext, K-102 sudah dimigrasi), HRIS Department dan Department Rule (K-136), Device User dan laporan perbandingan, kartu profil, generator ID Finger |
| Payroll | Jadwal gaji, Periode (K-128), Employee Pay (K-127), Slip dan Item (K-130), komponen gaji (Pay Component, HEC, HCA K-140, Per Bulan K-141), BPJS angka tetap (K-133), PPh 21 TER dan Pasal 17 (K-134, K-142), Payroll Summary, laporan biaya tenaga kerja |
| Cuti dan lembur libur (G1 sampai G4) | HRIS Leave Type, Leave Request, Leave Balance, Collective Leave, lembur hari libur; rincian di [g1-g4-2des2026.md](g1-g4-2des2026.md) |

Tanggal ke produksi yang tercatat: K-102 17 Nov, hapus massal Working Hour 20 Nov, C1 dan C4 21 Nov, G1 sampai G4 dan toggle insentif 3 Des 2026. Dokumen `g1-g4-2des2026.md` ditulis 2 Des dan masih menyebut produksi belum dimigrasi; keberadaan tabel G1 sampai G4 di produksi perlu diverifikasi (misalnya `HRIS Leave Type`).

## 4. Belum selesai atau menggantung

| Hal | Kondisi | Berwenang |
|---|---|---|
| **Realtime (socket.io)** | Program `erp-node-socketio` FATAL pada audit 4 Des. Dugaan yang belum terbukti: `node` dari nvm tidak ada di PATH supervisor. Berdampak pada fitur yang memakai realtime (misalnya indikator proses). Diagnosis dengan membaca log dulu | IT |
| PPh 21 | Ditunda (keputusan 4 Des): karyawan Harian dan Mingguan dikecualikan; verifikasi tarif TER ke konsultan pajak, kelas risiko JKK, dan aktivasi PPh 21 "nanti". Pengaturan nonaktif dan tabel TER 0 baris | Efendy, HRD |
| Jawaban HRD (4 Des) | Sudah dicatat di [keputusan-2026-12-04-jawaban-hrd.md](../decisions/keputusan-2026-12-04-jawaban-hrd.md); masih "nanti": PTKP dan NPWP, awalan No Induk, 9 konflik nama, kelengkapan data lewat impor | HRD |
| Fitur dari jawaban HRD | Format slip baru, berkas transfer bank (format dibuat sendiri), laporan HRD standar, jatah cuti tahunan dijadikan pengaturan (sementara 12 hari per tahun di kode) | Sesi berikutnya |
| Uji asap dan uji per peran di produksi | Belum dilaporkan setelah migrasi | IT |
| Device Tool: sisi tulis | M5c (sinkron karyawan baru ke HRIS), M3b-2 (template master), M6 (tulis ke mesin uji), M7, M8 belum dibuat; konsultasi dasar hukum biometrik (UU PDP) belum dilakukan | IT, konsultan hukum |
| Device Tool: sisa | Push M5b, pull dan build di PC kantor, ganti kata sandi bawaan akun aplikasi, `UjiTemplate.exe` gagal -307 | IT |
| Fitur belum ada | Dokumen Karyawan, jembatan ke ERPNext, PPh 21 tahap 2b (rekonsiliasi Desember, THR) | Keputusan sesi berikutnya |
| Scheduler | Dijeda; tarikan dan hitung manual (K-55); perlu keputusan sendiri | Efendy |
| Keputusan terbuka | Pemegang HRIS Payroll Manager (sementara tetap Payroll Admin); satu atau dua bench; lisensi final dan nama merek | Efendy, HRD |
| Kebersihan | Sisa data uji di `hris-uji.local` (K-117); patokan regresi belum disimpan ulang; CI ke `main` (K-15) belum diterapkan; pre-commit belum aktif; kontak di `SECURITY.md` belum diisi | IT |
| Dokumentasi | `data-model.md` dan `api.md` belum disinkronkan; keputusan 4 Des belum diberi nomor K dan belum terdaftar di `decisions/README.md` | IT |

## 5. Langkah berikutnya

1. Diagnosis dan perbaikan `erp-node-socketio` (baca log dulu, jangan menerka).
2. Verifikasi tabel G1 sampai G4 di produksi; uji asap dan uji per peran.
3. Selesaikan sisa Device Tool (push, pull dan build di kantor, verifikasi layar Master user dengan data kantor).
4. Satu fitur per sesi dari jawaban HRD: laporan HRD standar, berkas transfer bank, format slip, jatah cuti sebagai pengaturan.
5. Sinkronkan `data-model.md`, `api.md`, dan indeks keputusan.

## 6. Catatan verifikasi

Ringkasan ini disusun dari catatan sesi, status sebelumnya, dan audit server 4 Des 2026; belum diverifikasi ulang terhadap kode. Butir "belum teruji" dan "tertunda" dari versi lama (akhir Oktober sampai November) belum diperiksa satu per satu.
