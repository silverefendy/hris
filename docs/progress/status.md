# Status Proyek

Diperbarui: 1 Desember 2026

Acuan utama kesiapan go-live: [go-live.md](go-live.md).

Serah terima terbaru: [serah-terima-17nov2026.md](serah-terima-17nov2026.md). Sebelumnya: [handoff-2026-11-15.md](handoff-2026-11-15.md).

## Kondisi terkini
- App `hris` terpasang di site kerja `erp.ciptamebel.co.id` (Frappe 16.53.0, ERPNext 16.52.1, HRMS 16.52.0). Kode terakhir di `origin main` per 17 Nov 2026: `3939a64` (runbook K-102, cek_pasca diperluas). Riwayat per tanggal ada di bagian Pembaruan di bawah; yang terbaru adalah 16 sampai 17 Nov.
- Modul HRIS Attendance berisi DocType terpasang: `HRIS Device`, `HRIS Raw Log`, `HRIS Shift`, `HRIS Employee Group` (+ tabel anak), `HRIS Holiday`, `HRIS Shift Rotation` (+ tabel anak), `HRIS Shift Assignment`, `HRIS Working Hour`, `HRIS Pull Run`, dan `HRIS Attendance Settings` (Single), serta Page `Konsol Mesin`. Custom Field dan hook validasi di `Employee` untuk grup karyawan (`hris_employee_group`).
- Service: `shift_schedule.py` (K-33), `working_hour.py` (K-35 sampai K-44), `working_hour_batch.py` (K-45), `audit_trail.py`, `employee_group.py`; jalur data mesin: `punch_ingest.py`, `agent_auth.py`, `pull_device.py`, `delete_raw_log.py`, `pull_run_log.py`, `raw_log_naming.py`; endpoint `integrations/agent_api.py` ([agent-api.md](../architecture/agent-api.md)).
- **Jalur data mesin (K-46 sampai K-77, [0003](../decisions/0003-jalur-data-mesin.md), [0004](../decisions/0004-pull-pyzk-dan-penamaan-raw-log.md)):** jalur agen (`push_punches`) teruji; jalur Pull pyzk sudah berjalan untuk mesin `PLTB 220`. Form Device dan Konsol Mesin memiliki dialog Tarik Log (Otomatis atau Rentang Tanggal, dengan Cek Dulu), Status (polling) dengan riwayat 10 terakhir, dan Hapus Raw Log. Tombol "Ambil Info dari Mesin" ada di form Device. Agen Windows sudah dibuat sebagai jendela manual dan teruji di satu PC (K-90 sampai K-93, [agen-windows.md](../development/agen-windows.md)).
- Tab "Audit Trail HRIS" ada di semua DocType HRIS.
- Arah arsitektur: HRIS mandiri; dari HRMS/ERPNext hanya `Employee` dan `Company` (K-18). Bridge hanya arah HRIS ke ERPNext, ditunda (K-19).
- Zona waktu site kerja: Asia/Jakarta (K-28). Jam OS server dan `logs/hris_agent.log` tampaknya UTC.
- Cara server berjalan: `bench start` (honcho) di terminal, `frappe serve --port 8000`, `developer_mode` menyala, tanpa nginx dan HTTPS (hanya LAN). Worker antrean aktif (1 worker, terbukti 31 Okt). Scheduler tidak aktif (`pause_scheduler` di konfigurasi). Site uji `hris-uji.local` dan produksi berbagi satu bench dan satu folder app.
- **Data nyata pertama:** 2.306 Raw Log `PLTB 220` untuk 25 sampai 31 Okt 2026 (sumber `Pull pyzk`, semua berstatus `Tidak Cocok`). Catatan lama "belum ada Employee Active" sudah usang untuk Employee ERPNext: per 7 Nov 2026 produksi memiliki 1078 Employee Active (lihat Pembaruan 7 Nov). Belum ada working hour nyata; semua uji working hour memakai karyawan sementara yang di-rollback. Sejak itu isi Raw Log berubah karena uji tarik dan hapus (31 Okt); lihat "Celah data tarikan" pada bagian Pembaruan 31 Okt.
- **Update 10 Nov 2026 (payroll):** BPJS pada slip memakai angka tetap per program (K-133, `f6f837b`, dipotong sekali sebulan pada slip pertama bulan itu). Baris komponen Otomatis di `HRIS Payroll Slip Item` kini terkunci per baris dan Alasan ikut dibandingkan di server (`f9a6601`, lanjutan K-130; skrip OK 77, browser lulus). PPh 21 TER pada slip (K-134, langkah 1 sampai 4) selesai dan teruji di site uji dengan tarif fiktif (`84b093c`, `9ad4fcf`); tarif resmi diisi HRD setelah diverifikasi. Sisa kecil: tombol hapus di form baris slip Draft belum dikunci di tampilan (server tetap menolak), `validate_bpjs` masih membandingkan field rincian lama.
- **Update 14 sampai 15 Nov 2026 (K-140, komponen gaji):** komponen hanya dibayar bila ada penetapan: `HRIS Employee Component` (HEC) per karyawan atau `HRIS Component Assignment` (HCA) per Grup atau Department; tanpa keduanya Rp0. Karyawan Bulanan dengan komponen Per Hari Hadir kini dihitung per hari Hadir. Tombol massal HEC dan pratinjau HCA tersedia. Tahap A sampai E4b di-push (`b84f5c1`); alat ukur C dan C2 masih lokal. Uji browser HCA lulus (W1 sampai W6; W6 lulus 17 Nov 2026, lihat Pembaruan 17 Nov sore). Detail: [keputusan-2026-11-14-default-tidak-dapat.md](../decisions/keputusan-2026-11-14-default-tidak-dapat.md). Site kerja belum dimigrasi: tabel HCA baru ada di `hris-uji.local` (wajib ikut K-102).
- Data di site: 1 Company, 8 HRIS Shift aktif (Kantor, Lapangan, Security Pagi dan Malam; lihat `data-model.md`), grup nyata `Lapangan Harian` (jadwal mingguan Senin sampai Sabtu), sebagian sisa uji lama (lihat Tertunda).

## Selesai
| Item | Keterangan |
|---|---|
| Struktur modul, penamaan, enam role, `required_apps`, instal | Sesi 27 Okt (aa6c418, 853d504) |
| Analisis repo lama | `ANALISIS_REPO_LAMA.md` dan `ANALISIS_REPO_LAMA_TAMBAHAN.md` |
| Keputusan K-18 sampai K-77 | Lihat `decisions/README.md` |
| `HRIS Device`, `HRIS Raw Log` | Teruji skrip dan browser |
| `HRIS Shift` | Termasuk field aturan working hour (e1cd6f7) |
| `HRIS Employee Group`, `HRIS Holiday`, `HRIS Shift Rotation`, `HRIS Shift Assignment` | Teruji skrip dan browser |
| Service `shift_schedule` | `get_schedule_for_date`, `get_employee_schedule` (whitelisted, maks 62 hari) |
| Perbaikan temuan kode (efd88fa) | Lihat bagian Temuan |
| 5a: DocType `HRIS Working Hour` (f607a0b, f582aff) | 72 field, `unique_key` unik di database, penjaga controller (K-42), tab Audit Trail |
| 5b: service perhitungan (5230691) | 25 pemeriksaan skrip semua OK, di-rollback |
| 5c-1: hitung ulang per cakupan (523d70e) | Uji skrip T1 sampai T9 OK; tampilan browser belum diuji |
| Sesi 1 sampai 2B (30 Okt, d773aeb) | Field jalur data, penyimpan punch, endpoint agen, token agen; teruji console, PowerShell, `curl`, browser |
| Patch `normalize_allowed_ips` (057251c) | Lulus 3 dari 3 |
| Dependensi `pyzk>=0.9` (6e36db0) | Terpasang di env bench |
| Pull pyzk: `pull_device.py` dan tombol "Ambil Info dari Mesin" (00eba4d) | Teruji ke PLTB 220 (TCP, jam mesin sama dengan WIB) |
| Penamaan Raw Log, `punch_key`, rentang tanggal (009ff78) | K-57 sampai K-61; uji: tarikan ulang tidak menggandakan data, jalur agen menolak duplikat |
| Tarikan satu minggu PLTB 220 | 2.306 baris, 7 tanggal, nama dan `punch_key` valid; job antrean dikerjakan worker; tarikan ulang baru 0 |

