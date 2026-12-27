# Keputusan 2026-12-27: HRMS

## Rencana
HRMS direncanakan tidak dipakai lagi karena fungsinya sudah ada di HRIS. Kode belum diubah. Menggantikan K-03 bila diterapkan.

## Hasil pemeriksaan kode
| Hal | Hasil |
|---|---|
| Import atau Link ke DocType HRMS | Tidak ada |
| Custom field buatan HRMS yang dipakai kode HRIS | Tidak ada |
| `attendance_device_id` | Field bawaan `Employee` ERPNext v16 (komentar di `hris/setup/install.py` keliru menyebut HRMS) |
| Yang masih merujuk HRMS | `required_apps` di `hris/hooks.py`, daftar app di `scripts/operations/server/bench.conf` |

## Dua langkah terpisah
1. Lepas ketergantungan di kode: tidak mengubah data, HRMS tetap terpasang.
2. Uninstall HRMS dari site: menghapus DocType HRMS beserta datanya dan custom field buatannya. Uji dulu di site uji, cadangkan, dan minta persetujuan sebelum produksi.
