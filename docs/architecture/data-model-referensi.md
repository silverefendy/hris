# Referensi Data Model (dibuat dari JSON DocType, 27 Desember 2026)

## HRIS Attendance Settings (single)
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `annual_leave_quota` | Int |  |  |
| `agent_enabled` | Check |  |  |
| `agent_token_prefix` | Data |  |  |
| `agent_token_hash` | Data |  |  |
| `token_generated_on` | Datetime |  |  |
| `token_generated_by` | Link | User |  |
| `allowed_ips` | Small Text |  |  |

## HRIS Collective Leave
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `title` | Data |  | ya |
| `from_date` | Date |  | ya |
| `to_date` | Date |  | ya |
| `days` | Int |  | ya |
| `year` | Int |  |  |
| `exclude_companies` | Table MultiSelect | HRIS Collective Leave Company |  |
| `exclude_departments` | Table MultiSelect | HRIS Collective Leave Department |  |
| `affected_count` | Int |  |  |
| `note` | Small Text |  |  |
| `amended_from` | Link | HRIS Collective Leave |  |

## HRIS Collective Leave Company (child table)
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `company` | Link | Company | ya |

## HRIS Collective Leave Department (child table)
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `department` | Link | HRIS Department | ya |

## HRIS Device
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `company` | Link | Company | ya |
| `device_name` | Data |  | ya |
| `device_code` | Data |  |  |
| `location` | Data |  |  |
| `device_type` | Select | ZKTeco, Solution | ya |
| `serial_number` | Data |  | ya |
| `is_active` | Check |  |  |
| `connection_mode` | Select | , Pull (IP), Push (ADMS) |  |
| `ip_address` | Data |  |  |
| `port` | Int |  |  |
| `device_model` | Data |  |  |
| `firmware_version` | Data |  |  |
| `use_agent` | Check |  |  |
| `use_pull` | Check |  |  |
| `last_agent_at` | Datetime |  |  |
| `last_pull_at` | Datetime |  |  |
| `comm_key` | Password |  |  |

## HRIS Device User
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `user_key` | Data |  | ya |
| `device` | Link | HRIS Device | ya |
| `device_user_id` | Data |  | ya |
| `user_name_on_device` | Data |  |  |
| `privilege` | Int |  |  |
| `enabled_on_device` | Check |  |  |
| `snapshot_at` | Datetime |  | ya |
| `in_last_snapshot` | Check |  |  |
| `finger_count` | Int |  |  |

## HRIS Employee Group
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `group_name` | Data |  | ya |
| `company` | Link | Company | ya |
| `department` | Link | HRIS Department |  |
| `is_active` | Check |  |  |
| `schedule_type` | Select | Jadwal Mingguan, Rotasi |  |
| `rotation` | Link | HRIS Shift Rotation |  |
| `rotation_start_date` | Date |  |  |
| `weekly_schedule` | Table | HRIS Employee Group Day |  |
| `components` | Table | HRIS Employee Group Component |  |

## HRIS Employee Group Component (child table)
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `component` | Link | HRIS Pay Component | ya |
| `status` | Select | Berlaku, Tidak Berlaku | ya |
| `amount` | Currency |  |  |

## HRIS Employee Group Day (child table)
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `day_from` | Select | Senin, Selasa, Rabu, Kamis, Jumat, Sabtu, Minggu | ya |
| `day_to` | Select | , Senin, Selasa, Rabu, Kamis, Jumat, Sabtu, Minggu |  |
| `shift` | Link | HRIS Shift |  |
| `is_required` | Check |  |  |

## HRIS Hapus WH Log
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `status` | Select | Antre, Berjalan, Selesai, Gagal |  |
| `requested_by` | Link | User |  |
| `started_at` | Datetime |  |  |
| `finished_at` | Datetime |  |  |
| `date_from` | Date |  |  |
| `date_to` | Date |  |  |
| `karyawan_filter` | Small Text |  |  |
| `status_filter` | Small Text |  |  |
| `tanpa_gaji` | Check |  |  |
| `total_cocok` | Int |  |  |
| `jumlah_dihapus` | Int |  |  |
| `peringatan_dikonfirmasi` | Small Text |  |  |
| `pesan_error` | Small Text |  |  |