## Belum teruji

> Catatan 17 Nov 2026: tabel ini ditulis sekitar akhir Oktober dan belum diverifikasi ulang butir demi butir. Sebagian mungkin sudah teruji lewat sesi November. Jangan dianggap kondisi terkini tanpa dicek.
- **Tampilan browser 5c-1**: tombol Hitung Periode dan Status Hitung di list view, dialog, tombol Hitung Ulang di form. Sekarang sudah ada data Raw Log, tetapi menunggu Employee.
- **Job background working hour** (di atas 300 karyawan-hari lewat antrean). Catatan: job antrean Pull terbukti jalan, tetapi itu job lain.
- Hari `Libur` dan karyawan dengan grup pada working hour: kode ada, belum diuji dengan data.
- Shift lintas tengah malam (Security) pada data nyata; tumpang tindih jendela antar shift.
- Pencocokan Employee dan hook grup dengan karyawan nyata.
- Pengguna non-editor (Operator): penguncian form. Log Terkirim terkunci di form.
- Tampilan form `HRIS Shift` di browser setelah field baru.
- Jalur agen: Raw Payload di form belum terkonfirmasi di screenshot; batch lebih dari 500 baris dan `punches` bukan daftar baru lewat console; perilaku IP/port wajib saat "Via Pull" dicentang di browser.
- Pull pyzk: waktu baca penuh log mesin belum diukur; mesin selain PLTB 220 belum dicoba.

## Temuan dari pembacaan kode (28 Okt) dan penyelesaiannya (29 Okt)
| # | Temuan | Penyelesaian |
|---|---|---|
| 1 | `hris_employee_group.json` memakai fieldname `schedule_section` dua kali | Selesai (efd88fa) |
| 2 | Deskripsi `weekly_schedule` usang soal rotasi | Selesai (efd88fa) |
| 3 | Dua pencarian shift mingguan | Selesai (efd88fa) |
| 4 | Service tidak mengecek rotasi nonaktif | Selesai: K-34 dan patch service |

Catatan: field `early_leave_limit_min` dihapus dari DocType `HRIS Shift` tetapi kolomnya masih ada di tabel; tidak berbahaya.

## Tertunda

> Catatan 17 Nov 2026: tabel ini ditulis sekitar akhir Oktober. Beberapa butir sudah selesai di sesi November (misalnya Data Employee lewat `HRIS Employee`, Role `HRIS Employee Admin`, dan pembaruan 14 sampai 15 Nov untuk `status.md` itu sendiri). Belum diverifikasi butir demi butir.
| Item | Catatan |
|---|---|
| **Data Employee** | Input karyawan Active dengan `attendance_device_id`; prasyarat pencocokan 2.306 punch. Rancangan dibahas lebih dulu. **[17 Nov: sebagian besar selesai. Produksi punya 1078 Employee ERPNext Active (7 Nov) dan DocType `HRIS Employee` (K-116) teruji di site uji, tetapi belum ada di produksi sampai K-102. Pencocokan 2.306 punch belum diverifikasi.]** |
| "Cocokkan Ulang" (jalan 3) | Sesi tersendiri; mencocokkan Raw Log `Tidak Cocok` dengan Employee |
| Penjadwalan tarikan rutin | `pause_scheduler` aktif; K-55 menetapkan manual dulu |
| `device_record_no` | Ditunda (K-59); data tetap di `raw_payload` |
| Mesin `WP 221` | `pyzk` gagal "Can't connect" (kelas kode 6001); dijangkau lewat agen Windows (K-72), sesi tersendiri |
| Perilaku mesin saat penuh | Cek manual MB460; perkiraan penuh dalam 5 sampai 6 bulan (kasar) |
| Sesi 4: agen Windows | 4a uji baca SDK dan 4b skrip agen selesai (K-90 sampai K-93); 4c Scheduled Task ditunda karena penarikan dibuat manual |
| Sesi 5: scheduler, hitung ulang malam, impor file | Opsional; sekarang semuanya manual (K-55) |
| Perbaikan kecil Settings | Refresh form setelah Generate Token (form basi membuat Simpan berikutnya tidak berlaku) |
| Sebelum produksi | `developer_mode` mati, nginx, supervisor atau service pengganti `honcho` di terminal, HTTPS, rotasi token (lihat agent-api.md) |
| `data-model.md` dan `api.md` | Belum memuat field jalur data, `punch_key`, `HRIS Attendance Settings`, `push_punches`, `HRIS Pull Run`, fungsi `riwayat`, dan endpoint tarik/hapus; perlu disinkronkan |
| Docstring `punch_ingest.py` | Masih menyebut nama dokumen sebagai penjaga duplikat; perlu dirapikan |
| Cek `working_hour.py` | Query punch tampaknya per karyawan, bukan per mesin; perlu dibaca utuh |
| Status commit `hris_shift.json` dan `hris_shift.py` | Revisi 29 Okt; cek `git log` |
| 5c-2 | Warna list view working hour dan Report ringkasan; rancangan dibahas lebih dulu |
| Pembersihan sisa uji lama (manual) | Holiday "Merdeka" bernomor hash lama, grup "Uji Rotasi", rotasi "Rotasi Baru". Urutan hapus: grup, rotasi, Holiday. Cek dulu apakah masih ada |
| Istirahat Security | Security Pagi dan Malam masih 0 menit; menunggu aturan |
| Konfirmasi asumsi working hour | Lihat "Belum diputuskan" di `decisions/README.md` |
| Report "HRIS Audit Trail" | Ditunda atas permintaan Efendy |
| Pemetaan `verify_mode` | Menunggu data mesin nyata |
| Role `HRIS Employee Admin` | Dibuat di kode (K-120); di site kerja menunggu `migrate`. **[17 Nov: masih berlaku; ikut migrasi produksi K-102.]** |
| CI | Pemicu `ci.yml` diubah ke `main` (K-15), belum diterapkan |
| Lisensi final, pre-commit, judul app | `license.txt` placeholder (MIT sementara); hook pre-commit belum aktif; "HRIS CML" masih di README, `hooks.py`, `pyproject.toml` |
| Navigasi | Sidebar modul dan Dock menunggu keputusan |
| Isu ikon desk | Diparkir (lihat `operations/environment.md`) |
| `docs/architecture/attendance-flow.md` dan `CLAUDE.md` | Perlu dicek dan diperbarui terhadap working hour, K-18, jalur data mesin, dan penamaan Raw Log. **[17 Nov: berkas alur absensi kini berada di `docs/business/process-flows/attendance-flow.md`, bukan di `architecture/`. Isi belum dicek ulang.]** |
| Penomoran | Counter `HR-EMP-` kembali ke 0 setelah data contoh dihapus (belum diverifikasi di kode Frappe); penomoran `SAS` tidak tampil di `tabSeries`, penyebab belum diketahui |

