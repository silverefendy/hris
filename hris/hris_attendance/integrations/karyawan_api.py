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


# ---------------------------------------------------------------------------------------------
# Penulisan department dari Device Tool (13 Des 2026).
# Hanya jalan bila site_config `hris_department_write` bernilai 1 (bawaan: mati).
# Boleh: membuat department baru (Company wajib, induk wajib berstatus Is Group) dan mengubah
# induk atau status aktif department yang ada. Nama dan Company tidak boleh diubah. Tidak ada hapus.
# ---------------------------------------------------------------------------------------------
BATAS_PERUBAHAN_DEPARTMENT = 100


def _daftar_perubahan(perubahan):
    import json

    if isinstance(perubahan, str):
        perubahan = json.loads(perubahan or "[]")
    if not isinstance(perubahan, list):
        frappe.throw("Parameter perubahan harus berupa daftar.")
    return perubahan


def _is_group_induk(nama, virtual):
    if nama in virtual:
        return virtual[nama]
    nilai = frappe.db.get_value("HRIS Department", nama, "is_group")
    return None if nilai is None else int(nilai or 0)


def _cek_induk(induk, virtual, kode=None):
    if not induk:
        frappe.throw("Induk wajib diisi.")
    grup = _is_group_induk(induk, virtual)
    if grup is None:
        frappe.throw("Induk {0} tidak ditemukan.".format(induk))
    if not grup:
        frappe.throw("Induk {0} bukan Department berstatus Is Group.".format(induk))
    if kode:
        if induk == kode:
            frappe.throw("Induk tidak boleh department itu sendiri.")
        diri = frappe.db.get_value("HRIS Department", kode, ["lft", "rgt"])
        ortu = frappe.db.get_value("HRIS Department", induk, ["lft", "rgt"])
        if diri and ortu and ortu[0] > diri[0] and ortu[1] < diri[1]:
            frappe.throw("Induk tidak boleh turunan dari department itu sendiri.")


def _nilai_aktif(p):
    nilai = p.get("is_active")
    if nilai in (None, ""):
        return 1
    return 1 if int(nilai) else 0


def _proses_baru(p, uji, oleh, virtual):
    nama = (p.get("nama") or "").strip()
    company = (p.get("company") or "").strip()
    induk = (p.get("induk") or "").strip()
    if not nama:
        frappe.throw("Nama department wajib diisi.")
    if not company or not frappe.db.exists("Company", company):
        frappe.throw("Company {0} tidak ditemukan.".format(company or "(kosong)"))
    _cek_induk(induk, virtual)
    singkatan = frappe.get_cached_value("Company", company, "abbr")
    nama_dok = "{0} - {1}".format(nama, singkatan)
    if nama_dok in virtual or frappe.db.exists("HRIS Department", nama_dok):
        frappe.throw("Department {0} sudah ada.".format(nama_dok))
    is_group = 1 if int(p.get("is_group") or 0) else 0
    if uji:
        virtual[nama_dok] = is_group
        return "Uji lolos: akan dibuat {0}.".format(nama_dok)
    doc = frappe.get_doc(
        {
            "doctype": "HRIS Department",
            "department_name": nama,
            "company": company,
            "parent_department": induk,
            "is_group": is_group,
            "is_active": _nilai_aktif(p),
        }
    )
    doc.insert(ignore_permissions=True)
    doc.add_comment("Info", "Dibuat lewat Device Tool oleh {0}.".format(oleh or "?"))
    return "Dibuat: {0}.".format(doc.name)


def _proses_ubah(p, uji, oleh):
    kode = (p.get("kode") or "").strip()
    if not kode or not frappe.db.exists("HRIS Department", kode):
        frappe.throw("Department {0} tidak ditemukan.".format(kode or "(kosong)"))
    doc = frappe.get_doc("HRIS Department", kode)
    for kunci, nilai_lama in (("nama", doc.department_name), ("company", doc.company)):
        nilai = p.get(kunci)
        if nilai not in (None, "") and str(nilai).strip() != (nilai_lama or ""):
            frappe.throw("{0} tidak boleh diubah dari Device Tool.".format(kunci.capitalize()))
    ubah = []
    if "induk" in p and (p.get("induk") or "").strip() != (doc.parent_department or ""):
        induk = (p.get("induk") or "").strip()
        _cek_induk(induk, {}, kode)
        doc.parent_department = induk
        ubah.append("induk")
    if p.get("is_active") not in (None, "") and int(p.get("is_active")) != int(doc.is_active or 0):
        doc.is_active = 1 if int(p.get("is_active")) else 0
        ubah.append("aktif")
    if not ubah:
        return "Tidak ada perubahan."
    if uji:
        return "Uji lolos: {0} akan diubah.".format(" dan ".join(ubah))
    doc.save(ignore_permissions=True)
    doc.add_comment("Info", "Diubah lewat Device Tool oleh {0}: {1}.".format(oleh or "?", ", ".join(ubah)))
    return "Diubah ({0}).".format(", ".join(ubah))


def _pesan_galat(e):
    from frappe.utils import strip_html_tags

    return strip_html_tags(str(e))[:300]


def terapkan_department(perubahan, uji=True, oleh=""):
    """Logika inti tanpa autentikasi (dipakai uji). uji=True: hanya memeriksa, tidak menulis."""
    perubahan = _daftar_perubahan(perubahan)
    if len(perubahan) > BATAS_PERUBAHAN_DEPARTMENT:
        frappe.throw("Maksimal {0} perubahan per permintaan.".format(BATAS_PERUBAHAN_DEPARTMENT))
    if not uji:
        frappe.set_user("Administrator")
    hasil = []
    virtual = {}
    for i, p in enumerate(perubahan, 1):
        aksi = (p.get("aksi") or "").strip()
        kode = (p.get("kode") or p.get("nama") or "").strip()
        titik = "dept_ubah_{0}".format(i)
        if not uji:
            frappe.db.savepoint(titik)
        try:
            if aksi == "baru":
                pesan = _proses_baru(p, uji, oleh, virtual)
            elif aksi == "ubah":
                pesan = _proses_ubah(p, uji, oleh)
            else:
                frappe.throw("Aksi tidak dikenal: {0}".format(aksi or "(kosong)"))
            hasil.append({"no": i, "aksi": aksi, "kode": kode, "ok": True, "pesan": pesan})
        except Exception as e:
            if not uji:
                frappe.db.rollback(save_point=titik)
            hasil.append({"no": i, "aksi": aksi, "kode": kode, "ok": False, "pesan": _pesan_galat(e)})
    ok = sum(1 for h in hasil if h["ok"])
    return {"uji": bool(uji), "hasil": hasil, "ringkas": {"ok": ok, "gagal": len(hasil) - ok}}


@frappe.whitelist(allow_guest=True, methods=["POST"])
def simpan_department(perubahan=None, uji=1, oleh=""):
    from frappe.utils import cint

    verify_agent_request()
    if not frappe.conf.get("hris_department_write"):
        frappe.throw(
            "Penulisan department dari Device Tool belum diaktifkan di server (site_config hris_department_write).",
            frappe.PermissionError,
        )
    return terapkan_department(perubahan or [], uji=bool(cint(uji)), oleh=oleh or "")