"""Menulis Department karyawan dari Device Tool ke HRIS Employee.

Hanya jalan bila site_config `hris_employee_department_write` bernilai 1 (bawaan: mati).
Hanya mengubah field department. Tidak membuat karyawan, tidak mengosongkan department.
"""
import json

import frappe
from frappe.utils import cint, strip_html_tags

from hris.hris_attendance.services.agent_auth import verify_agent_request

DT = "HRIS Employee"
BATAS = 200


def _proses(p, uji, oleh):
    dokumen = (p.get("dokumen") or "").strip()
    id_finger = (p.get("id_finger") or "").strip()
    baru = (p.get("department") or "").strip()
    lama = (p.get("lama") or "").strip()  # nilai HRIS yang dilihat Device Tool

    if not dokumen or not frappe.db.exists(DT, dokumen):
        return "ditolak", "Karyawan tidak ada di HRIS.", ""
    doc = frappe.get_doc(DT, dokumen)
    sekarang = doc.department or ""

    if doc.status != "Aktif":
        return "ditolak", "Karyawan tidak berstatus Aktif.", sekarang
    if not id_finger or (doc.attendance_device_id or "") != id_finger:
        return "ditolak", "ID Finger tidak cocok. Tarik ulang data karyawan.", sekarang
    if not baru:
        return "ditolak", "Department kosong tidak boleh dikirim.", sekarang
    dept = frappe.db.get_value("HRIS Department", baru, ["company", "is_active"], as_dict=True)
    if not dept:
        return "ditolak", "Department tidak ada di HRIS.", sekarang
    if not dept.is_active:
        return "ditolak", "Department tidak aktif.", sekarang
    if dept.company != doc.company:
        return "ditolak", "Company department berbeda dengan company karyawan.", sekarang
    if sekarang == baru:
        return "sama", "Sudah sama.", sekarang
    if sekarang != lama:
        return "bentrok", "Department di HRIS sudah berubah. Cek ulang lalu pilih lagi.", sekarang
    if uji:
        return "akan_diubah", "Uji lolos.", sekarang

    doc.department = baru
    doc.save(ignore_permissions=True)
    doc.add_comment("Info", "Department diubah lewat Device Tool oleh {0}: {1} menjadi {2}.".format(
        oleh or "?", lama or "(kosong)", baru))
    pesan = "Diubah."
    if frappe.db.get_value(DT, dokumen, "sync_status") == "Gagal":
        pesan = "Diubah di HRIS, tetapi sinkron ke Employee ERPNext gagal."
    return "diubah", pesan, baru


def terapkan(perubahan, uji=True, oleh=""):
    """Logika inti tanpa autentikasi (dipakai uji)."""
    if isinstance(perubahan, str):
        perubahan = json.loads(perubahan or "[]")
    if not isinstance(perubahan, list) or len(perubahan) > BATAS:
        frappe.throw("Parameter perubahan harus daftar, maksimal {0} baris.".format(BATAS))
    hasil = []
    for i, p in enumerate(perubahan):
        titik = "dept_karyawan_{0}".format(i)
        frappe.db.savepoint(titik)
        try:
            status, pesan, sekarang = _proses(p, uji, oleh)
        except Exception as e:
            frappe.db.rollback(save_point=titik)
            status, pesan, sekarang = "gagal", strip_html_tags(str(e))[:300], ""
        hasil.append({"dokumen": p.get("dokumen"), "status": status, "pesan": pesan, "sekarang": sekarang})
    return {"uji": bool(uji), "hasil": hasil}


@frappe.whitelist(allow_guest=True, methods=["POST"])
def simpan_department_karyawan(perubahan=None, uji=1, oleh=""):
    verify_agent_request()
    if not frappe.conf.get("hris_employee_department_write"):
        frappe.throw(
            "Penulisan department karyawan belum diaktifkan di server (hris_employee_department_write).",
            frappe.PermissionError,
        )
    uji = bool(cint(uji))
    if not uji:
        frappe.set_user("Administrator")
    return terapkan(perubahan or [], uji=uji, oleh=oleh or "")