## Pembaruan 31 Okt 2026 (Tarik Log, Hapus Raw Log, Konsol Mesin, Pull Run)

| Item | Status |
|---|---|
| Status tarikan polling, perlindungan autofill Comm Key | Selesai, teruji (K-67, K-68) |
| Hapus Raw Log per rentang | Selesai, teruji (K-69) |
| Dialog bersama `hris_device_actions.js` dan Konsol Mesin | Selesai, teruji (K-70, K-71). Ini juga menyelesaikan butir 3c (dialog tanggal dan tombol tarik) |
| DocType `HRIS Pull Run` (Sesi A) | Selesai, ter-push, teruji (K-73, K-74) |
| Pencatatan riwayat di `pull_device.py` dan `delete_raw_log.py` (Sesi B) | Selesai, ter-push, teruji di browser (tarik, tarik ulang, hapus) |
| Sesi C: riwayat 10 terakhir di dialog Status, penanda "tidak responsif" (K-76) | Selesai, ter-push (0d0d669), tampilan teruji. Link ke form dan "Lihat semua" serta uji akun HRIS HR Admin masih dicek |
| Kosmetik `HRIS Pull Run`: `depends_on` per jenis (K-77) | Di-commit (92027bf); tampilan di browser belum dilaporkan. Cek: `PR-2610-0008` tanpa "Jumlah Dihapus", `DR-2610-0010` hanya "Jumlah Dihapus" |
| Celah data tarikan | Tanggal 2 Okt (535 baris dihapus saat uji) belum ditarik ulang; rentang 4 s/d 19 Okt dan 21 s/d 23 Okt belum ditarik. Gunakan Cek Dulu mode Rentang Tanggal |
| Agen Windows untuk satu mesin Solution (K-72) | Selesai dan teruji di satu PC (K-90 sampai K-93). Sisa: uji PC kedua, `allowed_ips`, rotasi token, mesin Solution lain |
| Hak baca HRIS HR Admin atas HRIS Device di Konsol Mesin | Belum diverifikasi; Konsol memuat daftar mesin lewat `frappe.client.get_list`. Bila kosong untuk HR Admin, buat fungsi server khusus |
| Hak HRIS HR Admin pada status terkini | `pull_status` mensyaratkan hak write pada HRIS Device; HR Admin mungkin melihat riwayat tetapi status terkini ditolak. Belum terbukti; perbaikan satu baris bila terbukti, ubah hanya setelah konfirmasi Efendy |
| Teks "Tidak ada Raw Log di mesin dan rentang ini" | Membingungkan; ganti ke "untuk mesin dan rentang ini" saat perapian |
| Catatan penomoran | Counter Pull Run dipakai bersama (K-74); nomor mulai tidak dari 0001 karena percobaan uji |

## Pembaruan 4 sampai 5 Nov 2026 (HRIS Employee, Payroll Schedule, izin role)

Catatan: ringkasan 1 sampai 3 November (K-78 sampai K-99) belum dimasukkan ke bagian ini; lihat [decisions/README.md](../decisions/README.md).

| Item | Status |
|---|---|
| `HRIS Payroll Schedule` (K-105, K-106) | Ada di site kerja dan site uji (dicek 5 Nov); 34 pemeriksaan skrip OK |
| `HRIS Employee` (K-116, `HRE-#####`) | Diterapkan di site uji; 13 pemeriksaan skrip OK |
| Tab Audit Trail dan menu Data Karyawan (K-118) | Site uji (124ec41) |
| Audit Trail menyembunyikan nilai field ber-permlevel (K-119) | 1acccd5; teruji skrip dan browser |
| Izin per peran, role `HRIS Direksi` dan `HRIS Employee Admin` (K-120) | 2a604e7; 31 pemeriksaan skrip OK di site uji. Matriks di [security/permissions.md](../security/permissions.md) |
| Status di site kerja (`erp.ciptamebel.co.id`), dicek 5 Nov | `HRIS Payroll Schedule` ada; `HRIS Employee` belum ada; role `HRIS Payroll Manager`, `HRIS Direksi`, `HRIS Employee Admin` belum ada (enam role lama ada); 1078 Employee ERPNext. Server `frappe serve` memuat ulang kode otomatis (`developer_mode` aktif), jadi perubahan Python kemungkinan sudah aktif; perubahan JSON, izin, dan role menunggu `migrate`. `pause_scheduler` aktif |

## Pembaruan 6 Nov 2026 (K-126, K-102, runbook produksi)

| Item | Status |
|---|---|
| K-126 validasi `HRIS Employee` (V1, V1b, V2, V3) | Di-push 8a16ade; teruji skrip dan browser |
| K-102 migrasi Employee ke `HRIS Employee` | Di-push 7278bb7; teruji di `hris-uji.local` (dry_run, latih, gladi resik penuh, `jalankan`: 1078 dibuat, Berhasil 1078, tabel Employee tidak berubah). **Belum dijalankan di `erp.ciptamebel.co.id`** |
| Runbook produksi | [operations/deployment.md](../operations/deployment.md); skrip di `/home/it/runbook_k102/`. `produksi_k102.sh` teruji di site uji |
| Cadangan produksi `20261106_152714` | Tersalin ke PC; sha256 cocok. Hanya untuk gladi resik: skrip menolak cadangan lebih dari 6 jam, jadi migrasi produksi memerlukan cadangan baru |
| Restart `erp` produksi | Ctrl+C lalu `bench start` lagi |
| Jadwal produksi | Belum ada; kemungkinan saat lembur (di luar jam kerja HRD) |
| Uji per peran | Setelah migrasi produksi, langsung di `erp.ciptamebel.co.id` |
| Belum terbukti | Cabang produksi pada `restore` di `runbook_k102.sh`; kebutuhan password root MariaDB di produksi. Uji tampilan D1 sampai D4 lulus (D1 dan D2 dilaporkan 6 Nov 21:24 WIB pada HRE-00274 di `hris-uji.local`: bagian Kelengkapan Data tampil; perubahan status dan catatan tercatat di Audit Trail HRIS, lalu dikembalikan) |
| Keputusan | [decisions/keputusan-2026-11-06.md](../decisions/keputusan-2026-11-06.md); catatan sesi [session-log-2026-11-06.md](session-log-2026-11-06.md) |

## Pembaruan 7 Nov 2026 (diagnosa produksi, arsip runbook, aturan lembur, HRIS Employee Pay)

