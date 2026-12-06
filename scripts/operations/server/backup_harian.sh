#!/bin/bash
# Dijalankan cron setiap hari (jam di bench.conf: BACKUP_HOUR). Log: /home/it/backup_harian.log
# 1) bench backup --with-files  2) rsync ke BACKUP_DIR  3) arsip config server  4) hapus yang tua
D="$(cd "$(dirname "$0")" && pwd)"; . "$D/bench.conf"
export PATH="/home/it/.local/bin:$NODE_BIN:/usr/local/bin:/usr/bin:/bin"
LOG=/home/it/backup_harian.log
cd "$BENCH_DIR" || exit 1
echo "$(date) mulai" >> "$LOG"
[ -d "$BACKUP_DIR" ] || { echo "$(date) GAGAL folder $BACKUP_DIR tidak ada" >> "$LOG"; exit 1; }
bench --site "$SITE" backup --with-files >> "$LOG" 2>&1 || { echo "$(date) GAGAL bench backup" >> "$LOG"; exit 1; }
find "sites/$SITE/private/backups" -type f -mtime +"$BACKUP_KEEP_DAYS" -delete
rsync -rt --chmod=D2750,F640 "sites/$SITE/private/backups/" "$BACKUP_DIR/" >> "$LOG" 2>&1
tar -czf "$BACKUP_DIR/config-server-$(date +%Y%m%d-%H%M).tar.gz" sites/common_site_config.json config/supervisor.conf config/nginx-erp.conf >> "$LOG" 2>&1
chmod 640 "$BACKUP_DIR"/config-server-*.tar.gz 2>/dev/null
find "$BACKUP_DIR" -type f -mtime +"$BACKUP_KEEP_DAYS" -delete
echo "$(date) selesai" >> "$LOG"
