# Go-live Infrastruktur: erp.ciptamebel.co.id Production

Diperbarui: 4 Desember 2026 (direvisi setelah audit server)

Cakupan: memindahkan site `erp.ciptamebel.co.id` dari mode development ke production dan membukanya lewat internet melalui VPS gateway. Site uji `hris-uji.local` tetap lokal. Ini terpisah dari migrasi data K-102 ([deployment.md](deployment.md), [../progress/go-live.md](../progress/go-live.md)).

Aturan penulisan: tanpa IP atau nama mesin internal (sesuai CLAUDE.md).

## 1. Hasil akhir

| Hal | Kondisi |
|---|---|
| Akses internet | `https://erp.ciptamebel.co.id` berfungsi (dilaporkan Efendy, 4 Des 2026; desk dengan ikon ERPNext, Frappe HR, WMS, HRIS, Framework tampil) |
| Layanan di VM (audit 4 Des) | 6 dari 7 program supervisor `RUNNING` (web, schedule, dua worker, redis cache dan queue). **`erp-node-socketio` `FATAL` (exited too quickly): realtime belum berfungsi** |
| Site uji | `hris-uji.local` tidak punya domain publik; dijalankan manual dengan `bench --site hris-uji.local serve --port 8001` dan hanya dijangkau dari jaringan lokal |
| Konfigurasi lain di VPS | Tidak berubah: hash sha256 tujuh file (nginx.conf, limits.conf, tiga site lain, `acl.hujson`, `config.yaml`) cocok sebelum dan sesudah |
| Scheduler | Tetap dijeda (belum diputuskan diaktifkan) |
| Error Log 24 jam | 0 (audit 4 Des) |

## 2. Arsitektur

```
Internet -> VPS nginx (SSL, domain erp) -> tailnet -> nginx VM aplikasi (port 80)
                                                        -> gunicorn 127.0.0.1:8000
                                                        -> socketio 127.0.0.1:9000
Uji: bench serve port 8001 di VM (manual, lokal saja)
```

Pola mengikuti site lain di VPS: VPS yang menerminasi SSL, lalu `proxy_pass` ke VM lewat tailnet.

## 3. Komponen dan lokasi

### VPS (hanya menambah satu file)

| Item | Detail |
|---|---|
| Blok nginx | `/etc/nginx/sites-available/erpcml`, symlink di `sites-enabled`; tidak ada file lama yang diedit |
| Sertifikat | `certbot certonly --webroot` (webroot `/var/www/certbot`), perpanjangan otomatis lewat `certbot.timer` |
| Rate limit login | Zona `erp_login` (20 permintaan per menit, burst 20) didefinisikan di file erp sendiri untuk `/api/method/login`. Zona `login` di `limits.conf` tidak dipakai karena satu IP publik kantor dipakai banyak user |
| Header dan upload | `Host`, `X-Forwarded-*`, `X-Forwarded-Proto https`, `client_max_body_size 50m`, `proxy_read_timeout 300s`, lokasi `/socket.io` dengan header Upgrade |
| Cadangan | `/root/backup-erp-go-live/` (arsip `/etc/nginx` dan `/etc/letsencrypt/renewal`, salinan konfigurasi headscale, `hash-sebelum.txt`) |

### VM aplikasi (bench `/home/it/erp`)

| Item | Detail |
|---|---|
| Paket | `nginx` dan `supervisor` dipasang lewat apt |
| nginx | `/etc/nginx/conf.d/erp.conf` -> symlink ke `config/nginx-erp.conf` (hanya blok `upstream` dan site erp port 80, dipangkas dari `config/nginx.conf`) |
| Format log | `/etc/nginx/conf.d/00-logformat.conf` mendefinisikan `log_format main` (dibutuhkan konfigurasi bench, tidak ada bawaan di Ubuntu) |
| supervisor | `/etc/supervisor/conf.d/erp.conf` -> symlink ke `config/supervisor.conf`; program: web (gunicorn bind `127.0.0.1:8000`), schedule, short-worker, long-worker, redis-cache, redis-queue, node-socketio. Program socketio memakai perintah `bench socketio` |
| Site erp | `site_config.json`: `developer_mode` = 0, `host_name` = `https://erp.ciptamebel.co.id`. `common_site_config.json` tidak diubah (`developer_mode` = 1 dan `pause_scheduler` = 1 tetap berlaku untuk site lain) |
| Aset | `bench build --production` dijalankan; `chmod o+x /home/it` agar nginx bisa membaca `sites/assets` |

## 4. Urutan yang dikerjakan (3 sampai 4 Desember 2026)

1. Inventaris baca-saja VPS dan VM.
2. Cadangan: nginx VPS plus snapshot hash; site erp (`bench backup --with-files`) plus salinan konfigurasi bench.
3. Pasang nginx dan supervisor di VM, buat konfigurasi bench di `config/` (belum dipasang ke sistem).
4. Uji konektivitas VPS ke VM (tailnet, port 80).
5. VPS: blok HTTP, terbitkan sertifikat, lalu blok HTTPS penuh; hash tujuh file diperiksa ulang (semua OK).
6. VM: matikan `bench start`, atur `site_config`, build aset, pasang konfigurasi nginx dan supervisor, reload.
7. Audit server 4 Des: layanan, data produksi, git (hasil di bagian 1 dan di status.md).