| Item | Status |
|---|---|
| Diagnosa baca-saja produksi `erp.ciptamebel.co.id` | Selesai lewat `diag_db_k102.sh` dan `bench --site ... mariadb`; bagian `bench console` pada `diag_erp_k102.sh` yang tidak berkeluaran tidak lagi dibutuhkan |
| Jumlah Employee produksi | 1078 Employee, semuanya Active, `attendance_device_id` terisi dan unik pada semuanya. 1077 dibuat pada impor 1 Nov 2026, satu lagi (`HR-EMP-01078`) pada 2 Nov 2026. Efendy mengonfirmasi 1078 adalah karyawan sungguhan; impor pertama sempat tanpa nama dan sudah diperbaiki. Selisih dengan angka rencana (1.077) tuntas: rencana belum memuat karyawan tambahan itu |
| Arsip skrip runbook di repo | `scripts/operations/k102/` (c7a0f52, oleh Efendy): enam skrip, `README.md`, `.gitignore`. Pemeriksaan: tidak ada rahasia tertanam; password root dibaca lewat `read -s`. Skrip yang dipakai tetap yang di `/home/it/runbook_k102/`; salinan di repo hanya arsip |
| Aturan lembur | Sudah diputuskan: K-38 (29 Okt). Terverifikasi di kode (`working_hour.py`) dan data produksi: delapan Shift semuanya `overtime_min_minutes` = 30 dan `window_after_min` = 240, yaitu lembur maksimal 4 jam per hari; punch di luar batas ditandai untuk HRD (K-36). Menaikkan `window_after_min` bila ada lembur di atas 4 jam adalah keputusan Efendy dan HRD |
| `go-live.md` dan checklist malam migrasi | Disinkronkan; checklist satu halaman: [operations/migrasi-k102-checklist.md](../operations/migrasi-k102-checklist.md) |
| `HRIS Employee Pay` (K-127) | **Dibuat dan teruji di `hris-uji.local`** (701fc76, deb04ae): `pay_type` Bulanan atau Harian, baris gaji dikunci dan baris lama ditutup otomatis, izin per baris (Payroll Admin hanya Harian), tab Audit Trail. Uji skrip OK 30 + OK 4 + OK 5, GAGAL 0; uji browser lulus. Rancangan: [decisions/keputusan-2026-11-07.md](../decisions/keputusan-2026-11-07.md). Belum ada di produksi; tabelnya (kosong) terbentuk saat `migrate` produksi |
| Perbaikan penjaga jadwal gaji (K-105) | `validate_deactivation` di `HRIS Payroll Schedule` dulu tidak pernah aktif karena memeriksa field `is_active` yang tidak ada di Employee Pay; kini menghitung baris gaji berlaku milik karyawan Aktif (deb04ae) |
| Pelajaran teknis | Frappe 16.53: hook `has_permission` harus mengembalikan `True` bila tidak menolak; `None` dianggap menolak |
| Migrasi produksi K-102 | **Belum dijalankan.** `HRIS Employee` dan role `HRIS Payroll Manager`, `HRIS Direksi`, `HRIS Employee Admin` belum ada di produksi karena dibuat oleh `bench migrate`; menu HRIS Employee belum muncul karena itu, bukan karena galat. Langkah migrasi: [go-live.md](go-live.md) bagian 9 |

## Pembaruan 9 Nov 2026 (HRIS Payroll Period K-128, hak akses K-129)

| Item | Status |
|---|---|
| `HRIS Payroll Period` (K-128) | Dibuat dan teruji di `hris-uji.local` (9c0648a, 0ebc487, 913268f, 4807cba): alur Draft, Ditinjau, Final; penguncian Working Hour dan baris Employee Pay setelah Final; notifikasi in-app; dialog Periksa Kesiapan menampilkan semua kekurangan dengan nama. Uji skrip kesiapan OK 18, Period OK 28, regresi Working Hour OK 4, Employee Pay OK 30/4/5, GAGAL 0; uji browser per peran lulus. Belum ada di produksi |
| Hak akses (K-129) | Payroll Manager: baca, tulis, buat Jadwal Gaji (tanpa hapus; hapus hanya System Manager). Payroll Manager dan Payroll Admin: `write` pada Employee Pay. Payroll Admin hanya melihat Jenis Gaji Harian di form baru. Teruji skrip (K13 sampai K16) dan browser |
| Pembersihan data uji K-128 | Dua periode, empat baris gaji, tiga jadwal uji, dua user uji, dan notifikasinya dihapus (9 Nov); cadangan site uji diambil sebelumnya |
| Dokumen | [decisions/keputusan-2026-11-09.md](../decisions/keputusan-2026-11-09.md); catatan sesi [session-log-2026-11-09.md](session-log-2026-11-09.md) |
| Pelajaran | Uji browser per peran wajib sebelum produksi: uji skrip yang hanya memeriksa izin `create` meloloskan form kosong |
| Belum diputuskan | Siapa HRIS Payroll Manager; kombinasi Jenis Gaji dan tipe jadwal belum diperiksa; indeks `decisions/README.md` belum memuat K-127 sampai K-129 |

## Pembaruan 9 Nov 2026, sore (K-130 rancangan Payroll Slip, K-131 klasifikasi absen)

| Item | Status |
|---|---|
| Rancangan `HRIS Payroll Slip` (K-130) | Disetujui Efendy; tahap pertama kode sudah ada (lihat Pembaruan 9 Nov malam). Pembuatan slip massal, per kelompok atau departemen, dan satu per satu memakai satu layanan hitung yang sama; hitung ulang hanya untuk slip Draft; slip Final terkunci dan koreksi lewat buka kembali periode (K-128). Struktur field `HRIS Working Hour`, `HRIS Employee Pay`, `HRIS Payroll Schedule`, `HRIS Payroll Period` dan `period_lock.py` sudah dibaca untuk menyusun DocType. Dokumen: [decisions/keputusan-2026-11-09-payroll-slip.md](../decisions/keputusan-2026-11-09-payroll-slip.md) |
| Klasifikasi Absen di `HRIS Working Hour` (K-131) | Di-push 097a946. Teruji skrip (OK 33, GAGAL 0) dan browser di `hris-uji.local`, termasuk langkah 6b (Lainnya dengan catatan, Dipotong Gaji manual; 9 Nov 16:45 WIB). Hari Tidak Hadir karyawan Bulanan kini ditandai Perlu Tinjauan dan menghalangi Final sampai diklasifikasi (K-128). Belum ada di produksi |
| Aturan karyawan Harian (K-131) | Tidak Hadir karyawan Harian tidak ditandai dan tidak menghalangi Final; Tidak Lengkap tetap ditandai. Jenis gaji dibaca dari `HRIS Employee Pay` lewat `services/pay_type.py` (`pay_type_on`). Di-push 89f0c63; uji skrip OK 11, regresi klasifikasi OK 33, GAGAL 0. **Uji browser belum**: site uji belum punya baris gaji karyawan. Tanpa baris gaji, karyawan diperlakukan seperti Bulanan (ditandai) |
| Dokumen | [decisions/keputusan-2026-11-09-absen.md](../decisions/keputusan-2026-11-09-absen.md) |
| Belum diputuskan | K-132 (usul): memindahkan tautan Working Hour, Raw Log, dan Shift Assignment ke `HRIS Employee`; rancangan `HRIS Absence`; perlakuan hari Tidak Lengkap pada gaji Bulanan; pemetaan `HRIS Employee` ke `Employee` pada slip |

## Pembaruan 9 Nov 2026, malam (HRIS Payroll Slip tahap pertama)

