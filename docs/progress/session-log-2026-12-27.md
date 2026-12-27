# Session Log 27 Desember 2026

## Hasil uji (dilaporkan Efendy)
- Server: pull dan migrate site uji serta produksi aman; produksi memuat 2 sidebar, field jatah cuti, dan 3 report.
- Sidebar dan jatah cuti lolos (nilai uji 15 sudah dikembalikan ke 12).
- Device Tool bagian D lolos; satu jari sudah dipilih manual, 4 belum.
- Laporan (B4) tidak dilaporkan terpisah.

## Perbaikan
- Payroll Summary: pesan "Pilih Tanggal." muncul saat dibuka, karena muat pertama berjalan sebelum isian terisi.
- Sidebar HRIS Payroll: halaman pertama menjadi Periode Gaji.
- Device Tool 0.9.26: kolom Isi di Pilih jari berbeda; Backup jari menampilkan jumlah yang sudah dipilih manual.

Perbaikan di atas menunggu diterapkan dan diuji.

## Referensi baru
- [data-model-referensi.md](../architecture/data-model-referensi.md)
- [api-referensi.md](../architecture/api-referensi.md)