## HRIS Holiday
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `holiday_date` | Date |  | ya |
| `holiday_name` | Data |  | ya |
| `holiday_type` | Select | Nasional, Cuti Bersama, Khusus Perusahaan | ya |
| `applies_to_all_companies` | Check |  |  |
| `company` | Link | Company |  |

## HRIS Leave Balance
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `employee` | Link | HRIS Employee | ya |
| `employee_name` | Data |  |  |
| `year` | Int |  | ya |
| `note` | Small Text |  |  |
| `allocated` | Int |  | ya |
| `used` | Int |  |  |
| `held` | Int |  |  |
| `remaining` | Int |  |  |
| `details` | Table | HRIS Leave Balance Item |  |

## HRIS Leave Balance Item (child table)
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `source_type` | Data |  |  |
| `source` | Data |  |  |
| `from_date` | Date |  |  |
| `to_date` | Date |  |  |
| `days` | Int |  |  |
| `status` | Data |  |  |
| `note` | Data |  |  |

## HRIS Leave Request
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `employee` | Link | HRIS Employee | ya |
| `employee_name` | Data |  |  |
| `leave_type` | Link | HRIS Leave Type | ya |
| `absence_class` | Data |  |  |
| `from_date` | Date |  | ya |
| `to_date` | Date |  | ya |
| `total_days` | Int |  |  |
| `annual_balance_before` | Int |  |  |
| `annual_balance_after` | Int |  |  |
| `status` | Select | Diajukan, Ditolak, Disetujui, Dibatalkan |  |
| `reason` | Small Text |  | ya |
| `supervisor_instruction` | Check |  |  |
| `annual_quota_exhausted` | Check |  |  |
| `doctor_letter` | Attach |  |  |
| `doctor_photo` | Attach Image |  |  |
| `hrd_note` | Small Text |  |  |
| `approved_by` | Link | User |  |
| `apply_log` | Small Text |  |  |
| `restore_data` | Long Text |  |  |
| `amended_from` | Link | HRIS Leave Request |  |

## HRIS Leave Type
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `leave_type_name` | Data |  | ya |
| `absence_class` | Select | Cuti, Sakit, Izin | ya |
| `is_active` | Check |  |  |
| `requires_doctor_letter` | Check |  |  |
| `requires_doctor_photo` | Check |  |  |
| `uses_annual_quota` | Check |  |  |
| `description` | Small Text |  |  |

## HRIS Pull Run
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `jenis` | Select | Tarik, Hapus Raw Log, Kirim Agen | ya |
| `kode` | Data |  |  |
| `device` | Link | HRIS Device | ya |
| `company` | Link | Company | ya |
| `status` | Select | Antre, Berjalan, Selesai, Gagal |  |
| `started_at` | Datetime |  |  |
| `finished_at` | Datetime |  |  |
| `requested_by` | Link | User |  |
| `mode` | Select | , Otomatis, Rentang Tanggal |  |
| `date_from` | Date |  |  |
| `date_to` | Date |  |  |
| `punch_dalam_rentang` | Int |  |  |
| `baru` | Int |  |  |
| `sudah_ada` | Int |  |  |
| `gagal` | Int |  |  |
| `last_pull_at_diperbarui` | Check |  |  |
| `jumlah_dihapus` | Int |  |  |
| `pesan_error` | Small Text |  |  |

