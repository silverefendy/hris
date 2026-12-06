#!/bin/bash
# Tujuan : menyiapkan backup harian: folder, pengguna SMB, cron, dan share Samba (read-only).
# Pakai  : bash 60_backup.sh            -> menampilkan alamat VM lalu berhenti
#          bash 60_backup.sh 192.168.1.0/24   -> subnet LAN kantor yang boleh mengakses share
# Interaktif: diminta kata sandi sudo, lalu kata sandi baru untuk pengguna SMB hrisbackup (2x).
# Cadangan: /etc/samba/smb.conf.sebelum-hris
# Aman diulang: ya.
D="$(cd "$(dirname "$0")" && pwd)"; . "$D/bench.conf"
SUBNET="${1:-}"
echo "== Alamat VM =="; ip -4 -o addr show | awk '{print $2, $4}'
[ -n "$SUBNET" ] || { echo "BERHENTI: jalankan lagi dengan subnet LAN, contoh: bash 60_backup.sh 192.168.1.0/24"; exit 1; }
id hrisbackup >/dev/null 2>&1 || sudo useradd -M -s /usr/sbin/nologin hrisbackup
sudo mkdir -p "$BACKUP_DIR"; sudo chown it:hrisbackup "$BACKUP_DIR"; sudo chmod 2750 "$BACKUP_DIR"
chmod 750 "$D/backup_harian.sh"
( crontab -l 2>/dev/null | grep -v backup_harian.sh; echo "0 $BACKUP_HOUR * * * $D/backup_harian.sh" ) | crontab -
crontab -l | grep backup_harian
[ -f /etc/samba/smb.conf.sebelum-hris ] || sudo cp /etc/samba/smb.conf /etc/samba/smb.conf.sebelum-hris
if ! grep -q "^\[backup-hris\]" /etc/samba/smb.conf; then
sudo tee -a /etc/samba/smb.conf >/dev/null <<EOS

[backup-hris]
   path = $BACKUP_DIR
   read only = yes
   browseable = yes
   valid users = hrisbackup
   hosts allow = 127.0.0.1 $SUBNET
   hosts deny = 0.0.0.0/0
EOS
fi
sudo testparm -s 2>/dev/null | sed -n '/\[backup-hris\]/,/^$/p'
echo "Masukkan kata sandi SMB untuk hrisbackup:"; sudo smbpasswd -a hrisbackup
sudo systemctl restart smbd; systemctl is-active smbd
echo "== Backup pertama =="; "$D/backup_harian.sh"; tail -3 /home/it/backup_harian.log; ls -lh "$BACKUP_DIR" | tail -6