| Item | Status |
|---|---|
| `HRIS Payroll Slip` dan `HRIS Payroll Slip Item` (K-130) | Kode di `2f483dc` (DocType, layanan hitung, tombol Buat Slip); perbaikan di `b11d89c` (kolom Alasan tampil di grid; komponen Otomatis diurutkan dulu lalu baris dinomori ulang 1..n). Uji skrip `uji_payroll_slip.py`: OK 77, GAGAL 0. Belum di produksi |
| Uji browser di `hris-uji.local` (Administrator) | Lulus: Buat Slip dua kali memperbarui, tidak menggandakan; Gaji Pokok 3.000.000 dan tarif per jam 61.855,67; kolom otomatis tidak bisa diedit; komponen Manual wajib beralasan, menambah Gaji Bersih, dan bertahan setelah Hitung Ulang; Tinjau dan Kembalikan ke Draft; slip Ditinjau terkunci; Periode yang punya slip tidak bisa dihapus |
| Potongan absen (K-131 ke slip) | Terbukti di browser: 1 hari Mangkir menghasilkan Potongan Absen Rp 500.000 (3.000.000 / 6 hari kerja x 1 hari); diubah ke Sakit dengan surat dokter, potongan hilang; hari Tidak Hadir yang belum diklasifikasi tidak dipotong dan dicatat di Catatan Perhitungan |
| Perilaku yang disengaja | Buat Slip hanya saat Periode Draft. Finalkan Periode ditolak selama ada karyawan Hadir tanpa baris gaji (aturan kesiapan K-128 berlaku global; di site uji 285 karyawan) |
| Pembersihan data uji | Slip uji dihapus lewat skrip sekali pakai (mode COBA lalu TERAPKAN, slip tersisa 0); klasifikasi absen Working Hour uji dibiarkan di site uji |
| Belum | Cakupan pembuatan slip massal, per kelompok, dan per departemen belum diuji; uji browser per peran untuk slip belum; Catatan Audit Hitung Ulang masih mencatat "baris dihapus lalu ditambah" untuk komponen yang nilainya sama (hanya bising); BPJS dan PPh 21 menyusul. Catatan sesi: [session-log-2026-11-09.md](session-log-2026-11-09.md) |

## Pembaruan 10 Nov 2026 (BPJS pada Payroll Slip, K-133)

| Item | Status |
|---|---|
| BPJS pada `HRIS Payroll Slip` (K-133, angka tetap) | Kode di `f6f837b` (`hris_employee.json`, `payroll_bpjs.py`, `uji_bpjs_slip.py`). Angka iuran diinput HRD di `HRIS Employee`; dipotong sekali sebulan pada slip pertama yang tanggal bayarnya jatuh di bulan itu. Ketenagakerjaan: satu angka atau rincian JHT, JP, JKK, JKM, tidak boleh keduanya. Uji skrip OK 68 dan OK 77, GAGAL 0. Belum di produksi |
| Uji browser (10:56 sampai 11:02 WIB) | Slip Bulanan dan Harian lulus; Hitung Ulang tidak melipatgandakan baris; data uji dibersihkan (`bersihkan`) |
| Uji izin per peran | `aa87b66`: OK 16, GAGAL 0 (HR Admin baca dan tulis; Payroll Admin hanya baca, simpan ditolak) |
| Belum | Hitung Ulang slip Bulanan dan pindah total ke rincian di browser; konfirmasi HRD atas dua butir sementara; PPh 21 dan jembatan ke ERPNext; pesan "Komponen Otomatis tidak dapat diubah..." (guard K-130, fitur perbaikan tampilan terpisah setelah K-133) |
| Dokumen | [decisions/keputusan-2026-11-10-bpjs.md](../decisions/keputusan-2026-11-10-bpjs.md) bagian 8; catatan sesi [session-log-2026-11-10.md](session-log-2026-11-10.md) |

## Pembaruan 10 Nov 2026, sore (PPh 21 pada Payroll Slip, K-134)

| Item | Status |
|---|---|
| Langkah 1 sampai 3 | `84b093c`: field Status PTKP dan Ikut PPh 21 di `HRIS Employee`, DocType tarif TER dan pengaturan. Uji skrip OK 13 dan OK 32, GAGAL 0 |
| Langkah 4: PPh 21 pada slip | `9ad4fcf`: `services/payroll_pph21.py` (baru), patch `payroll_slip.py` (dipanggil setelah BPJS), validasi server PTKP di `HRIS Employee` (`_cek_pph21`), `uji_pph21_slip.py`. Tidak ada perubahan DocType. Belum di produksi |
| Aturan | Dipotong sekali sebulan pada slip **terakhir** yang tanggal bayarnya jatuh di bulan itu; bruto dari semua slip karyawan itu di bulan tersebut; tarif dari kategori TER (pemetaan PTKP di pengaturan); pengali NPWP bila NPWP kosong; rincian di Catatan Perhitungan |
| Uji skrip | `uji_pph21_slip.py` OK 22, GAGAL 0; regresi OK 77 (slip), OK 68 (BPJS), OK 13, OK 32 |
| Uji browser (tarif fiktif) | Lulus: PPh 21 tampil sebagai Potongan Otomatis (bruto 3.625.000, 1%, pajak 36.250); mematikan Kena Pajak pada satu baris Manual menurunkan pajak (33.000); PTKP kosong menampilkan pesan Masalah, Penyebab, Tindakan, Berwenang tanpa mengubah slip; data uji dibersihkan |
| Uji jadwal dan multi-slip (10 Nov malam) | `uji_slip_massal.py` OK 19 (`d645b00`): slip massal cakupan Semua, Department, Grup, mode background, idempotensi. `uji_pph21_jadwal.py` OK 9 (`e5c22e0`): enam jenis jadwal, tiap bulan 2026 tepat satu slip pertama dan satu terakhir. `uji_pph21_mingguan.py` OK 16 (`705fc4e`): PPh 21 pada slip Mingguan multi-slip dengan data nyata (2 dari 4 slip), dibuat urutan terbalik, idempoten. Jadwal Harian multi-slip pada data nyata belum diuji (logikanya sama dengan Mingguan). Risiko: bila slip terakhir bulan bayar dilewati karena Working Hour belum dihitung, PPh 21 bulan itu tidak terpotong; urutan kerja HRD: hitung Working Hour dulu, baru buat slip |
| Uji izin per peran (11 Nov) | `uji_izin_pph21.py` OK 30 (hris-uji.local): HR Admin menulis field PTKP, Settings, dan tarif TER; Payroll Admin, Payroll Manager, dan Direksi hanya membaca dan simpan PTKP ditolak. Izin tidak diubah (bagian 13 keputusan PPh 21). Uji browser per peran menunggu migrasi produksi K-102 |
| Belum | verifikasi HRD atau pajak (rumus TER, tarif resmi, pemetaan PTKP, NPWP, aturan harian atau mingguan); tahap 2b (rekonsiliasi, THR, pengurang BPJS per program); migrasi produksi K-102 |
| Dokumen | [decisions/keputusan-2026-11-10-pph21.md](../decisions/keputusan-2026-11-10-pph21.md); catatan sesi [session-log-2026-11-10.md](session-log-2026-11-10.md) |

## Pembaruan 11 sampai 12 Nov 2026 (HRIS Department K-136, Department Rule, pengali lembur)