## HRIS Raw Log
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `company` | Link | Company | ya |
| `device` | Link | HRIS Device | ya |
| `device_user_id` | Data |  | ya |
| `punch_time` | Datetime |  | ya |
| `verify_mode` | Data |  |  |
| `punch_status_raw` | Data |  |  |
| `source` | Select | , Agen Windows, Pull pyzk, Impor File |  |
| `employee` | Link | Employee |  |
| `employee_name` | Data |  |  |
| `employee_number` | Data |  |  |
| `punch_role` | Select | , Masuk, Pulang, Diabaikan Otomatis |  |
| `review_status` | Select | Menunggu, Tidak Cocok, Disetujui, Ditolak, Terkirim |  |
| `reviewed_by` | Link | User |  |
| `reviewed_on` | Datetime |  |  |
| `review_note` | Small Text |  |  |
| `change_reason` | Small Text |  |  |
| `raw_payload` | Long Text |  |  |
| `punch_key` | Data |  |  |

## HRIS Shift
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `shift_name` | Data |  | ya |
| `company` | Link | Company | ya |
| `is_active` | Check |  |  |
| `start_time` | Time |  | ya |
| `end_time` | Time |  | ya |
| `crosses_midnight` | Check |  |  |
| `duration_minutes` | Int |  |  |
| `late_tolerance_min` | Int |  |  |
| `early_leave_tolerance_min` | Int |  |  |
| `window_before_min` | Int |  |  |
| `late_limit_min` | Int |  |  |
| `window_after_min` | Int |  |  |
| `min_out_after_in_min` | Int |  |  |
| `overtime_min_minutes` | Int |  |  |
| `break_minutes` | Int |  |  |
| `deduction_block_min` | Int |  |  |
| `deduction_hours_per_block` | Float |  |  |

## HRIS Shift Assignment
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `employee` | Link | Employee | ya |
| `employee_name` | Data |  |  |
| `company` | Link | Company |  |
| `is_active` | Check |  |  |
| `from_date` | Date |  | ya |
| `to_date` | Date |  | ya |
| `shift` | Link | HRIS Shift | ya |
| `reason` | Small Text |  | ya |
| `borrowed_for_group` | Link | HRIS Employee Group |  |
| `borrowed_for_department` | Link | HRIS Department |  |

## HRIS Shift Rotation
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `rotation_name` | Data |  | ya |
| `company` | Link | Company | ya |
| `is_active` | Check |  |  |
| `cycle_days` | Int |  |  |
| `description` | Small Text |  |  |
| `pattern` | Table | HRIS Shift Rotation Day | ya |

## HRIS Shift Rotation Day (child table)
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `day_number` | Int |  |  |
| `is_off` | Check |  |  |
| `shift` | Link | HRIS Shift |  |

