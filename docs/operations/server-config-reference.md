# Referensi Konfigurasi Server Produksi

Ditulis 6 Desember 2026. Menjelaskan setiap berkas, folder, dan pengaturan di server produksi `erp.ciptamebel.co.id`, beserta alasannya. Urutan pemulihan ada di [rebuild-server.md](rebuild-server.md).

## 1. Peta jalur

`Internet -> VPS (nginx + SSL) -> tailnet -> VM: nginx port 80 -> gunicorn 127.0.0.1:8000 (Python) dan socketio 127.0.0.1:9000 (Node)`

Redis: `13000` (cache) dan `11000` (queue; juga dipakai realtime). Semua layanan VM dijalankan **supervisor**, bukan `bench start`.

## 2. Folder penting di VM

| Folder | Isi |
|---|---|
| `/home/it/erp` | Bench (Frappe) |
| `/home/it/erp/apps/` | Aplikasi: frappe, erpnext, hrms, hris, wms |
| `/home/it/erp/sites/` | Site dan `common_site_config.json` |
| `/home/it/erp/sites/erp.ciptamebel.co.id/` | Site produksi: `site_config.json`, `private/` (backup dan berkas pribadi), `public/` |
| `/home/it/erp/config/` | `supervisor.conf`, `nginx-erp.conf`, konfigurasi redis (dibuat bench) |
| `/home/it/erp/logs/` | Log: `node-socketio.log`, `node-socketio.error.log`, dan lainnya |
| `/home/it/backup-go-live/` | Cadangan manual sebelum setiap perubahan konfigurasi (nama berisi waktu) |
| `/srv/backup-hris/` | Backup harian (lihat bagian 6) |
| `/home/it/erp/apps/hris/scripts/operations/server/` | Skrip rebuild dan backup (berada di repo) |

## 3. Konfigurasi Frappe (lapis bench)

### 3.1 `sites/common_site_config.json` (berlaku untuk semua site)

| Kunci | Nilai | Alasan |
|---|---|---|
| `developer_mode` | 0 | Bila 1, Node mengganti port origin menjadi 8000 dan autentikasi realtime gagal. Site uji memakai `site_config` sendiri |
| `redis_cache` | `redis://127.0.0.1:13000` | Redis cache |
| `redis_queue` | `redis://127.0.0.1:11000` | Antrian job |
| `redis_socketio` | `redis://127.0.0.1:11000` | **Harus sama** dengan redis tempat Node berlangganan (queue). Bila 13000, pesan realtime hilang tanpa error |
| `webserver_host` | `127.0.0.1` | Node memeriksa login langsung ke gunicorn lokal. Tanpa ini ia memanggil domain publik lewat internet, user tidak dikenali dan realtime ke room user/list tidak sampai |
| `webserver_port` | 8000 | Port gunicorn |
| `socketio_port` | 9000 | Port Node |
| `pause_scheduler` | 1 | Scheduler Frappe dijeda (sengaja, menunggu keputusan). Konsekuensi: Data Import desk tidak bisa dipakai |

Berkas ini **tidak** ikut `bench backup`; salinannya masuk arsip `config-server-*.tar.gz` pada backup harian.

### 3.2 `sites/erp.ciptamebel.co.id/site_config.json`

`host_name` = `https://erp.ciptamebel.co.id`, `developer_mode` = 0. Berisi juga kata sandi database (jangan disalin ke repo atau chat). Ikut backup harian.

## 4. Layanan

### 4.1 Supervisor

- Konfigurasi: `/home/it/erp/config/supervisor.conf`, dihubungkan lewat symlink `/etc/supervisor/conf.d/erp.conf`.
- Tujuh program: `erp-redis-cache`, `erp-redis-queue`, `erp-frappe-web` (gunicorn, 9 worker), `erp-node-socketio`, `erp-frappe-schedule`, `erp-frappe-short-worker-0`, `erp-frappe-long-worker-0`.
- Program socketio **wajib** memiliki baris `environment=PATH="/home/it/.nvm/versions/node/v24.21.0/bin:..."`. Tanpa itu `node` tidak ditemukan dan program berstatus `FATAL`. Baris ini hilang bila `bench setup supervisor` dijalankan ulang atau versi Node berganti; karena itu disimpan di templat repo.
- Perintah harian: `sudo supervisorctl status`, `sudo supervisorctl restart erp-web:erp-node-socketio`, `sudo supervisorctl restart all`.

### 4.2 nginx VM

- `/home/it/erp/config/nginx-erp.conf` -> symlink `/etc/nginx/conf.d/erp.conf` (hanya blok `erp.ciptamebel.co.id`, port 80; blok site uji sengaja dibuang).
- `/etc/nginx/conf.d/00-logformat.conf` mendefinisikan `log_format main` (Ubuntu tidak menyediakannya).
- Site `default` di `/etc/nginx/sites-enabled/` dicabut.
- `chmod o+x /home/it` agar nginx dapat membaca aset di `/home/it/erp/sites`.
- Uji: `sudo nginx -t`, lalu `sudo systemctl reload nginx`.

