"""Cuti bersama Lebaran (tahap 2): tanggal yang memakai jatah dan penerapannya ke Working Hour.

Hanya aktif bila saklar cuti bertahap menyala. Potong gaji memakai aturan yang sudah ada:
Working Hour berklasifikasi Cuti dengan "Cuti Tahunan Habis" akan dipotong.
"""
import frappe
from frappe import _
from frappe.utils import add_days, getdate

from hris.hris_attendance.services import saldo_cuti

TANDA = "Cuti Bersama "
WH = "HRIS Working Hour"
BATAS_LANGSUNG = 200


def _hari_kerja(erp, hari):
    """Hari wajib kerja menurut jadwal (hari libur tidak termasuk)."""
    try:
        from hris.hris_attendance.services.shift_schedule import get_schedule_for_date

        s = get_schedule_for_date(erp, hari)
        return bool(s.get("works") and s.get("is_required", 1))
    except Exception:  # noqa: BLE001 - tanpa jadwal: dihitung hari kalender
        return True


def tanggal_jadwal(dari, sampai, hari, erp):
    """Hari kerja pertama dalam rentang, paling banyak `hari` buah."""
    hasil, d = [], getdate(dari)
    while d <= getdate(sampai) and len(hasil) < int(hari):
        if not erp or _hari_kerja(erp, d):
            hasil.append(d)
        d = add_days(d, 1)
    return hasil


def tanggal_dipakai(cl, erp):
    """Satu tanggal per hari jatah yang terpakai. Hari yang karyawannya masuk tidak dihitung.

    Bila hari kerja dalam rentang lebih sedikit daripada "Hari diambil", sisanya
    tetap mengurangi jatah pada tanggal terakhir (tidak ada potongan gaji untuk itu).
    """
    jadwal = tanggal_jadwal(cl.from_date, cl.to_date, cl.days, erp)
    lebih = [getdate(cl.to_date)] * (int(cl.days) - len(jadwal))
    masuk = set()
    if erp:
        for w in frappe.get_all(WH, filters={"employee": erp, "work_date": ["between", [cl.from_date, cl.to_date]]},
                                fields=["work_date", "status", "punch_count"]):
            if (w.punch_count or 0) > 0 or w.status in ("Hadir", "Tidak Lengkap"):
                masuk.add(getdate(w.work_date))
    return [d for d in jadwal if d not in masuk] + lebih


def cari(erp, hari):
    """_dict(cl, employee) bila `hari` adalah hari cuti bersama karyawan ini, selain itu None."""
    hari = getdate(hari)
    if not saldo_cuti.aturan(hari.year):
        return None
    emp = frappe.db.get_value("HRIS Employee", {"erpnext_employee": erp}, "name")
    if not emp:
        return None
    for nama in frappe.get_all("HRIS Collective Leave", pluck="name",
                               filters={"docstatus": 1, "from_date": ["<=", hari], "to_date": [">=", hari]}):
        cl = frappe.get_doc("HRIS Collective Leave", nama)
        if saldo_cuti.kena(cl, saldo_cuti._emp(emp)) and hari in tanggal_jadwal(cl.from_date, cl.to_date,
                                                                               cl.days, erp):
            return frappe._dict(cl=cl.name, employee=emp)
    return None


def _habis(emp, hari):
    # Tanpa tanggal gabung tidak ditandai habis; laporan Saldo Cuti menampilkan catatannya.
    if not saldo_cuti.tanggal_gabung(emp):
        return 0
    return saldo_cuti.habis(emp, hari)


def isi(wh):
    """Dipanggil dari before_validate Working Hour yang Tidak Hadir tanpa tap dan belum diklasifikasi."""
    x = cari(wh.employee, wh.work_date)
    if not x:
        return
    wh.absence_class = "Cuti"
    wh.annual_leave_exhausted = _habis(x.employee, wh.work_date)
    wh.absence_note = TANDA + x.cl


def _simpan(nama):
    wh = frappe.get_doc(WH, nama)
    # Penerapan oleh sistem; periode Final sudah disaring sebelumnya.
    wh.flags.from_calculation = True
    return wh


def terapkan(nama_cl):
    """Terapkan (atau hitung ulang) satu Cuti Bersama pada Working Hour yang sudah ada."""
    from hris.hris_payroll.services.period_lock import is_locked

    cl = frappe.get_doc("HRIS Collective Leave", nama_cl)
    if cl.docstatus != 1 or not saldo_cuti.aturan(getdate(cl.from_date).year):
        return 0
    tanda = TANDA + cl.name
    rows = frappe.get_all(
        WH, filters={"work_date": ["between", [cl.from_date, cl.to_date]], "status": "Tidak Hadir"},
        fields=["name", "employee", "work_date", "punch_count", "absence_class", "absence_note"],
        order_by="work_date asc")
    n = 0
    for w in rows:
        milik = w.absence_note == tanda
        if (w.punch_count or 0) > 0 or (w.absence_class and not milik) or is_locked(w.employee, w.work_date):
            continue
        x = cari(w.employee, w.work_date)
        if not x or x.cl != cl.name:
            continue
        wh = _simpan(w.name)
        if not milik:
            # before_validate (isi_dari_cuti) mengisi: Leave Request dulu, lalu cuti bersama.
            wh.save(ignore_permissions=True)
        else:
            wh.annual_leave_exhausted = _habis(x.employee, w.work_date)
            wh.save(ignore_permissions=True)
        n += 1
    return n


def batalkan(nama_cl):
    """Kosongkan klasifikasi Working Hour yang diisi Cuti Bersama ini."""
    from hris.hris_payroll.services.period_lock import is_locked

    n = 0
    for w in frappe.get_all(WH, filters={"absence_note": TANDA + nama_cl}, fields=["name", "employee", "work_date"]):
        if is_locked(w.employee, w.work_date):
            continue
        wh = _simpan(w.name)
        wh.absence_class = None
        wh.annual_leave_exhausted = 0
        wh.absence_note = None
        wh.classified_by = None
        wh.classified_on = None
        if wh.needs_review:
            wh.review_status = "Menunggu"
        wh.save(ignore_permissions=True)
        n += 1
    return n


def jalankan(nama_cl, aksi="terapkan"):
    """Langsung bila sedikit, di antrean bila banyak."""
    f = terapkan if aksi == "terapkan" else batalkan
    cl = frappe.db.get_value("HRIS Collective Leave", nama_cl, ["from_date", "to_date"], as_dict=True)
    banyak = frappe.db.count(WH, {"work_date": ["between", [cl.from_date, cl.to_date]], "status": "Tidak Hadir"})
    if banyak <= BATAS_LANGSUNG:
        return f(nama_cl)
    frappe.enqueue("hris.hris_attendance.services.cuti_lebaran.%s" % aksi, queue="long", timeout=3600,
                   enqueue_after_commit=True, nama_cl=nama_cl)
    return None


@frappe.whitelist()
def terapkan_ulang(nama_cl):
    frappe.get_doc("HRIS Collective Leave", nama_cl).check_permission("submit")
    return jalankan(nama_cl)
