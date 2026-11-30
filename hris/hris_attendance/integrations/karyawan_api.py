"""Endpoint baca-saja karyawan dan department untuk Device Tool.

Autentikasi: header X-HRIS-Token (sama dengan endpoint agen dan jadwal shift). Tidak menulis apa pun.
Data dibatasi: nomor dokumen, ID Finger, No Induk, nama, jabatan, department, grup. Tidak ada KTP, NPWP,
BPJS, rekening, tanggal lahir, alamat, atau gaji.
"""
import frappe

from hris.hris_attendance.services.agent_auth import verify_agent_request

KOLOM_KARYAWAN = ["dokumen", "id_finger", "no_induk", "nama", "jabatan", "department", "grup"]
KOLOM_DEPARTMENT = ["kode", "nama", "company", "induk", "is_group", "is_active"]


def bangun_karyawan():
    """Logika inti tanpa autentikasi (dipakai uji)."""
    rows = frappe.get_all(
        "HRIS Employee",
        filters={"status": "Aktif", "attendance_device_id": ["is", "set"]},
        fields=["name", "attendance_device_id", "employee_number", "employee_name", "job_title", "department", "employee_group"],
        order_by="name asc",
    )
    per_id = {}
    for r in rows:
        kode = (r.attendance_device_id or "").strip()
        if kode:
            per_id.setdefault(kode, []).append(r)
    ganda = sorted(k for k, v in per_id.items() if len(v) > 1)
    baris = []
    for kode in sorted(per_id, key=lambda k: (len(k), k)):
        if len(per_id[kode]) > 1:
            continue
        r = per_id[kode][0]
        baris.append([r.name, kode, r.employee_number or "", r.employee_name or "", r.job_title or "",
                      r.department or "", r.employee_group or ""])
    peringatan = []
    if ganda:
        peringatan.append("ID Finger ganda di karyawan Aktif (dilewati): " + ", ".join(ganda[:20]))
    return {"kolom": KOLOM_KARYAWAN, "baris": baris, "peringatan": peringatan}


def bangun_department():
    rows = frappe.get_all(
        "HRIS Department",
        fields=["name", "department_name", "company", "parent_department", "is_group", "is_active"],
        order_by="name asc",
    )
    baris = [[r.name, r.department_name or "", r.company or "", r.parent_department or "",
              int(r.is_group or 0), int(r.is_active or 0)] for r in rows]
    return {"kolom": KOLOM_DEPARTMENT, "baris": baris}


@frappe.whitelist(allow_guest=True, methods=["POST"])
def get_karyawan():
    verify_agent_request()
    return bangun_karyawan()


@frappe.whitelist(allow_guest=True, methods=["POST"])
def get_department():
    verify_agent_request()
    return bangun_department()
