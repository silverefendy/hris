# Session Log 2026-12-04

## Dikerjakan
- Go-live infrastruktur `erp.ciptamebel.co.id` ke production lewat VPS gateway; ringkasan di [../operations/go-live-infrastruktur-erp.md](../operations/go-live-infrastruktur-erp.md) (commit 5fa224a).
- Penilaian kondisi aplikasi: Device Tool, aplikasi HRIS, kerapian program, dokumentasi.
- Dokumen permintaan konfirmasi dan data untuk HRD disusun (di luar repo); jawabannya diisi Efendy dan dicatat di [../decisions/keputusan-2026-12-04-jawaban-hrd.md](../decisions/keputusan-2026-12-04-jawaban-hrd.md).
- Dokumentasi dirapikan: `status.md` diringkas, ringkasan Device Tool 0.9.1 sampai M5b, `README.md` repo diperbarui.
- Audit server (skrip baca-saja) dijalankan; hasil di bawah.

## Hasil audit server (4 Des 2026, 20:53 WIB)
- Git server: tidak ada commit yang belum di-push; tertinggal satu commit dokumen (5fa224a).
- Supervisor: 6 dari 7 program `RUNNING`; `erp-node-socketio` `FATAL` (exited too quickly), sehingga realtime belum berfungsi.
- Data: HRIS Employee 1.078 = Employee ERPNext 1.078 (sinkron semua Berhasil), Working Hour 1.081, Raw Log 38.612, Payroll Slip 0, tarif TER 0, Error Log 24 jam 0.

## Temuan
- Hasil generate `bench setup nginx` tanpa `dns_multitenant` membuat blok untuk semua site (port berbeda); dipangkas ke blok erp saja.
- Konfigurasi bench memakai `log_format main` yang tidak ada bawaan di Ubuntu.
- Program socketio di supervisor dijalankan dengan `bench socketio`; dugaan penyebab kegagalan (PATH `node` dari nvm) belum terbukti.
- Dasar TER PPh 21 masih PP 58/2023 dan PMK 168/2023 (kategori A, B, C) menurut sumber sekunder; angka resmi harus diambil dari lampiran resmi. Verifikasi ditunda atas keputusan 4 Des.

## Tertunda
- Diagnosis dan perbaikan socketio.
- Verifikasi tabel G1 sampai G4 di produksi, uji asap produksi.
- Patch banner `deployment.md` (skrip sudah dijalankan di server; commit oleh Efendy).
- Sisa Device Tool (lihat status.md bagian 4).

## Langkah berikutnya
Lihat [status.md](status.md) bagian 5.