## HRIS Working Hour
Module: HRIS Attendance

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `employee` | Link | Employee | ya |
| `employee_name` | Data |  |  |
| `company` | Link | Company | ya |
| `work_date` | Date |  | ya |
| `schedule_source` | Select | , Shift Assignment, Rotasi, Jadwal Mingguan, Tidak Terjadwal |  |
| `shift` | Link | HRIS Shift |  |
| `is_holiday` | Check |  |  |
| `unique_key` | Data |  |  |
| `employee_group` | Link | HRIS Employee Group |  |
| `department` | Link | HRIS Department |  |
| `rule_department` | Link | HRIS Department |  |
| `borrowed_for_group` | Link | HRIS Employee Group |  |
| `check_in` | Datetime |  |  |
| `check_out` | Datetime |  |  |
| `check_in_log` | Link | HRIS Raw Log |  |
| `check_out_log` | Link | HRIS Raw Log |  |
| `punch_count` | Int |  |  |
| `status` | Select | , Hadir, Tidak Lengkap, Tidak Hadir, Libur, Tidak Terjadwal |  |
| `late_minutes` | Int |  |  |
| `early_leave_minutes` | Int |  |  |
| `scheduled_hours` | Float |  |  |
| `effective_hours` | Float |  |  |
| `overtime_minutes` | Int |  |  |
| `late_deduction_hours` | Float |  |  |
| `early_leave_deduction_hours` | Float |  |  |
| `has_overtime` | Check |  |  |
| `overtime_type` | Select | , Hari Kerja, Hari Libur |  |
| `holiday_ot_recorded_minutes` | Int |  |  |
| `holiday_ot_approved_minutes` | Int |  |  |
| `holiday_ot_status` | Select | , Menunggu, Disetujui, Ditolak |  |
| `holiday_ot_note` | Small Text |  |  |
| `needs_review` | Check |  |  |
| `review_status` | Select | Tidak Perlu, Menunggu, Sudah Ditinjau |  |
| `review_reason` | Small Text |  |  |
| `review_note` | Small Text |  |  |
| `reviewed_by` | Link | User |  |
| `reviewed_on` | Datetime |  |  |
| `incomplete_outcome` | Select | , Dihitung Hadir, Dihitung Tidak Hadir |  |
| `manual_check_in` | Datetime |  |  |
| `manual_check_out` | Datetime |  |  |
| `absence_class` | Select | , Mangkir, Cuti, Sakit, Izin, Lainnya |  |
| `has_doctor_note` | Check |  |  |
| `has_doctor_photo` | Check |  |  |
| `has_supervisor_instruction` | Check |  |  |
| `annual_leave_exhausted` | Check |  |  |
| `absence_deducted` | Check |  |  |
| `absence_note` | Small Text |  |  |
| `classified_by` | Link | User |  |
| `classified_on` | Datetime |  |  |
| `adjustment_hours` | Float |  |  |
| `adjustment_reason` | Small Text |  |  |
| `final_effective_hours` | Float |  |  |
| `shift_start` | Time |  |  |
| `shift_end` | Time |  |  |
| `crosses_midnight` | Check |  |  |
| `break_minutes` | Int |  |  |
| `scheduled_minutes` | Int |  |  |
| `late_tolerance_min` | Int |  |  |
| `early_leave_tolerance_min` | Int |  |  |
| `window_before_min` | Int |  |  |
| `late_limit_min` | Int |  |  |
| `window_after_min` | Int |  |  |
| `min_out_after_in_min` | Int |  |  |
| `overtime_min_minutes` | Int |  |  |
| `deduction_block_min` | Int |  |  |
| `deduction_hours_per_block` | Float |  |  |
| `calculated_on` | Datetime |  |  |
| `calculated_by` | Link | User |  |

## HRIS Department
Module: HRIS Employee Data

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `department_name` | Data |  | ya |
| `company` | Link | Company |  |
| `parent_department` | Link | HRIS Department |  |
| `is_group` | Check |  |  |
| `is_active` | Check |  |  |
| `erpnext_department` | Link | Department |  |
| `sync_status` | Select | Belum Disinkron, Berhasil, Gagal |  |
| `last_sync` | Datetime |  |  |
| `sync_error` | Small Text |  |  |
| `lft` | Int |  |  |
| `rgt` | Int |  |  |
| `old_parent` | Data |  |  |

## HRIS Department Rule
Module: HRIS Employee Data

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `department` | Link | HRIS Department | ya |
| `effective_from` | Date |  | ya |
| `is_active` | Check |  |  |
| `overtime_multiplier` | Float |  |  |
| `holiday_overtime_multiplier` | Float |  |  |
| `components` | Table | HRIS Department Rule Component |  |

## HRIS Department Rule Component (child table)
Module: HRIS Employee Data

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `component` | Link | HRIS Pay Component | ya |
| `status` | Select | Ikut Induk, Berlaku, Tidak Berlaku | ya |
| `amount` | Currency |  |  |

