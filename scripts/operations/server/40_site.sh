#!/bin/bash
# Tujuan : membuat site baru atau memulihkan dari backup, memasang aplikasi, migrate, set host_name.
# Pakai  : bash 40_site.sh baru
#          bash 40_site.sh restore /jalur/database.sql.gz [/jalur/files.tar] [/jalur/private-files.tar]
# Catatan: meminta kata sandi root MariaDB dan (site baru) kata sandi Administrator. Jangan ditulis di skrip.
#          Mode restore membuat site kosong lebih dulu bila belum ada, lalu memulihkan di atasnya.
# Aman diulang: ya.
D="$(cd "$(dirname "$0")" && pwd)"; . "$D/bench.conf"
cd "$BENCH_DIR" || { echo "BERHENTI"; exit 1; }
export PATH="/home/it/.local/bin:$NODE_BIN:$PATH"
MODE="${1:-}"
case "$MODE" in
  baru)
    [ -d "sites/$SITE" ] && echo "Site sudah ada, dilewati" || bench new-site "$SITE" ;;
  restore)
    DB="${2:-}"; [ -f "$DB" ] || { echo "BERHENTI: berkas database '$DB' tidak ada"; exit 1; }
    [ -d "sites/$SITE" ] || bench new-site "$SITE"
    ARGS=()
    [ -n "${3:-}" ] && ARGS+=(--with-public-files "$3")
    [ -n "${4:-}" ] && ARGS+=(--with-private-files "$4")
    bench --site "$SITE" restore "$DB" "${ARGS[@]}" ;;
  *) echo "Pakai: bash 40_site.sh baru | restore <database.sql.gz> [files.tar] [private-files.tar]"; exit 1 ;;
esac
echo "$APPS" | while IFS='|' read -r nama url cabang; do
    [ -z "$nama" ] && continue
    bench --site "$SITE" list-apps | grep -qx "$nama" && echo "TERPASANG $nama" || bench --site "$SITE" install-app "$nama"
done
bench --site "$SITE" migrate
bench --site "$SITE" set-config host_name "https://$SITE"
bench --site "$SITE" set-config developer_mode 0
echo "Selesai. Lanjut: bash 50_layanan.sh"