| Item | Status |
|---|---|
| `HRIS Department` (K-136) | Sumber utama pohon Department; 164 Department disalin dari ERPNext plus akar "All Departments"; sinkron satu arah ke Department ERPNext; Link tahap 4a diganti. Uji OK |
| `HRIS Department Rule` | Pewarisan per parameter naik ke akar; parameter pertama `overtime_multiplier`; modul HRIS Employee Data; tab Audit Trail lulus di browser. Patch aturan akar idempoten (`7020e37`) |
| Tahap 4b: pengali lembur di slip | `_pengali_lembur` diperbaiki (`66b4825`); uji slip utuh OK 16 (`297dc6a`): pengali 1.0, 1.0, 1.75, 2.0 dan Lembur sesuai rumus |
| Risiko urutan di erp (terbukti di gladi) | `migrate` pada database tanpa pohon Department membuat patch aturan akar dilewati dan Patch Log tetap mencatatnya. Penanganan: `migrasi_department.py` membuat aturan akar dalam transaksi yang sama (`dd3c1ea`) |
| Runbook K-102 | Perintah `department <site> coba|salin` dan langkah 2b ditambahkan; gladi fase 1 dan 2 lulus di hris-uji, Audit Trail 3 HRIS Employee bersih. **Langkah 2b belum pernah jalan di erp** |
| Larangan "jangan migrasi K-102 sebelum 4b benar" | Dicabut (docs `6f4c126`) |
| Kinerja | Slip massal (p89, hris-uji): 150 slip 1,0 detik, perkiraan 1078 slip sekitar 7 detik (batas bawah, tanpa antrean dan commit worker) |
| K-137 | Pengali lembur dihitung per tanggal berlaku (Bulanan dan Harian) dan notifikasi slip Draft saat HRIS Department Rule berubah (bbbb27d, 8eb5c8e); uji akun Operator/Supervisor lulus (OK 17) |
| Belum | Jawaban HRD E1, E2, E5 (aturan selain pengali lembur per Department) |
| Dokumen | [decisions/keputusan-2026-11-11-hris-department.md](../decisions/keputusan-2026-11-11-hris-department.md) bagian 17 |

## Pembaruan 12 sampai 13 Nov 2026 (K-138 peminjaman ke Department, tahap 1 dan 2)

| Item | Status |
|---|---|
| Tahap 1 (`ab4908f`) | Field `borrowed_for_department`, `rule_follow`, `rule_department`; `tentukan_department`; validasi Grup tanpa Department; jadwal membawa Department tujuan. `uji_p9_tahap1` OK 17 |
| Tahap 2 (`904efc9`, `6f053d7`) | Working Hour mengisi `rule_department`; hook Shift Assignment menghitung ulang baris biasa, menandai baris Sudah Ditinjau, ber-adjustment, atau periode Final. `uji_p9_tahap2` OK 11; `uji_p9_alur` OK 9 |
| Deploy | Tahap 2 tidak butuh `migrate`; aman sebelum K-102 |
| Tahap 3 (`655300a`) | Slip memakai `rule_department` per hari untuk pengali lembur; kosong jatuh ke Department karyawan. `uji_p9_slip` OK 6; regresi lengkap lulus |
| Belum | Department Grup memicu hitung ulang; filter Department hitung ulang massal; komponen E1 |
| Dokumen | [decisions/keputusan-2026-11-12-peminjaman-aturan.md](../decisions/keputusan-2026-11-12-peminjaman-aturan.md) bagian 6 sampai 8; [session-log-2026-11-12.md](session-log-2026-11-12.md) |

## Pembaruan 13 Nov 2026 (E1 tahap 1, filter massal)

| Item | Status |
|---|---|
| Komponen E1 tahap 1 | `HRIS Pay Component` plus 6 komponen awal nonaktif; `uji_e1_katalog` OK 5. Belum memengaruhi slip |
| Filter Department hitung ulang massal | Memakai HRIS Employee, cocok persis (`ca7b0fa`); `uji_batch_department` OK 4 |
| Komponen E1 tahap 2 | Nilai per Department (2a, `0a52ac5`, OK 9) dan per Employee Group (2c, OK 7); Group menimpa Department sesuai rule_follow; Audit Trail baris komponen terbukti |
| Laporan biaya | Script Report `HRIS Biaya Tenaga Kerja` (`454d396`): bruto per Department atau Employee Group, hari pinjam dibebankan ke tujuan; `uji_biaya_laporan` OK 8, regresi slip OK 77. BPJS perusahaan tidak ada datanya. Belum teruji: Harian, lembur hari pinjam, akses per peran. Keputusan: [keputusan-2026-11-13-laporan-biaya.md](../decisions/keputusan-2026-11-13-laporan-biaya.md) |
| Belum | E1 tahap 3 (slip); BPJS perusahaan pada laporan biaya; verifikasi HRD kena pajak dan dasar BPJS; gladi 2b; tanggal K-102 |

## Pembaruan 14 Nov 2026 (K-139: tunjangan dan potongan komponen masuk Payroll Slip, 3b)
- Komponen aktif di `HRIS Pay Component` kini masuk `HRIS Payroll Slip` sebagai baris `Otomatis` (Pendapatan atau Potongan), disisipkan sebelum BPJS dan PPh 21. Kode: `services/tunjangan_slip.py`, perubahan di `payroll_slip.py` dan `payroll_pph21.py`. Rincian di [keputusan-2026-11-14-tunjangan-slip.md](../decisions/keputusan-2026-11-14-tunjangan-slip.md).
- Commit: `307f4c2` (3b) dan `e001a92` (peringatan nama ganda), keduanya sudah di `origin main`.
- Uji di `hris-uji.local`: `uji_tunjangan_slip_integrasi` OK 34, GAGAL 0; regresi 40 uji SAMA dengan patokan (13 uji + 27 uji), dan 8 uji slip SAMA setelah K7.
- Saklar `hris_tunjangan_ikut_pajak` di `site_config.json` (bawaan mati): tunjangan tidak ikut bruto PPh 21 kecuali saklar hidup.
- Tertunda: aturan "Bulanan + Per Hari Hadir" (fitur tersendiri), uji kecepatan pada banyak karyawan (1078 Employee Active), uji data nyata setelah K-102, nilai tunjangan sungguhan dan `is_taxable` dari HRD dan konsultan pajak.

## Langkah berikutnya (daftar lama, ditulis sebelum 16 Nov)

> Daftar terkini ada di bagian "Langkah berikutnya terkini (17 Nov 2026)" di akhir berkas.
1. Migrasi produksi K-102 lewat `produksi_k102.sh` (kini termasuk langkah 2b: `department coba` lalu `salin`) saat Efendy diminta masuk di luar jam kerja (cadangan baru, `siap`, `mulai`, restart, uji asap; latihan sudah lulus di site uji). Ulangi diagnosa `diag_db_k102.sh` tepat sebelum mulai karena jumlah Employee dapat berubah. Migrasi juga membuat tabel `HRIS Employee Pay` dan `HRIS Payroll Period` (kosong); izin baru `HRIS Payroll Schedule` (K-129) perlu diverifikasi hasilnya di produksi.
2. Setelah migrasi produksi: uji browser per peran (`HRIS Employee Admin`, `HRIS Payroll Manager`, `HRIS Direksi`, petugas tarik absensi, Kepala HRD) dan tarikan nyata oleh Operator.
3. `HRIS Payroll Slip` tahap pertama selesai dan teruji (9 Nov malam); pembuatan slip massal, per kelompok, dan per departemen sudah teruji (10 Nov, `d645b00`); berikutnya tahap 2b PPh 21 (HRIS Department, Department Rule, dan pengali lembur dari Department Rule selesai, lihat Pembaruan 11 sampai 12 Nov) (BPJS K-133 dan PPh 21 K-134 sudah ada di slip, lihat Pembaruan 10 Nov): satu fitur per sesi, dimulai dari diskusi rancangan. `HRIS Payroll Period` sudah dibuat dan teruji (K-128, 9 Nov).
4. Fitur Dokumen Karyawan: rancangan, dan uji apakah lampiran bawaan Employee dapat dibuka role yang hanya boleh membaca dokumen (belum terbukti).
5. Pembersihan site uji (hapus setelah migrasi aman, K-117; data gaji, periode, jadwal, dan user uji K-128 sudah dibersihkan 9 Nov; sisa site uji dibersihkan setelah migrasi aman) dan penghentian server dev port 8001 bila masih berjalan.
6. Sebelum produksi: daftar di agent-api.md. Butir daftar 31 Oktober yang belum dilaporkan selesai (tarik celah data, perapian kecil, agen Windows, uji browser 5c-1) tetap berlaku.
7. Permintaan ke HRD yang belum dikirim: slip contoh, format bank, daftar laporan, aturan cut-off, potongan, cuti, saldo awal; konfirmasi Kepala HRD soal lembur x1,0 (K-98).