## HRIS Employee
Module: HRIS Employee Data

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `attendance_device_id` | Data |  |  |
| `employee_number` | Data |  |  |
| `card_number` | Data |  |  |
| `fingerprint_method` | Select | , Jari, Wajah, Kartu, Lainnya |  |
| `legacy_payroll_code` | Data |  |  |
| `company` | Link | Company | ya |
| `branch` | Link | Branch |  |
| `department` | Link | HRIS Department |  |
| `employee_group` | Link | HRIS Employee Group |  |
| `job_title` | Data |  |  |
| `rule_follow` | Select | Department, Grup |  |
| `date_of_joining` | Date |  | ya |
| `probation_passed_date` | Date |  |  |
| `contract_end_date` | Date |  |  |
| `status` | Select | Aktif, Resign | ya |
| `resign_date` | Date |  |  |
| `resign_reason` | Small Text |  |  |
| `user` | Link | User |  |
| `employee_name` | Data |  | ya |
| `academic_title` | Data |  |  |
| `birth_place` | Data |  |  |
| `birth_date` | Date |  | ya |
| `gender` | Select | , Laki-laki, Perempuan, Tidak Disebutkan | ya |
| `religion` | Select | , Islam, Kristen, Katolik, Hindu, Buddha, Konghucu, Lainnya |  |
| `nationality` | Data |  |  |
| `marital_status` | Select | , Belum Menikah, Menikah, Cerai Hidup, Cerai Mati |  |
| `blood_type` | Select | , A, B, AB, O |  |
| `education` | Data |  |  |
| `image` | Attach Image |  |  |
| `phone` | Data | Phone |  |
| `office_phone` | Data |  |  |
| `email` | Data | Email |  |
| `address` | Small Text |  |  |
| `postal_code` | Data |  |  |
| `ktp_number` | Data |  |  |
| `npwp` | Data |  |  |
| `bpjs_tk_no` | Data |  |  |
| `bpjs_kes_no` | Data |  |  |
| `bank_name` | Data |  |  |
| `bank_account_holder` | Data |  |  |
| `bank_account_number` | Data |  |  |
| `bpjs_kes_enrolled` | Check |  |  |
| `bpjs_tk_enrolled` | Check |  |  |
| `pph21_enrolled` | Check |  |  |
| `ptkp_status` | Select | , TK/0, TK/1, TK/2, TK/3, K/0, K/1, K/2, K/3 |  |
| `bpjs_jht_enrolled` | Check |  |  |
| `bpjs_jp_enrolled` | Check |  |  |
| `bpjs_jkk_enrolled` | Check |  |  |
| `bpjs_jkm_enrolled` | Check |  |  |
| `bpjs_jkk_risk_class` | Data |  |  |
| `bpjs_wage_basis` | Select | Gaji Final, Gaji Penuh |  |
| `bpjs_kes_amount` | Currency |  |  |
| `bpjs_tk_amount` | Currency |  |  |
| `bpjs_jht_amount` | Currency |  |  |
| `bpjs_jp_amount` | Currency |  |  |
| `bpjs_jkk_amount` | Currency |  |  |
| `bpjs_jkm_amount` | Currency |  |  |
| `data_status` | Select | , Lengkap, Perlu Dilengkapi |  |
| `data_note` | Small Text |  |  |
| `erpnext_employee` | Link | Employee |  |
| `sync_status` | Select | , Belum Disinkron, Berhasil, Gagal |  |
| `last_sync` | Datetime |  |  |
| `sync_error` | Small Text |  |  |

## HRIS BPJS Rate
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `company` | Link | Company | ya |
| `program` | Select | BPJS Kesehatan, JHT, JP, JKK, JKM | ya |
| `risk_class` | Data |  |  |
| `effective_from` | Date |  | ya |
| `is_active` | Check |  |  |
| `employee_rate` | Percent |  |  |
| `company_rate` | Percent |  |  |
| `wage_cap` | Currency |  |  |
| `notes` | Small Text |  |  |
| `unique_key` | Data |  |  |

## HRIS Component Assignment
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `scope_type` | Select | Department, Grup | ya |
| `department` | Link | HRIS Department |  |
| `include_children` | Check |  |  |
| `employee_group` | Link | HRIS Employee Group |  |
| `company` | Link | Company |  |
| `component` | Link | HRIS Pay Component | ya |
| `status` | Select | Berlaku, Tidak Berlaku | ya |
| `amount` | Currency |  |  |
| `is_active` | Check |  |  |
| `date_from` | Date |  | ya |
| `date_to` | Date |  | ya |
| `reason` | Small Text |  | ya |

## HRIS Daily Incentive Rule (single)
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `pay_on_cuti` | Check |  |  |
| `pay_on_izin` | Check |  |  |
| `pay_on_sakit` | Check |  |  |
| `pay_on_mangkir` | Check |  |  |
| `pay_on_telat` | Check |  |  |
| `pay_on_pulang_cepat` | Check |  |  |

