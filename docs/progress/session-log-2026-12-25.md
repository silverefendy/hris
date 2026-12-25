# Session Log 25 Desember 2026

## Server HRIS
| Perubahan | Keterangan |
|---|---|
| Jatah cuti | Field `annual_leave_quota` di HRIS Attendance Settings (0 atau kosong = 12). Form Leave Balance baru mengisinya otomatis |
| Laporan baru | HRIS Saldo Cuti, HRIS Rincian Telat dan Lembur, HRIS Daftar Transfer Gaji (hanya periode Final) |
| Ringkasan absensi | Kolom Sakit, Izin, Cuti, Mangkir; filter Department memakai HRIS Department |
| Sidebar | HRIS Attendance dan HRIS Payroll dikelompokkan (DocType Sidebar, `hris/<module>/sidebar/`) |

Commit: `84ad91a`. Di site uji: sidebar tampil berkelompok dan laporan Saldo Cuti berjalan.

**Galat:** Rincian Telat dan Lembur gagal (`ModuleNotFoundError`) karena nama folder tidak sama dengan nama report. Skrip `perbaiki_laporan.sh` disiapkan, belum dilaporkan diterapkan. Migrate produksi belum dilaporkan.

## Device Tool 0.9.25 (skrip `hdt_0925.ps1`, belum dilaporkan diterapkan)
- Layar **Pilih jari berbeda** (dari Master user). Pengguna memilih satu mesin; hanya `template_master` yang berubah, database dicadangkan dulu, tercatat di `master_log`.
- Toolbar Master user dibuat dua baris; tombol Ubah nama sebelumnya terpotong.
- Teruji: kompilasi Mono (C# 5) dan 10 uji logika dengan data tiruan. Tampilan di Windows belum diuji.

## Koreksi daftar sisa pekerjaan
- Ubah nama massal (K3) **sudah ada**: Perbarui nama di mesin, dengan pratinjau, batas per klik bawaan 20, maksimal 100.
- Uji `T10` masih lolos (16/16); ia hanya memeriksa berkas pengirim. Tidak diubah.
- Privilege tetap dikirim sebagai User.

## Belum selesai
- Uji 0.9.23 dan 0.9.24 belum dilaporkan.
- Merapikan Kelola salinan (menunggu screenshot).
- 80 baris yang dilewati Backup jari: selesaikan konflik di Master user, lalu Backup jari lagi.
- `data-model.md`, `api.md`.

## Catatan teknis
- Folder report harus sama dengan nama report (huruf kecil, spasi menjadi `_`).
- DocType, report, atau page baru harus ditambahkan ke berkas Sidebar module-nya.
