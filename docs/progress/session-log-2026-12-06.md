# Session Log 6 Desember 2026

Lanjutan [session-log-2026-12-05.md](session-log-2026-12-05.md). Production `erp.ciptamebel.co.id`.

## 1. Realtime: selesai

Gejala setelah perbaikan `developer_mode` (5 Des): Console bersih dan WebSocket 101, tetapi list di tab lain tidak update dan popup dari server tidak muncul.

| Uji | Hasil | Arti |
|---|---|---|
| `PUBLISH events` ke redis 11000 tanpa room | Popup muncul | redis -> Node -> browser sehat |
| Ke room `user:Administrator` | Tidak muncul | Socket tidak tergabung ke room user/doctype |
| `PUBSUB NUMSUB events` | 11000: 1, 13000: 0 | Node berlangganan di redis_queue |

| Penyebab | Perbaikan (common_site_config) |
|---|---|
| `redis_socketio` menunjuk 13000 (cache), Node berlangganan 11000 | `redis_socketio` = `redis://127.0.0.1:11000`; restart web dan worker |
| Autentikasi socket memanggil domain publik lewat internet (VPS); user tidak dikenali sehingga socket tidak masuk room | `webserver_host` = `127.0.0.1` (Node memanggil gunicorn `127.0.0.1:8000` dengan header `X-Frappe-Site-Name`); restart socketio |

Hasil: popup ke `user:Administrator` muncul; list HRIS Holiday di tab lain langsung berubah.

Cadangan: `/home/it/backup-go-live/common_site_config.sebelum-redis-socketio.20261205-234757.json` dan `common_site_config.sebelum-webserver-host.<waktu>.json`.

## 2. Konfigurasi common_site_config yang wajib dipertahankan

| Kunci | Nilai | Alasan |
|---|---|---|
| `developer_mode` | 0 (site uji 1 di site_config sendiri) | Bila 1, Node mengganti port origin menjadi 8000 |
| `redis_socketio` | `redis://127.0.0.1:11000` | Harus sama dengan redis tempat Node berlangganan |
| `webserver_host` | `127.0.0.1` | Autentikasi socket lewat gunicorn lokal |
| `pause_scheduler` | 1 (sementara) | Belum diputuskan |

`common_site_config.json` **tidak** ikut `bench backup` (yang ikut hanya `site_config` per site). Salinannya perlu ikut backup harian.
