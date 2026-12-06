# Runbook: Membangun Ulang Server Produksi dari Nol

Ditulis 6 Desember 2026. Tujuan: orang lain (bukan penulis aslinya) bisa memulihkan `erp.ciptamebel.co.id` bila VM atau server rusak. Rincian setiap berkas konfigurasi ada di [server-config-reference.md](server-config-reference.md).

**Status skrip:** skrip di `scripts/operations/server/` ditulis 6 Des 2026 dan **belum pernah dijalankan pada server kosong**. Yang teruji di server berjalan: `cek_server.sh`, `60_backup.sh`, dan `backup_harian.sh`. Saat rebuild pertama, jalankan skrip satu per satu dan baca keluarannya; jangan jalankan berurutan tanpa membaca.

## 1. Gambaran: apa yang dipulihkan dari mana

| Lapis | Isi | Sumber pemulihan |
|---|---|---|
| 1. Server | Paket OS, nginx, supervisor, samba, cron | Skrip `10_paket.sh`, `50_layanan.sh`, `60_backup.sh` |
| 2. Bench (Frappe) | `common_site_config.json`, port, redis, supervisor.conf | Skrip `20_bench.sh` + templat di repo |
| 3. Aplikasi | erpnext, hrms, hris, wms | Skrip `30_aplikasi.sh` (dari GitHub) |
| 4. Site | Database dan berkas (foto, lampiran) | Backup harian (`40_site.sh restore`) |
| 5. Jalur internet | VPS (nginx publik, SSL), tailnet | Mesin terpisah; lihat [go-live-infrastruktur-erp.md](go-live-infrastruktur-erp.md) |

Satu-satunya berkas yang diedit saat ada perubahan nilai: `scripts/operations/server/bench.conf`.

## 2. Prasyarat (manual, sekali)

Kondisi server saat dokumen ini ditulis (acuan, bukan kewajiban versi yang sama):

| Komponen | Versi saat ini |
|---|---|
| OS | Ubuntu 24.04 (nginx 1.24.0); zona waktu sistem UTC |
| Pengguna | `it` (punya sudo) |
| Bench | 5.31.0, terpasang lewat `uv tool` (Python 3.14) |
| Node | v24.21.0 lewat nvm, di `/home/it/.nvm/versions/node/v24.21.0` |
| Redis | 7.0.15 |
| MariaDB | terpasang di VM yang sama |
| frappe / erpnext / hrms | 16.53.0 / 16.52.1 / 16.52.0 (cabang `version-16`) |
| hris / wms | cabang `main`; repo `silverefendy/hris` dan `silverefendy/wms` |

Langkah:

1. Pasang Ubuntu dan buat pengguna `it` dengan sudo.
2. Pasang MariaDB, Python, Node (nvm), dan `bench` mengikuti **panduan instalasi resmi Frappe v16** (dokumentasi Frappe). Kami tidak menyalin panduan itu karena berubah antarversi. Catat kata sandi root MariaDB yang dipakai.
3. Buat bench: `bench init --frappe-branch version-16 /home/it/erp` (nama folder harus `erp`, karena path dipakai di konfigurasi).
4. Ambil repo hris agar skrip tersedia: `git clone https://github.com/silverefendy/hris /home/it/erp/apps/hris`. Repo hris dan wms butuh akses GitHub; bila privat, siapkan nama pengguna dan token.

## 3. Urutan menjalankan skrip

Semua dijalankan sebagai pengguna `it`, dari folder `/home/it/erp/apps/hris/scripts/operations/server/`. Setiap skrip aman diulang.

| No | Perintah | Hasil yang diharapkan |
|---|---|---|
| 1 | `bash 10_paket.sh` | Paket terpasang: nginx, supervisor, samba, rsync. **Samba harus ada sebelum langkah 6** |
| 2 | `bash 20_bench.sh` | `common_site_config.json` terisi; `config/nginx-erp.conf` dan `config/supervisor.conf` tersalin dari templat |
| 3 | `bash 30_aplikasi.sh` | Empat aplikasi ada di `apps/`; `bench build` selesai |
| 4a | Site baru: `bash 40_site.sh baru` | Site dibuat (diminta kata sandi root MariaDB dan kata sandi Administrator baru) |
| 4b | Dari backup: `bash 40_site.sh restore /jalur/database.sql.gz [publik.tar] [privat.tar]` | Database dipulihkan, aplikasi terpasang, `migrate` selesai |
| 5 | `bash 50_layanan.sh` | nginx dan supervisor aktif; 7 program `RUNNING` |
| 6 | `bash 60_backup.sh <subnet LAN>` (tanpa argumen: hanya menampilkan alamat VM) | Folder backup, cron harian 02:00 WIB (19:00 UTC), dan share SMB aktif; backup pertama dijalankan |
| 7 | `bash cek_server.sh` | Semua baris `OK` |

Berkas backup untuk langkah 4b diambil dari share SMB lama atau dari salinan di PC (lihat bagian 6.4 di referensi).

## 4. Sesudah rebuild

1. Hubungkan lagi jalur internet (VPS) bila alamat VM di tailnet berubah: ubah tujuan `proxy_pass` di nginx VPS.
2. Uji dari browser: login, buka satu HRIS Holiday, ubah di tab lain, pastikan list berubah tanpa refresh (realtime).
3. Scheduler: `pause_scheduler` di `common_site_config.json` bernilai 1 (dijeda). Biarkan sampai ada keputusan.
4. Jalankan `cek_server.sh`; semua harus `OK`.
5. Catat tanggal rebuild dan hasilnya di `docs/progress/`.

## 5. Hal yang tidak ada di repo (sengaja)

| Hal | Alasan | Di mana |
|---|---|---|
| Kata sandi root MariaDB, Administrator, SMB | Rahasia | Pengelola kata sandi milik perusahaan (tentukan penanggung jawabnya) |
| `site_config.json` (berisi kata sandi database) | Rahasia | Ikut backup harian di folder backup yang dilindungi |
| Konfigurasi VPS | Mesin lain | Cadangan di VPS: `/root/backup-erp-go-live/` |

## 6. Bila ada yang gagal

| Gejala | Periksa |
|---|---|
| `cek_server.sh` menunjukkan SALAH | Baca kolom keterangan di barisnya; cocokkan dengan [server-config-reference.md](server-config-reference.md) |
| `60_backup.sh`: `smbpasswd: command not found` | Samba belum terpasang: `sudo apt-get install -y samba`, lalu ulangi `60_backup.sh` |
| Aset (CSS/JS) 403 | `chmod o+x /home/it` |
| socketio `FATAL` | PATH Node di program `erp-node-socketio` pada `config/supervisor.conf` |
| Realtime tidak berjalan | Tiga kunci di `common_site_config.json`: `developer_mode 0`, `redis_socketio` = port redis_queue, `webserver_host 127.0.0.1` |
| Situs tidak terbuka dari internet | Sisi VPS dan tailnet, bukan VM |
