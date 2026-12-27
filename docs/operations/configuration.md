# Konfigurasi Pasca-Instalasi

## common_site_config.json
| Kunci | Nilai | Keterangan |
|---|---|---|
| `developer_mode` | 0 | Nilai 1 di konfigurasi bersama membuat socketio gagal autentikasi. Site uji boleh 1 di `site_config.json` |
| `redis_socketio` | sama dengan `redis_queue` | Diperlukan untuk realtime |
| `webserver_host` | `127.0.0.1` | Diperlukan untuk realtime |
| `pause_scheduler` | 1 | Scheduler sedang dijeda |

## HRIS Attendance Settings
| Field | Keterangan |
|---|---|
| Jatah Cuti Tahunan | Kosong atau 0 berarti 12 hari |
| Agent Enabled dan token | Akses agen Windows dan Device Tool; token hanya terlihat saat dibuat |
| Allowed IPs | Kosong berarti semua alamat diizinkan |

## site_config.json
`hris_hapus_wh_aktif`: saklar fitur hapus massal Working Hour.

Rincian server: [server-config-reference.md](server-config-reference.md).