## Pembaruan 16 Nov 2026 (K-141)
- Komponen Per Bulan kini dibayar sekali sebulan di slip pertama atau terakhir bulan bayar (pilihan Waktu Bayar per komponen). Selesai dan teruji di `hris-uji.local`; keputusan: [keputusan-2026-11-16-per-bulan.md](../decisions/keputusan-2026-11-16-per-bulan.md).
- Berikutnya: pengaturan PPh 21 (sesi 3), impor tarif TER (sesi 4), gladi ulang dan K-102.
- Bagian "Langkah berikutnya" di atas belum disesuaikan; dirapikan saat serah terima akhir sesi.

## Pembaruan 16 sampai 17 Nov 2026 (K-142 PPh 21, perbaikan uji usang, alat regresi)

| Item | Status |
|---|---|
| K-142 sesi 3 (menurut pesan commit) | `7ae5c71` KTP terisi dianggap punya NPWP; `f27177e` saklar tunjangan ikut pajak dipindah ke `HRIS PPh21 Settings` (site_config dihentikan); `6c1dc05` PTKP nominal dan biaya jabatan di Settings; `c9014c5` lalu `22fc87c` tarif Pasal 17 jadi DocType terpisah `P17-YYMM-NNNN`; `fe0bed6` kategori TER divalidasi dan jadi dropdown |
| K-142 sesi 4 | `d2f6916` impor CSV tarif TER dan Pasal 17, izin Import hanya System Manager; `43dc860` catatan. Dokumen: [../operations/impor-tarif/catatan-k142-sesi4.md](../operations/impor-tarif/catatan-k142-sesi4.md), [../operations/impor-tarif/panduan-impor-tarif.md](../operations/impor-tarif/panduan-impor-tarif.md) |
| Perbaikan uji usang | `b2c5a6a`, `2fb0208`, `8673e75`, `e64c8d1`, `5bf9aac`. Rencana: [../development/rencana-perbaikan-uji.md](../development/rencana-perbaikan-uji.md) |
| Regresi per 17 Nov (15:13 WIB) | 67 modul terukur: SAMA 59, BARU 7 (gagal 0), BEDA 0, ERROR 0, USANG 0, UKUR 1. Patokan tersimpan 66 modul |
| Alat regresi | `/home/it/runbook_k142/regresi_v2.sh` (di server, di luar repo). Rincian di [serah-terima-17nov2026.md](serah-terima-17nov2026.md) bagian 4 |
| Hanya di site uji | `allow_import` dan izin Import tarif PPh 21 belum ada di produksi; ikut K-102. Gladi `fase1` harus mencakupnya |
| Dokumen keputusan | [../decisions/keputusan-2026-11-17-k142.md](../decisions/keputusan-2026-11-17-k142.md) (disusun dari pesan commit dan log; isi sesi 1 dan 2 belum diketahui) |

## Langkah berikutnya terkini (17 Nov 2026)
1. Migrasi produksi K-102 lewat `produksi_k102.sh` (gladi ulang dan W6 sudah lulus 17 Nov 2026). Perlu jadwal di luar jam kerja HRD, cadangan produksi baru (batas 6 jam), dan diagnosa `diag_db_k102.sh` tepat sebelum mulai.
2. Uji browser per peran setelah migrasi produksi.
3. Dokumen yang belum ada datanya: empat dokumen `site_config`, runbook K-102 di repo (arsip skrip ada di `scripts/operations/k102/`), sidebar.
4. Opsional: S10b (`COLUMN_DEFAULT` enam kolom centang). Pemeriksaan modul uji berfungsi ganda selesai 17 Nov: hanya `uji_tampilan`, `uji_izin`, `uji_k126`, dan ketiganya sudah ditangani penjalan.
5. Verifikasi HRD atau konsultan pajak untuk tarif dan aturan PPh 21; permintaan ke HRD yang belum dikirim (lihat daftar lama butir 7).
6. Rapikan tabel "Belum teruji" dan "Tertunda" di atas dengan memeriksanya butir demi butir.

## Pembaruan 17 Nov 2026, sore (runbook K-102, W6, gladi resik)

| Item | Status |
|---|---|
| Runbook K-102 | `3939a64`: `cek_pasca.sh` diperluas (DocType Pasal 17, Period, Slip, Department, Department Rule; `allow_import`; izin Import hanya System Manager) dan kini berkode keluar sesuai hasil; dipanggil di gladi (langkah 2c) dan produksi (tahap 5b); `cek_pasca.sh` diarsipkan ke `scripts/operations/k102/` |
| Gambaran produksi sebelum migrasi | `/home/it/runbook_k102/cek_pasca_produksi_sebelum_20261117.txt` (banyak PERLU DICEK, sesuai karena belum dimigrasi) |
| Cadangan situs uji | `/home/it/cadangan_k102/20261117_163601-hris-uji_local-database.sql.gz`, diambil sebelum W6 dan gladi, dipakai memulihkan `hris-uji.local` |
| W6 (browser) | Payroll Summary Per Periode HPP-01107 dengan BONUS aktif: Zaskia Aulia Rp80.000 (sumber HCA-2611-2227), Usminah Rp0 (Tidak ada nilai), total Rp80.000; dialog Karyawan terkena HCA-2611-2227: 60 penerima. Efendy melaporkan W6 OK. Restart tidak diperlukan |
| Gladi resik | Fase 2 terbukti: HRIS Employee 1078 sebelum rollback, 0 sesudah. Efendy melaporkan langkah browser (data sama dengan produksi, Audit Trail bersih, tidak ada temuan). Keluaran fase 1 (langkah 2c, cek, jalankan) belum diperiksa Claude |
| Pemulihan uji | Restore cadangan 163601: HRIS Employee 1078, HCA 2, komponen aktif 0, `cek_pasca` SEMUA OK |
| Regresi | `regresi_v2.sh`: SAMA 66, UKUR 1, BEDA 0, ERROR 0, tabel kunci 3, 3, 1, 1, 3. Patokan tidak disimpan ulang |
| Temuan | `migrate` pada salinan produksi hanya menjalankan dua patch: `buat_aturan_akar_department` (dilewati karena akar belum ada; ditangani langkah 2b) dan `seed_pay_component_e1` (katalog awal nonaktif). `migrate` juga memperbarui DocType app `wms` (cabang fitur, diputuskan dibiarkan) |
| Berikutnya | Migrasi produksi K-102 dan uji browser per peran |

