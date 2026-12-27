# Keputusan 2026-12-27: HRMS dan CI

## 1. HRMS
HRMS tidak dipakai lagi karena fungsinya sudah ada di HRIS. Disetujui langkah 1 saja.

| Langkah | Isi | Status |
|---|---|---|
| 1. Lepas dari kode | `hrms` dikeluarkan dari `required_apps` di `hris/hooks.py`. Tidak mengubah data, HRMS tetap terpasang | Disetujui; uji di site uji belum dilaporkan |
| 2. Uninstall dari site | Menghapus DocType HRMS beserta datanya dan custom field buatannya | Ditunda; uji di site uji, cadangkan, dan minta persetujuan dulu |

`hrms` **tetap** ada di `scripts/operations/server/bench.conf` sampai langkah 2 selesai: database produksi masih mencatat HRMS terpasang, sehingga server hasil rebuild tetap memerlukan kodenya.

### Hasil pemeriksaan kode
| Hal | Hasil |
|---|---|
| Import atau Link ke DocType HRMS | Tidak ada |
| Custom field buatan HRMS yang dipakai kode HRIS | Tidak ada |
| `attendance_device_id` | Field bawaan `Employee` ERPNext v16 |

## 2. CI
CI di GitHub dijalankan manual saja (`workflow_dispatch`). Uji utama tetap di site uji. Claude menanyakan hasil uji di setiap sesi yang mengubah kode server (lihat `CLAUDE.md`).

Catatan: CI belum menjalankan uji HRIS, karena berkas `uji_*.py` tidak ditemukan oleh `bench run-tests`. Saat ini CI hanya memeriksa instalasi di site kosong.

## 3. Sisa cuti tahunan
Disampaikan Efendy (27 dan 28 Desember): cuti bertambah tiap tanggal 26 mulai Januari; sisa tahun lalu hangus mulai 27 Maret (bisa diatur); karyawan baru berhak setelah 12 bulan; cuti bersama hanya Lebaran dan memotong sisa cuti. Kode belum diubah; lihat [rancangan](../business/rancangan-sisa-cuti-maret.md).