## HRIS Employee Component
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `employee` | Link | HRIS Employee | ya |
| `employee_name` | Data |  |  |
| `company` | Link | Company | ya |
| `department` | Data |  |  |
| `employee_group` | Data |  |  |
| `component` | Link | HRIS Pay Component | ya |
| `status` | Select | Berlaku, Tidak Berlaku | ya |
| `amount` | Currency |  |  |
| `is_active` | Check |  |  |
| `pay_type` | Select | , Bulanan, Harian |  |
| `date_from` | Date |  | ya |
| `date_to` | Date |  | ya |
| `reason` | Small Text |  | ya |

## HRIS Employee Pay
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `employee` | Link | HRIS Employee | ya |
| `employee_name` | Data |  |  |
| `company` | Link | Company | ya |
| `pay_type` | Select | Bulanan, Harian | ya |
| `amount` | Currency |  | ya |
| `incentive_amount` | Currency |  |  |
| `payroll_schedule` | Link | HRIS Payroll Schedule | ya |
| `effective_from` | Date |  | ya |
| `effective_to` | Date |  |  |
| `change_reason` | Small Text |  |  |

## HRIS Pay Component
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `component_code` | Data |  | ya |
| `component_name` | Data |  | ya |
| `component_type` | Select | Pendapatan, Potongan | ya |
| `is_active` | Check |  |  |
| `is_taxable` | Check |  |  |
| `in_bpjs_base` | Check |  |  |
| `payment_basis` | Select | Per Slip, Per Bulan, Per Hari Hadir | ya |
| `monthly_timing` | Select | Slip Pertama, Slip Terakhir |  |
| `notes` | Small Text |  |  |
| `pay_on_cuti` | Check |  |  |
| `pay_on_izin` | Check |  |  |
| `pay_on_sakit` | Check |  |  |
| `pay_on_mangkir` | Check |  |  |
| `pay_on_telat` | Check |  |  |
| `pay_on_pulang_cepat` | Check |  |  |

## HRIS Payroll Period
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `payroll_schedule` | Link | HRIS Payroll Schedule | ya |
| `reference_date` | Date |  | ya |
| `company` | Link | Company |  |
| `status` | Select | Draft, Ditinjau, Final |  |
| `pay_date` | Date |  |  |
| `period_start` | Date |  |  |
| `period_end` | Date |  |  |
| `reviewed_by` | Link | User |  |
| `reviewed_on` | Datetime |  |  |
| `reopen_reason` | Small Text |  |  |
| `finalized_by` | Link | User |  |
| `finalized_on` | Datetime |  |  |
| `unique_key` | Data |  |  |

## HRIS Payroll Schedule
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `schedule_name` | Data |  | ya |
| `company` | Link | Company | ya |
| `schedule_type` | Select | Bulanan, Mingguan, Harian, Tanggal Tetap | ya |
| `is_active` | Check |  |  |
| `pay_date_offset_days` | Int |  |  |
| `sunday_rule` | Select | Maju ke Senin, Tetap |  |
| `description` | Small Text |  |  |
| `cut_off_day` | Int |  |  |
| `week_start_day` | Select | , Senin, Selasa, Rabu, Kamis, Jumat, Sabtu, Minggu |  |
| `period_days` | Int |  |  |
| `anchor_date` | Date |  |  |
| `cut_off_dates` | Table | HRIS Payroll Schedule Cutoff |  |

## HRIS Payroll Schedule Cutoff (child table)
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `day_of_month` | Int |  | ya |