## 5. Templat konfigurasi di repo

Folder `scripts/operations/server/templates/` menyimpan salinan konfigurasi yang diketahui baik (diambil 6 Des 2026): `nginx-erp.conf`, `supervisor.conf`, `00-logformat.conf`. Bila konfigurasi di server diubah sengaja, perbarui templat dan commit.

## 6. Backup

### 6.1 Apa yang terjadi tiap hari

| Waktu | Aksi | Hasil |
|---|---|---|
| 02:00 setiap hari (cron milik pengguna `it`) | Menjalankan `backup_harian.sh` | Lihat tabel di bawah |

Urutan di dalam `backup_harian.sh`:

1. `bench --site erp.ciptamebel.co.id backup --with-files` membuat tiga berkas di `sites/erp.ciptamebel.co.id/private/backups/`: `*-database.sql.gz`, `*-files.tar`, `*-private-files.tar`, dan satu `*-site_config_backup.json`.
2. `rsync` menyalin berkas itu ke `/srv/backup-hris/`.
3. Arsip `config-server-<tanggal>.tar.gz` dibuat, berisi `common_site_config.json`, `supervisor.conf`, `nginx-erp.conf`.
4. Berkas di `/srv/backup-hris` yang lebih tua dari 14 hari dihapus.
5. Log ditulis ke `/home/it/backup_harian.log` (baris `mulai` dan `selesai`).

Pengaturan (jam, lama simpan, folder) ada di `bench.conf`: `BACKUP_HOUR`, `BACKUP_KEEP_DAYS`, `BACKUP_DIR`.

### 6.2 Folder dan izin

| Item | Nilai |
|---|---|
| Folder | `/srv/backup-hris`, pemilik `it`, grup `hrisbackup`, mode `2750` (setgid) |
| Berkas | mode `640` |
| Pengguna sistem `hrisbackup` | tanpa shell dan tanpa home; hanya dipakai untuk login SMB |

### 6.3 Share SMB (Samba)

- Nama share: `backup-hris`, alamat dari Windows: `\\<alamat VM>\backup-hris`.
- **Read-only**, hanya pengguna `hrisbackup`, hanya dari subnet LAN yang diberikan saat `60_backup.sh` dijalankan (`hosts allow`).
- Konfigurasi di `/etc/samba/smb.conf` (blok `[backup-hris]` di akhir berkas); cadangan asli `/etc/samba/smb.conf.sebelum-hris`.
- Kata sandi SMB dibuat dengan `sudo smbpasswd -a hrisbackup` (bukan kata sandi login Linux).
- Layanan: `sudo systemctl status smbd`.

### 6.4 Menyalin backup ke luar VM (penting)

Backup yang hanya ada di VM yang sama ikut hilang bila VM rusak. Salin berkala ke PC atau NAS:

1. Di Windows buka File Explorer, ketik `\\<alamat VM>\backup-hris`, login `hrisbackup`.
2. Salin berkas terbaru (database, files, private-files, config-server) ke PC atau NAS. Simpan minimal dua generasi.
3. Berkas berisi data KTP, rekening, dan gaji: simpan di PC yang tidak dipakai bersama.

### 6.5 Cara memulihkan

Lihat [rebuild-server.md](rebuild-server.md), langkah 4b. Singkatnya: `bash 40_site.sh restore <database.sql.gz> <files.tar> <private-files.tar>`.

### 6.6 Memeriksa backup

| Pemeriksaan | Perintah |
|---|---|
| Cron terpasang | `crontab -l` (ada baris `backup_harian.sh`) |
| Log terakhir | `tail -5 /home/it/backup_harian.log` (harus ada `selesai` dari dini hari) |
| Berkas ada dan baru | `ls -lh /srv/backup-hris` |
| Semua sekaligus | `bash cek_server.sh` (bagian 8) |

## 7. Hal yang tidak boleh dilupakan

| Hal | Alasan |
|---|---|
| Jangan jalankan `bench start` di VM produksi | Bentrok port dengan supervisor (9000, 11000, 13000) |
| Setelah `bench setup supervisor`, `bench setup nginx`, atau upgrade bench, jalankan `cek_server.sh` | Perintah itu menimpa konfigurasi di atas |
| Jangan commit `site_config.json` | Berisi kata sandi database |
| Perubahan konfigurasi: buat cadangan lebih dulu di `/home/it/backup-go-live/` | Memudahkan rollback |

## 8. Sisi VPS

Tidak diuraikan di sini; lihat [go-live-infrastruktur-erp.md](go-live-infrastruktur-erp.md). Cadangan konfigurasi VPS ada di VPS pada `/root/backup-erp-go-live/`.