## Pembaruan 17 Nov 2026, malam (migrasi produksi K-102 selesai)

| Item | Status |
|---|---|
| Migrasi produksi K-102 | Selesai di erp.ciptamebel.co.id (mulai 19:50 WIB, hris main e095236). Cadangan 20261117_194933. migrate tanpa galat. Salin Department: 164 disalin, 165 baris termasuk akar, aturan akar DR-2611-0001. jalankan MIGRASI LULUS: 1078 HRIS Employee berstatus Berhasil, tabel Employee tidak berubah. cek_pasca SEMUA OK. Maintenance OFF |
| Pasca-migrasi | runbook awal dilaporkan OK oleh Efendy. Uji asap (ubah telepon satu karyawan) dan uji browser per peran belum dilaporkan |
| Data produksi | HRIS PPh21 TER Rate masih 0 baris dan PPh21 Settings nonaktif. Tarif TER harus diimpor (Data Import) sebelum PPh 21 diaktifkan |
| Keamanan cadangan | Berkas cadangan produksi di /home/it/cadangan_k102 diberi izin 600 |
| Keputusan import dan export | Jalur A dulu (Data Import bawaan Frappe untuk semua menu yang disepakati), lalu jalur B (tombol impor khusus HRIS Employee dengan pratinjau, kunci ID Finger atau nomor Employee). Import HRIS Employee: HRIS Employee Admin, HRIS HR Admin, Direksi. Export: Employee Admin, HR Admin, Payroll Manager, Direksi |
| Temuan awal | allow_import menyala hanya pada PPh21 TER Rate dan Pasal17 Rate. HRIS Employee belum punya allow_import dan belum punya izin Export |
| Berikutnya | Pemeriksaan kesiapan import, rancangan jalur A, uji di hris-uji.local, lalu produksi |

## Pembaruan 18-19 Nov 2026 (layout, device_code, Working Hour kosong, 6a)

| Item | Status |
|---|---|
| Layout HRIS Employee (5 tab) dan Working Hour (4 tab) | Diterapkan di `hris-uji.local`. `ptkp_status` dipindah ke tepat setelah `pph21_enrolled` (uji P5 lulus, `uji_pph21_field` OK 13). Belum diuji dengan akun HR User |
| `device_code` HRIS Device | Diterapkan di situs uji, kode otomatis terbukti. Uji validasi karakter terlarang dan kode ganda belum dilaporkan |
| Working Hour kosong dilewati | Terbukti di situs uji (saklar `hris_skip_hari_kosong`) |
| 6a potongan Bulanan, Harian opsi A, batas hari depan | Diterapkan di situs uji dan teruji; lihat [keputusan-2026-11-19-absen-6a.md](../decisions/keputusan-2026-11-19-absen-6a.md) |
| Regresi | SAMA 63, BEDA 3 (dijelaskan), ERROR 0; patokan disimpan ulang, 70 modul |
| Tertunda | Slip Harian nyata; pengaruh pajak Potongan Absen; produksi (migrate, saklar); 6b hapus Working Hour per batch; commit dan push |

## Hapus Massal Working Hour (6b) — 20 Nov 2026
- Selesai dan teruji di situs uji: Cek Dulu (blokir/peringatan/info), job hapus per batch, log audit, dialog di list view, blokir kunci periode, guard `on_trash`.
- Uji: hitung 20, job 16, kunci 10, on_trash 6. Regresi: SAMA 70, BEDA 0, ERROR 0; patokan 74 modul.
- Commit `4ec0593` sudah di-push. Bench sudah di-restart (guard `on_trash` aktif di semua situs pada bench ini).
- Produksi (20 Nov 2026, 10:54 WIB): `migrate` selesai tanpa selisih; tabel HRIS Hapus WH Log dan kolom `device_code` terverifikasi; `device_code` semua HRIS Device diseragamkan dengan situs uji. Belum: saklar `hris_hapus_wh_aktif` di produksi (sengaja tidak diset), uji hapus pada data produksi.
- Alur dan aturan: [../business/process-flows/hapus-working-hour.md](../business/process-flows/hapus-working-hour.md). Keputusan: [../decisions/keputusan-2026-11-19-hapus-working-hour.md](../decisions/keputusan-2026-11-19-hapus-working-hour.md).

## 21 Nov 2026: C4 tahap 5
Selesai di situs uji (commit 7cd4ffb). Rincian: docs/progress/c4-tahap5-tampilan.md. Tertunda: aturan Klasifikasi Absen, migrate produksi C4, Serial Number WP 221.

## 21 Nov 2026, 13:40 WIB: C4 live di produksi
Migrate dan restart selesai. Menunggu uji browser produksi dan pemulihan Serial Number WP 221.

## Pembaruan 25 sampai 30 Nov 2026 (sisi server, disusun 1 Des dari commit dan catatan sesi)

| Item | Status |
|---|---|
| Generator ID Finger (`60d0f53`) | Uji skrip 6 OK dan uji browser lulus (25 Nov) |
| `HRIS Device User` dan endpoint `push_device_users` (`5d6e16a`) | Uji skrip 7 OK dari 7 di site uji |
| Report perbandingan user mesin dan Employee (`c62c3e8`), catatan kiriman agen (`068b9e1`) | Hasil uji belum tercatat |
| Kartu Profil `HRIS Employee` (`818f4dc`, `3dd829c`) | Tampil di site uji |
| Field baru `HRIS Employee` dan validasi No Induk (`52d9299`) | Hasil migrate dan uji belum tercatat |
| Regresi 27 Nov (`7000205`) | SAMA 83, BEDA 0, ERROR 0; patokan 87 modul |
| Endpoint jadwal shift (`e483515`) | Uji E1 sampai E7 lulus (28 Nov) |
| Endpoint karyawan, department, pola shift (`0766368`, `5bc6d17`, `31e2798`) | Hasil uji server belum tercatat |
| Produksi | Migrate terakhir yang tercatat 21 Nov; perubahan DocType sesudahnya belum tercatat diterapkan |

## 1 Des 2026

| Item | Status |
|---|---|
| ID Finger: abaikan 99000 ke atas, tambah sumber `HRIS Device User`, endpoint nomor untuk Device Tool (`e59dfb9`) | Uji skrip 15 dari 15 di site uji |
| Catatan slip hari Tidak Lengkap (`e59dfb9`) | `uji_slip_harian` 15 dari 15, `uji_tidak_lengkap_slip` 13 dari 13 |
| Uji endpoint karyawan dan pola shift (`e59dfb9`) | 12 dari 12 dan 8 dari 8 |
| Regresi (14:37 WIB) | SAMA 86, BEDA 1 (`uji_id_finger`, jumlah uji bertambah), BARU 3, ERROR 0, UKUR 1; patokan belum disimpan |
| Keputusan | [keputusan-2026-12-01.md](../decisions/keputusan-2026-12-01.md) |

## G1-G4 (2 Des 2026)
Selesai di hris-uji.local, belum di produksi. Lihat g1-g4-2des2026.md.

## Produksi G1-G4 + toggle (3 Des 2026)
Sudah migrate di erp.ciptamebel.co.id (backup 20261203_134428, sekitar 13:44 WIB; restart sekitar 14:16 WIB; kode 548cd96). Error Log 24 jam = 0. Runbook: docs/runbook/migrate-produksi-g1-g4-toggle.md. Toggle masih nilai awal (sama perilaku lama), menunggu keputusan HRD.
