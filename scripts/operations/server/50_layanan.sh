#!/bin/bash
# Tujuan : mengaktifkan nginx (port 80) dan supervisor (7 program) untuk bench ini.
# Yang dilakukan: chmod o+x /home/it; salin 00-logformat.conf; symlink nginx-erp.conf dan
#                 supervisor.conf; cabut site default nginx; reload.
# Aman diulang: ya.
D="$(cd "$(dirname "$0")" && pwd)"; . "$D/bench.conf"
sudo chmod o+x /home/it
sudo cp "$D/templates/00-logformat.conf" /etc/nginx/conf.d/00-logformat.conf
sudo ln -sf "$BENCH_DIR/config/nginx-erp.conf" /etc/nginx/conf.d/erp.conf
sudo rm -f /etc/nginx/sites-enabled/default
sudo nginx -t || { echo "BERHENTI: konfigurasi nginx error"; exit 1; }
sudo systemctl reload nginx || sudo systemctl restart nginx
sudo ln -sf "$BENCH_DIR/config/supervisor.conf" /etc/supervisor/conf.d/erp.conf
sudo supervisorctl reread && sudo supervisorctl update
sleep 5
sudo supervisorctl status
echo "Selesai. Lanjut: bash 60_backup.sh <subnet LAN>, lalu bash cek_server.sh"
