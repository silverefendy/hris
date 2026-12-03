# Runbook: Migrate Produksi G1-G4, Toggle Komponen, dan Laporan Biaya

Status: SELESAI DIJALANKAN, 3 Desember 2026. Commit kode: 548cd96.
Cakupan: G1 gaji Harian, G2 cuti/izin/sakit, G3 lembur libur, G4 laporan biaya + saldo cuti + Cuti Bersama,
toggle komponen (HRIS Pay Component), HRIS Daily Incentive Rule, laporan biaya mengikuti toggle.

## 1. Kondisi sebelum migrate
| Butir | Nilai |
|---|---|
| DocType baru (Daily Incentive Rule, Leave Balance, Collective Leave, Leave Request) | Belum ada |
| Kolom pay_on_* di HRIS Pay Component | Belum ada |
| HRIS Pay Component | 6 komponen, semua tidak aktif |
| Employee Pay, Payroll Period, Payroll Slip, Employee Component | 0 baris |

Karena belum ada data gaji, tidak ada angka lama yang bisa berubah.

## 2. Pelaksanaan
| No | Langkah | Hasil |
|---|---|---|
| 1 | Cek kode (commit 548cd96) dan konfirmasi YA | Cocok |
| 2 | Backup dengan --with-files | Berkas 20261203_134428-<site>-* terbentuk |
| 3 | migrate dan clear-cache | Selesai tanpa error |
| 4 | Baseline: semua pay_on_* komponen = 1; simpan HRIS Daily Incentive Rule (Cuti 0, Izin 0, Sakit 1, Mangkir 0, Telat 1, Pulang Cepat 1) | 6 komponen terisi |
| 5 | Verifikasi otomatis | 4 DocType ada; nilai sesuai |
| 6 | Restart (restart_produksi.sh) | Web, worker, schedule memakai kode baru |

## 3. Skrip yang dipakai (disimpan di server, di luar repo)
| Skrip | Fungsi |
|---|---|
| cek_produksi.sh | Cek kondisi, hanya baca |
| migrate_produksi.sh | Backup, migrate, baseline, verifikasi; berhenti bila ada kegagalan |
| restart_produksi.sh | Restart lewat tmux dengan pengecekan port |

## 4. Temuan penting
- Produksi dijalankan dengan bench start (honcho) di sesi tmux, bukan supervisor atau systemd.
- Menjalankan bench start kedua gagal: port Redis sudah dipakai, dan honcho mematikan semua proses bila satu proses mati. Produksi tidak terpengaruh.
- Web auto-reload saat kode berubah; worker dan schedule tidak. Keduanya baru memakai kode baru setelah restart.
- Bila honcho berhenti, sesi tmux ikut tertutup. Skrip restart membuat sesi baru.
- Konsol: gunakan satu baris exec(...) dan berkas Python yang memuat try/finally sendiri; blok try/finally yang ditempel langsung ke konsol tidak dieksekusi.

## 5. Rollback
1. Hentikan akses pengguna.
2. bench --site <SITE_PRODUKSI> restore <berkas-database> --with-public-files <berkas> --with-private-files <berkas>
3. Kembalikan kode ke commit sebelumnya bila perlu, lalu restart.
4. Verifikasi dan catat penyebabnya.

## 6. Tertunda
- Aturan HRD: cuti tahunan (sementara 12 hari), pengali lembur libur, aktivasi komponen dan nilai toggle.
- Pemasangan production (supervisor dan nginx): dirancang di sesi tersendiri.
- Sisa uji browser lama.
