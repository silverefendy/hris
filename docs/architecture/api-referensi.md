# Referensi API (`@frappe.whitelist`, 27 Desember 2026)

Kolom "Cek akses" dicari otomatis di badan fungsi. Yang tidak terdeteksi sudah ditinjau manual: hanya jatah_default, yang mengembalikan angka jatah cuti saja.

| Fungsi | Argumen | Cek akses |
|---|---|---|
| `hris.hris_attendance.doctype.hris_attendance_settings.hris_attendance_settings.generate_agent_token` | - | terdeteksi |
| `hris.hris_attendance.integrations.agent_api.push_punches` | device, punches | terdeteksi |
| `hris.hris_attendance.integrations.device_user_api.push_device_users` | device, users, snapshot_at, is_last | terdeteksi |
| `hris.hris_attendance.integrations.id_finger_api.get_id_finger_berikutnya` | - | terdeteksi |
| `hris.hris_attendance.integrations.karyawan_api.get_karyawan` | - | terdeteksi |
| `hris.hris_attendance.integrations.karyawan_api.get_department` | - | terdeteksi |
| `hris.hris_attendance.integrations.karyawan_api.simpan_department` | perubahan, uji, oleh | terdeteksi |
| `hris.hris_attendance.integrations.karyawan_department_api.simpan_department_karyawan` | perubahan, uji, oleh | terdeteksi |
| `hris.hris_attendance.integrations.pola_shift_api.get_pola_shift` | dari, sampai | terdeteksi |
| `hris.hris_attendance.integrations.shift_api.get_jadwal_shift` | dari, sampai | terdeteksi |
| `hris.hris_attendance.services.audit_trail.get_audit_trail` | doctype, name | terdeteksi |
| `hris.hris_attendance.services.delete_raw_log.check_delete` | device_name, date_from, date_to | terdeteksi |
| `hris.hris_attendance.services.delete_raw_log.enqueue_delete` | device_name, date_from, date_to, confirm_name | terdeteksi |
| `hris.hris_attendance.services.delete_raw_log.delete_status` | device_name | terdeteksi |
| `hris.hris_attendance.services.pull_device.fetch_device_info` | device_name | terdeteksi |
| `hris.hris_attendance.services.pull_device.check_pull` | device_name, date_from, date_to | terdeteksi |
| `hris.hris_attendance.services.pull_device.enqueue_pull` | device_name, date_from, date_to | terdeteksi |
| `hris.hris_attendance.services.pull_device.pull_status` | device_name | terdeteksi |
| `hris.hris_attendance.services.pull_device.riwayat` | device_name | terdeteksi |
| `hris.hris_attendance.services.rematch_raw_log.check_rematch` | device_user_id, date_from, date_to | terdeteksi |
| `hris.hris_attendance.services.rematch_raw_log.run_rematch` | device_user_id, date_from, date_to | terdeteksi |
| `hris.hris_attendance.services.saldo_cuti.jatah_default` | - | **periksa** |
| `hris.hris_attendance.services.shift_schedule.get_employee_schedule` | employee, from_date, to_date | terdeteksi |
| `hris.hris_attendance.services.working_hour_batch.recalculate_working_hours` | from_date, to_date, scope, employee, department, employee_group, company, skip_reviewed | terdeteksi |
| `hris.hris_attendance.services.working_hour_batch.get_recalc_status` | run_id | terdeteksi |
| `hris.hris_attendance.services.working_hour_hapus.check_delete` | date_from, date_to, karyawan, status, tanpa_gaji | terdeteksi |
| `hris.hris_attendance.services.working_hour_hapus_job.fitur_status` | - | terdeteksi |
| `hris.hris_attendance.services.working_hour_hapus_job.enqueue_delete` | date_from, date_to, karyawan, status, tanpa_gaji, confirm_total, konfirmasi | terdeteksi |
| `hris.hris_attendance.services.working_hour_hapus_job.delete_status` | - | terdeteksi |
| `hris.hris_employee_data.services.department_sync.sinkron_ulang` | nama | terdeteksi |
| `hris.hris_employee_data.services.employee_sync.sinkron_ulang` | nama | terdeteksi |
| `hris.hris_employee_data.services.id_finger.ambil_id_berikutnya` | - | terdeteksi |
| `hris.hris_payroll.doctype.hris_payroll_period.hris_payroll_period.get_readiness` | name | terdeteksi |
| `hris.hris_payroll.doctype.hris_payroll_period.hris_payroll_period.tinjau` | name | terdeteksi |
| `hris.hris_payroll.doctype.hris_payroll_period.hris_payroll_period.kembalikan` | name | terdeteksi |
| `hris.hris_payroll.doctype.hris_payroll_period.hris_payroll_period.finalkan` | name | terdeteksi |
| `hris.hris_payroll.doctype.hris_payroll_period.hris_payroll_period.buka_kembali` | name, alasan | terdeteksi |
| `hris.hris_payroll.doctype.hris_pph21_settings.hris_pph21_settings.kategori_ter` | - | terdeteksi |
| `hris.hris_payroll.services.hca_pratinjau.pratinjau` | name | terdeteksi |
| `hris.hris_payroll.services.hec_massal.pratinjau` | component, date_from, date_to, department, termasuk_anak, employee_group | terdeteksi |
| `hris.hris_payroll.services.hec_massal.terapkan` | component, date_from, date_to, reason, amount, department, termasuk_anak, employee_group | terdeteksi |
| `hris.hris_payroll.services.payroll_slip.hitung_ulang_slip` | name | terdeteksi |
| `hris.hris_payroll.services.payroll_slip.buat_slip` | periode, cakupan, employee, department, employee_group | terdeteksi |
| `hris.hris_payroll.services.payroll_slip.get_status` | run_id | terdeteksi |
| `hris.hris_payroll.services.payroll_summary.ambil_data` | mode, tanggal, periode, company, department, employee_group, employee, pay_type, tampilkan_nonaktif, termasuk_resign, halaman, ukuran, semua, tampilkan_tanpa_gaji | terdeteksi |
| `hris.hris_payroll.services.pengecualian.simpan_pengecualian` | employee, component, aksi, date_from, date_to, reason, amount | terdeteksi |