## HRIS Payroll Slip
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `payroll_period` | Link | HRIS Payroll Period | ya |
| `employee` | Link | HRIS Employee | ya |
| `employee_name` | Data |  |  |
| `erpnext_employee` | Link | Employee |  |
| `company` | Link | Company |  |
| `status` | Select | Draft, Ditinjau, Final |  |
| `payroll_schedule` | Link | HRIS Payroll Schedule |  |
| `period_start` | Date |  |  |
| `period_end` | Date |  |  |
| `pay_date` | Date |  |  |
| `pay_type` | Select | Bulanan, Harian |  |
| `base_amount` | Currency |  |  |
| `hourly_rate` | Currency |  |  |
| `overtime_multiplier` | Float |  |  |
| `employee_pay` | Link | HRIS Employee Pay |  |
| `employee_group` | Link | HRIS Employee Group |  |
| `department` | Link | HRIS Department |  |
| `working_days` | Int |  |  |
| `present_days` | Int |  |  |
| `absent_days` | Int |  |  |
| `absent_deducted_days` | Int |  |  |
| `incomplete_days` | Int |  |  |
| `unclassified_absent_days` | Int |  |  |
| `scheduled_hours_total` | Float |  |  |
| `late_deduction_hours` | Float |  |  |
| `early_deduction_hours` | Float |  |  |
| `overtime_hours` | Float |  |  |
| `components` | Table | HRIS Payroll Slip Item |  |
| `bpjs_items` | Table | HRIS Payroll Slip BPJS |  |
| `total_earning` | Currency |  |  |
| `total_deduction` | Currency |  |  |
| `net_pay` | Currency |  |  |
| `calc_notes` | Small Text |  |  |
| `calculated_on` | Datetime |  |  |
| `calculated_by` | Link | User |  |
| `unique_key` | Data |  |  |

## HRIS Payroll Slip BPJS (child table)
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `program` | Data |  |  |
| `employee_amount` | Currency |  |  |
| `basis` | Small Text |  |  |
| `risk_class` | Data |  |  |
| `base_amount` | Currency |  |  |
| `wage_cap` | Currency |  |  |
| `capped_base` | Currency |  |  |
| `employee_rate` | Percent |  |  |
| `company_rate` | Percent |  |  |
| `company_amount` | Currency |  |  |
| `rate_ref` | Link | HRIS BPJS Rate |  |

## HRIS Payroll Slip Item (child table)
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `component` | Data |  | ya |
| `component_type` | Select | Pendapatan, Potongan | ya |
| `amount` | Currency |  | ya |
| `source` | Select | Otomatis, Manual |  |
| `basis` | Small Text |  |  |
| `reason` | Small Text |  |  |
| `taxable` | Check |  |  |

## HRIS PPh21 Exempt Item (child table)
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `component_name` | Data |  | ya |

## HRIS PPh21 Pasal17 Rate
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `effective_from` | Date |  | ya |
| `enabled` | Check |  |  |
| `bruto_from` | Currency |  | ya |
| `open_ended` | Check |  |  |
| `bruto_to` | Currency |  |  |
| `rate_percent` | Float |  | ya |

## HRIS PPh21 PTKP Map (child table)
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `ptkp_status` | Data |  | ya |
| `ter_category` | Data |  | ya |
| `ptkp_amount` | Currency |  |  |

## HRIS PPh21 Settings (single)
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `enabled` | Check |  |  |
| `ptkp_map` | Table | HRIS PPh21 PTKP Map |  |
| `no_npwp_multiplier` | Float |  | ya |
| `nik_as_npwp` | Check |  |  |
| `tunjangan_ikut_pajak` | Check |  |  |
| `rounding` | Select | Ke Bawah, Terdekat |  |
| `exempt_components` | Table | HRIS PPh21 Exempt Item |  |
| `biaya_jabatan_persen` | Float |  |  |
| `biaya_jabatan_maks_tahun` | Currency |  |  |

## HRIS PPh21 TER Rate
Module: HRIS Payroll

| Field | Tipe | Opsi | Wajib |
|---|---|---|---|
| `ter_category` | Data |  | ya |
| `effective_from` | Date |  | ya |
| `enabled` | Check |  |  |
| `bruto_from` | Currency |  | ya |
| `open_ended` | Check |  |  |
| `bruto_to` | Currency |  |  |
| `rate_percent` | Float |  | ya |
