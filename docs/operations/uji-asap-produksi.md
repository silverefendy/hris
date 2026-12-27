# Uji asap dan per peran (production)

Disusun 27 Desember 2026 dari berkas hak akses di repo. Belum dijalankan. Bila hak akses di server pernah diubah lewat Role Permission Manager, hasilnya bisa berbeda.

## Persiapan
- Bagian 1 boleh memakai akun sehari-hari. Untuk bagian 2, pakai satu user uji yang **hanya** punya satu peran HRIS pada satu waktu. Jangan beri `System Manager`.
- Hanya membuka halaman; jangan menyimpan atau Submit data.
- Setelah selesai, nonaktifkan user uji.

## 1. Uji asap
| # | Langkah | Harapan | Hasil |
|---|---|---|---|
| 1 | Login dan buka menu HRIS | Tampil tanpa error | |
| 2 | Buka satu HRIS Employee | Tampil | |
| 3 | Buka daftar HRIS Working Hour | Tampil | |
| 4 | Buka laporan HRIS Saldo Cuti | Tampil | |
| 5 | Buka Konsol Mesin | Tampil | |
| 6 | Buka HRIS Holiday | 1 dan 5 Januari 2027 ada | |

## 2. Uji per peran
| Peran | Harus bisa | Harus ditolak | Hasil |
|---|---|---|---|
| HRIS HR Admin | Employee, Leave Request, Working Hour, laporan Saldo Cuti | Employee Pay, Payroll Slip, Biaya Tenaga Kerja | |
| HRIS Manager | Seperti HR Admin, ditambah Attendance Settings | Employee Pay, Payroll Slip | |
| HRIS Direksi | Employee Pay, Biaya Tenaga Kerja, Daftar Transfer Gaji | Attendance Settings | |
| HRIS Payroll Manager | Employee Pay, Periode, Slip, Biaya Tenaga Kerja | Membuat Leave Request | |
| HRIS Payroll Admin | Employee Pay `Harian`, Periode, Slip | Employee Pay `Bulanan`, Biaya Tenaga Kerja | |
| HRIS Payroll User | Membaca Periode, Jadwal Gaji, Leave Request | Employee Pay, Payroll Slip | |
| HRIS Attendance Operator | Device, Raw Log, membaca Working Hour | Leave Request, Employee Pay | |
| HRIS Attendance Supervisor | Membaca Shift dan Working Hour | Mengubah Working Hour, Employee Pay | |
| HRIS Employee Admin | Membuat dan mengubah Employee | Leave Request, Employee Pay | |
