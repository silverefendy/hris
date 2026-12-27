# Instalasi dari Nol

## Prasyarat
Frappe v16 dan ERPNext v16. HRMS tidak diwajibkan.

## Langkah (site baru)
```bash
bench get-app --branch version-16 erpnext
bench get-app https://github.com/silverefendy/hris --branch main
bench --site NAMA_SITE install-app erpnext
bench --site NAMA_SITE install-app hris
```
Ganti `NAMA_SITE` dengan nama site. Langkah ini belum diuji pada server tanpa HRMS.

## Membangun ulang server yang sudah ada
Ikuti [rebuild-server.md](rebuild-server.md). Selama HRMS belum di-uninstall dari site, server hasil rebuild tetap memerlukan app `hrms`.
