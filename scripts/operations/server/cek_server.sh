#!/bin/bash
# Cek konfigurasi produksi HRIS CML (baca-saja).
# Pakai: bash cek_server.sh   (hasil juga disimpan ke /tmp/cek_server_hasil.txt)
BENCH_DIR=/home/it/erp
SITE=erp.ciptamebel.co.id
exec > >(tee /tmp/cek_server_hasil.txt) 2>&1
OK=0; SALAH=0
lapor() { if [ "$2" = "OK" ]; then OK=$((OK+1)); echo "OK     $1"; else SALAH=$((SALAH+1)); echo "SALAH  $1 -> $3"; fi; }
cfg() { python3 -c "import json,sys; print(json.load(open(sys.argv[1])).get(sys.argv[2],''))" "$1" "$2" 2>/dev/null; }
cek_cfg() { local v; v=$(cfg "$1" "$2"); [ "$v" = "$3" ] && lapor "$4 $2 = $3" OK || lapor "$4 $2" SALAH "sekarang '$v', seharusnya '$3'"; }

echo "== Cek server $(hostname) $(date) =="
cd $BENCH_DIR || { echo "BERHENTI: $BENCH_DIR tidak ada"; exit 1; }

echo "-- 1. Versi"
echo "   bench $(bench --version 2>/dev/null) | node $(ls /home/it/.nvm/versions/node 2>/dev/null | tr '\n' ' ')| $(redis-server -v | awk '{print $3}') | $(nginx -v 2>&1)"
bench version 2>/dev/null | sed 's/^/   /'

echo "-- 2. common_site_config"
CS=sites/common_site_config.json
cek_cfg $CS developer_mode 0 common
cek_cfg $CS redis_cache redis://127.0.0.1:13000 common
cek_cfg $CS redis_queue redis://127.0.0.1:11000 common
cek_cfg $CS redis_socketio redis://127.0.0.1:11000 common
cek_cfg $CS webserver_host 127.0.0.1 common
cek_cfg $CS webserver_port 8000 common
cek_cfg $CS socketio_port 9000 common
echo "   (info) pause_scheduler = $(cfg $CS pause_scheduler)"

echo "-- 3. site_config $SITE"
SC=sites/$SITE/site_config.json
cek_cfg $SC host_name https://$SITE site
cek_cfg $SC developer_mode 0 site

echo "-- 4. Supervisor"
[ -L /etc/supervisor/conf.d/erp.conf ] && lapor "symlink supervisor erp.conf" OK || lapor "symlink supervisor erp.conf" SALAH "tidak ada"
N=$(sudo supervisorctl status 2>/dev/null | grep -c RUNNING)
[ "$N" -eq 7 ] && lapor "7 program RUNNING" OK || lapor "program RUNNING" SALAH "hanya $N dari 7"
NODEPATH=$(grep -A8 "program:erp-node-socketio" config/supervisor.conf | grep -o 'PATH="[^:"]*' | cut -d'"' -f2)
[ -n "$NODEPATH" ] && [ -x "$NODEPATH/node" ] && lapor "PATH node socketio ($NODEPATH)" OK || lapor "PATH node di program socketio" SALAH "tidak ada atau node tidak ditemukan"

echo "-- 5. Nginx"
[ -L /etc/nginx/conf.d/erp.conf ] && lapor "symlink nginx erp.conf" OK || lapor "symlink nginx erp.conf" SALAH "tidak ada"
[ -f /etc/nginx/conf.d/00-logformat.conf ] && lapor "00-logformat.conf" OK || lapor "00-logformat.conf" SALAH "tidak ada"
[ ! -e /etc/nginx/sites-enabled/default ] && lapor "site default dicabut" OK || lapor "site default" SALAH "masih aktif"
sudo nginx -t >/dev/null 2>&1 && lapor "nginx -t" OK || lapor "nginx -t" SALAH "konfigurasi error"
[ "$(stat -c %A /home/it | cut -c10)" = "x" ] && lapor "/home/it o+x" OK || lapor "/home/it o+x" SALAH "nginx tidak bisa baca aset"

echo "-- 6. Port"
for P in 80 8000 9000 11000 13000; do
    ss -ltn | grep -q ":$P " && lapor "port $P listen" OK || lapor "port $P" SALAH "tidak listen"
done

echo "-- 7. HTTP dan realtime"
C=$(curl -s -o /dev/null -w "%{http_code}" -H "X-Frappe-Site-Name: $SITE" http://127.0.0.1:8000/api/method/ping)
[ "$C" = "200" ] && lapor "gunicorn 127.0.0.1:8000 ping" OK || lapor "gunicorn ping" SALAH "HTTP $C"
C=$(curl -s -o /dev/null -w "%{http_code}" -H "Host: $SITE" http://127.0.0.1/api/method/ping)
[ "$C" = "200" ] && lapor "nginx VM port 80 ping" OK || lapor "nginx VM ping" SALAH "HTTP $C"
C=$(curl -s -o /dev/null -m 10 -w "%{http_code}" https://$SITE/api/method/ping)
[ "$C" = "200" ] && lapor "https://$SITE (lewat VPS)" OK || lapor "https://$SITE" SALAH "HTTP $C"
S=$(redis-cli -p 11000 PUBSUB NUMSUB events | tail -1)
[ "$S" = "1" ] && lapor "socketio berlangganan events di 11000" OK || lapor "langganan events" SALAH "$S pelanggan"

echo "-- 8. Backup"
crontab -l 2>/dev/null | grep -q backup_harian.sh && lapor "cron backup harian" OK || lapor "cron backup harian" SALAH "belum ada"
[ -d /srv/backup-hris ] && lapor "folder /srv/backup-hris" OK || lapor "folder /srv/backup-hris" SALAH "belum ada"
systemctl is-active --quiet smbd && lapor "samba aktif" OK || lapor "samba" SALAH "tidak aktif"

echo "== Ringkas: OK $OK, SALAH $SALAH =="
echo
echo "== Lampiran: isi config/nginx-erp.conf =="
cat config/nginx-erp.conf
echo "== Lampiran: blok socketio di supervisor.conf =="
grep -A10 "program:erp-node-socketio" config/supervisor.conf
