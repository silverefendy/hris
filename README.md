# HRIS CML

Aplikasi HRIS (Human Resource Information System) untuk PT Ciptamebel, dibangun sebagai custom app Frappe/ERPNext v16 (`hris`) yang berdampingan dengan ERPNext dan HRMS.

## Isi

| Bagian | Fungsi |
|---|---|
| Absensi | Mesin absensi, Raw Log, shift, rotasi, penugasan, Working Hour (telat, pulang cepat, lembur, jam koreksi) |
| Data karyawan | HRIS Employee (sinkron satu arah ke Employee ERPNext), Department, Device User |
| Penggajian | Jadwal gaji, periode, slip, komponen gaji, BPJS, PPh 21 |
| Device Tool | Aplikasi Windows (C#) di `tools/device_tool` untuk menarik log dan mengelola user mesin |

## Prasyarat

Frappe v16, ERPNext, dan HRMS (`required_apps`).

## Instalasi

```bash
cd $PATH_TO_YOUR_BENCH
bench get-app $URL_OF_THIS_REPO --branch main
bench --site $SITE install-app hris
```

Langkah lengkap dan deployment produksi: [docs/operations/](docs/operations/).

## Dokumentasi

- Mulai dari [docs/README.md](docs/README.md).
- Kondisi terkini: [docs/progress/status.md](docs/progress/status.md).
- Keputusan: [docs/decisions/README.md](docs/decisions/README.md).
- Kerja dengan AI: [CLAUDE.md](CLAUDE.md).

## Kontribusi dan keamanan

Lihat [CONTRIBUTING.md](CONTRIBUTING.md) dan [SECURITY.md](SECURITY.md). Hook pre-commit (ruff, eslint, prettier, pyupgrade) belum diaktifkan.

## Lisensi

MIT (sementara; keputusan final belum diambil).
