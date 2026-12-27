# Troubleshooting

| Gejala | Penyebab | Solusi |
|---|---|---|
| Program socketio `FATAL` | PATH Node hilang di `config/supervisor.conf` (terjadi setelah `bench setup supervisor` atau ganti versi Node) | Kembalikan baris PATH, lalu muat ulang supervisor |
| Console: `Unauthorized` dari socketio | `developer_mode` 1 di `common_site_config.json` | Set 0, restart socketio |
| List tidak berubah tanpa refresh | `redis_socketio` atau `webserver_host` salah | Lihat [configuration.md](configuration.md) |
| Data Import ditolak | Scheduler dijeda (`pause_scheduler`) | Impor lewat skrip, atau aktifkan scheduler setelah diputuskan |
| Report gagal `ModuleNotFoundError` | Nama folder report tidak sama dengan nama report (huruf kecil, spasi menjadi `_`) | Samakan nama folder |
| DocType, report, atau page baru tidak muncul di menu | Belum ditambahkan ke Sidebar module | Tambahkan ke berkas Sidebar |
| Build Device Tool: file sedang dipakai | Aplikasi masih terbuka | Tutup aplikasi, lalu build lagi |
