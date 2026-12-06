#!/bin/bash
# Tujuan : mengisi common_site_config.json (lapis bench) dan memasang templat nginx/supervisor
#          ke folder config bench. Nilai diambil dari bench.conf.
# Syarat : bench sudah dibuat di BENCH_DIR (bench init).
# Cadangan: /home/it/backup-go-live/*.sebelum-20.<waktu>
# Aman diulang: ya.
D="$(cd "$(dirname "$0")" && pwd)"; . "$D/bench.conf"
cd "$BENCH_DIR" || { echo "BERHENTI: $BENCH_DIR tidak ada (jalankan bench init dulu)"; exit 1; }
export PATH="/home/it/.local/bin:$NODE_BIN:$PATH"
W=$(date +%Y%m%d-%H%M%S); mkdir -p /home/it/backup-go-live
[ -f sites/common_site_config.json ] && cp sites/common_site_config.json /home/it/backup-go-live/common_site_config.sebelum-20.$W.json
bench set-config -g developer_mode 0
bench set-config -g redis_cache "$REDIS_CACHE"
bench set-config -g redis_queue "$REDIS_QUEUE"
bench set-config -g redis_socketio "$REDIS_SOCKETIO"
bench set-config -g webserver_host "$WEBSERVER_HOST"
bench set-config -g webserver_port "$WEBSERVER_PORT"
bench set-config -g socketio_port "$SOCKETIO_PORT"
bench set-config -g pause_scheduler 1
mkdir -p config
for f in nginx-erp.conf supervisor.conf; do
    [ -f config/$f ] && cp config/$f /home/it/backup-go-live/$f.sebelum-20.$W
    cp "$D/templates/$f" config/$f && echo "OK templat $f -> config/$f"
done
grep -q "$NODE_BIN" config/supervisor.conf || echo "PERINGATAN: PATH Node ($NODE_BIN) tidak ada di config/supervisor.conf; sesuaikan baris environment= pada program socketio"
echo "Selesai. Lanjut: bash 30_aplikasi.sh"
