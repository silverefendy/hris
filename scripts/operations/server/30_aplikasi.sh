#!/bin/bash
# Tujuan : mengambil aplikasi dari GitHub sesuai daftar APPS di bench.conf, lalu bench build.
# Catatan: repo privat akan meminta nama pengguna dan token GitHub.
# Aman diulang: ya (aplikasi yang sudah ada dilewati).
D="$(cd "$(dirname "$0")" && pwd)"; . "$D/bench.conf"
cd "$BENCH_DIR" || { echo "BERHENTI"; exit 1; }
export PATH="/home/it/.local/bin:$NODE_BIN:$PATH"
echo "$APPS" | while IFS='|' read -r nama url cabang; do
    [ -z "$nama" ] && continue
    if [ -d "apps/$nama" ]; then echo "ADA     $nama (dilewati)"; continue; fi
    echo "AMBIL   $nama ($cabang)"
    bench get-app "$url" --branch "$cabang" || { echo "GAGAL $nama"; exit 1; }
done
bench build
echo "Selesai. Lanjut: bash 40_site.sh baru   ATAU   bash 40_site.sh restore <database.sql.gz> [publik.tar] [privat.tar]"
