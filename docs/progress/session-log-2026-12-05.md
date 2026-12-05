# Session Log 5 Desember 2026

Production `erp.ciptamebel.co.id`. Semua langkah dijalankan Efendy di server; hasil di bawah berasal dari keluaran skrip yang dilaporkan.

## 1. Realtime (socket.io)

| Langkah | Hasil |
|---|---|
| Perbaikan PATH node (4-5 Des) | Program `erp-node-socketio` `RUNNING`; log error tidak bertambah sejak 4 Des 06:31 UTC |
| Uji browser | WebSocket `101 Switching Protocols`, tetapi Console: `Error connecting to socket.io: Unauthorized: TypeError: fetch failed` |
| Penyebab (terbukti dari kode `apps/frappe/realtime/utils.js`) | `get_url()` membaca `developer_mode` dari `common_site_config`. Bila 1, port origin diganti `webserver_port`, sehingga Node memanggil `https://erp.ciptamebel.co.id:8000` (tidak bisa dicapai; tanpa port HTTP 200) |
| Perbaikan | `developer_mode` common 0, `hris-uji.local` site_config 1, erp tetap 0; restart `erp-web:erp-node-socketio` saja |
| Cadangan | `/home/it/backup-go-live/common_site_config.sebelum-devmode.20261205-112252.json` dan salinan site_config hris-uji |
| Belum | Uji ulang browser setelah perbaikan (Console bersih, uji dua tab) |

Akibat: `test.local` tidak lagi dalam developer mode.

## 2. Data awal production

Data Import desk ditolak ("Penjadwal tidak aktif") karena `pause_scheduler` 1. Impor lewat skrip `doc.insert()` (validasi DocType tetap jalan), backup 16:15 WIB lebih dulu.

| Data | Sebelum | Sesudah |
|---|---|---|
| HRIS Holiday | 1 (17 Agu 2027) | 19: 25 Des 2026 dan 17 libur nasional 2027 (SKB 3 Menteri No. 1205, 3, 2 Tahun 2026), HOL-2612-1099 s/d 1116 |
| HRIS Leave Type | 0 | 5: Cuti Tahunan (kuota), Cuti Melahirkan, Cuti Duka, Sakit (surat dan foto dokter), Izin |

**Cuti bersama tidak dipakai perusahaan** (keputusan Efendy 5 Des): tanggal cuti bersama SKB, termasuk 24 Des 2026, adalah hari kerja biasa dan tidak diimpor.

Skema yang dipakai: Holiday satu baris per tanggal (`holiday_date`, `holiday_name`, `holiday_type` Nasional/Cuti Bersama/Khusus Perusahaan, `applies_to_all_companies`); Leave Type dinamai dari `leave_type_name`; Employee Pay wajib `employee`, `pay_type`, `amount`, `payroll_schedule`, `effective_from`.

## 3. Scheduler

| Saklar | erp | hris-uji |
|---|---|---|
| `pause_scheduler` (common) | 1 | 1 |
| Enable Scheduler (System Settings) | 1 | 0 |

- HRIS tidak punya `scheduler_events` (hooks.py masih templat).
- 102 Scheduled Job Type (Frappe, ERPNext, HRMS). Shift Type HRMS kosong; shift memakai HRIS.
- HR Settings: pengingat ulang tahun kerja, hari libur, dan notifikasi cuti aktif. Email keluar: hanya akun `Jobs`, outgoing nonaktif.
- **8 job HRMS di-Stopped (22:04 WIB)**: send_reminders_in_advance_weekly, send_reminders_in_advance_monthly, send_birthday_reminders, send_work_anniversary_reminders, allocate_earned_leaves, generate_leave_encashment, process_expired_allocation, capture_daily_attendance_pulse. Rollback: hilangkan centang Stopped di Scheduled Job Type.
- Aktivasi (`pause_scheduler` 0) belum diputuskan; disarankan hari kerja dengan pemantauan Error Log.

## 4. Lain-lain

- Sertifikat erp: simulasi perpanjangan berhasil (berlaku s/d 3 Mar 2027).
- Site uji tidak boleh dijalankan dengan `bench start` (bentrok port socketio/redis supervisor).
- `SECURITY.md` diisi dua kontak (permintaan Efendy).
