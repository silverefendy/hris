#!/bin/bash
# Tujuan : memasang paket OS yang dibutuhkan server produksi.
# Syarat : pengguna biasa dengan sudo; MariaDB, Python, Node (nvm), bench sudah dipasang
#          manual (lihat docs/operations/rebuild-server.md bagian 2).
# Aman diulang: ya.
sudo apt-get update
sudo apt-get install -y nginx supervisor samba rsync git curl
sudo systemctl enable nginx supervisor smbd
echo "Selesai. Lanjut: bash 20_bench.sh"