## 5. Temuan dan pelajaran

| Temuan | Penyebab dan penanganan |
|---|---|
| `nginx -t` gagal: `unknown log format "main"` | Ubuntu tidak mendefinisikan format `main`. Ditangani dengan file `00-logformat.conf` |
| `bench setup nginx` tanpa `dns_multitenant` membuat blok untuk **semua** site | Site erp di port 80, `test.local` di 8001, `hris-uji.local` di 8002. Itu akan bentrok dengan server uji manual di port 8001 dan membuka site uji ke jaringan lokal. Ditangani dengan memangkas ke blok erp saja (`config/nginx-erp.conf`). Asumsi awal "hanya `default_site` yang dilayani" ternyata keliru |
| Cadangan `site_config` ikut tertimpa saat skrip diulang | Berkas `erp_site_config.sebelum-vm3.json` di `/home/it/backup-go-live/` sudah berisi `developer_mode` 0. Untuk rollback pakai `erp_site_config.json.<waktu>` hasil cadangan awal |
| Port 8000 masih dipakai `bench start` saat pemasangan | VM di-reboot untuk membebaskan port (efek samping: kernel baru ikut aktif) |
| Blok VPS terpasang sebelum VM siap | Tidak berdampak buruk; erp sempat menjawab 404 dari nginx default VM sampai konfigurasi bench terpasang |
| Tampilan paste skrip panjang di terminal kacau | Berkas tetap utuh; verifikasi lewat `tail` atau hasil jalannya skrip, bukan tampilan paste |
| `erp-node-socketio` FATAL (ditemukan audit 4 Des) | Program dijalankan dengan `bench socketio`. Dugaan, belum terbukti: `node` dari nvm tidak ada di PATH supervisor. Diagnosis: baca `logs/node-socketio.error.log` dan jalankan `bench socketio` manual |

## 6. Cara kerja sehari-hari setelah production

| Sebelumnya (dev) | Sekarang |
|---|---|
| `bench start` | Tidak dipakai untuk erp; layanan dijalankan supervisor |
| Python berubah, reload otomatis | `sudo supervisorctl restart all` |
| Ubah DocType di site erp | Ubah di `hris-uji.local` (`developer_mode` masih 1), lalu `bench --site erp.ciptamebel.co.id migrate` dan restart |
| Akses langsung `<ip-vm>:8000` | Tidak tersedia (gunicorn hanya di `127.0.0.1`). Pakai domain (HTTPS), atau port 80 VM untuk keperluan IT |
| Server uji di port 8001 | Jalankan manual (`tmux` atau `nohup` agar tidak mati saat SSH ditutup) |

## 7. Rollback

VM:
```bash
sudo supervisorctl stop all
sudo rm -f /etc/nginx/conf.d/erp.conf /etc/supervisor/conf.d/erp.conf
sudo supervisorctl reread; sudo supervisorctl update; sudo systemctl reload nginx
cp /home/it/backup-go-live/erp_site_config.json.<waktu> /home/it/erp/sites/erp.ciptamebel.co.id/site_config.json
# lalu bench start seperti semula
```

VPS (melepas erp tanpa menyentuh site lain):
```bash
sudo rm /etc/nginx/sites-enabled/erpcml && sudo nginx -t && sudo systemctl reload nginx
```

## 8. Belum terbukti atau belum diputuskan

| Hal | Kondisi |
|---|---|
| Realtime (socket.io) | **Tidak berfungsi** selama `erp-node-socketio` FATAL; perlu diagnosis dan perbaikan. Setelah itu uji WebSocket di browser (DevTools, filter `socket.io`, harapan status 101) |
| Firewall `ufw` VM | Status belum dilihat; akses `http://<ip-vm>` (port 80) dari LAN belum diuji |
| Scheduler | Dijeda; perlu keputusan dan pengecekan Scheduled Job Type dan email keluar sebelum diaktifkan |
| Satu atau dua bench | Belum diputuskan. `bench build` dan `bench watch` menulis ke folder aset yang sama dengan production, jadi pengembangan di site uji bisa langsung terlihat di production |
| Port 8001 uji | Terbuka ke jaringan lokal selama `bench serve` berjalan; pembatasan lewat firewall belum dibuat |
| `deployment.md` | Banner catatan cara restart baru ditambahkan lewat skrip patch (commit oleh Efendy); isi di dalamnya yang menyebut `bench start` tetap mengacu cara lama |
| HTTPS di jaringan lokal | Akses lewat IP memakai HTTP polos; untuk pengguna HRD disarankan memakai domain |
| Dokumentasi pendukung | Isi `docs/operations/installation.md` dan `configuration.md` masih kerangka |
