"""G3a: Lembur hari libur (Tercatat dari tap, Disetujui oleh HRD).

Berlaku untuk Working Hour berstatus Libur / Tidak Terjadwal atau is_holiday = 1.
Dipanggil sebagai doc_events HRIS Working Hour.before_validate.
"""
from datetime import datetime, timedelta

import frappe
from frappe import _
from frappe.utils import get_datetime, getdate

BLOK = 30
STATUS_LIBUR = ("Libur", "Tidak Terjadwal")


def menit_tercatat(waktu):
    """Fungsi murni: tap terakhir - tap pertama, dibulatkan ke bawah per BLOK menit."""
    if len(waktu) < 2:
        return 0
    menit = int((max(waktu) - min(waktu)).total_seconds() // 60)
    return (menit // BLOK) * BLOK


def berlaku(wh):
    return wh.status in STATUS_LIBUR or bool(wh.is_holiday)


def tap_hari(employee, day):
    from hris.hris_attendance.services.working_hour import _punch_filters

    d0 = datetime.combine(getdate(day), datetime.min.time())
    rows = frappe.get_all(
        "HRIS Raw Log",
        filters=_punch_filters(employee, d0, d0 + timedelta(days=1), False),
        fields=["punch_time"],
        order_by="punch_time asc",
    )
    return [get_datetime(r.punch_time) for r in rows]


def catat(wh, method=None):
    if not wh.employee or not wh.work_date:
        return
    if not berlaku(wh):
        if wh.holiday_ot_status == "Menunggu":
            wh.holiday_ot_status = ""
            wh.holiday_ot_recorded_minutes = 0
            wh.holiday_ot_approved_minutes = 0
        validasi(wh)
        return
    waktu = tap_hari(wh.employee, wh.work_date)
    wh.holiday_ot_recorded_minutes = menit_tercatat(waktu)
    if wh.holiday_ot_recorded_minutes > 0 and not wh.holiday_ot_status:
        wh.holiday_ot_status = "Menunggu"
    elif not wh.holiday_ot_recorded_minutes and wh.holiday_ot_status == "Menunggu":
        wh.holiday_ot_status = ""  # T2: Tercatat 0 tidak masuk daftar tinjauan
    validasi(wh)


def _cek_role(wh):
    from hris.hris_attendance.doctype.hris_working_hour.hris_working_hour import EDIT_ROLES

    if wh.flags.from_calculation:
        return
    berubah = wh.has_value_changed("holiday_ot_status") or wh.has_value_changed("holiday_ot_approved_minutes")
    if berubah and wh.holiday_ot_status in ("Disetujui", "Ditolak") and not (set(EDIT_ROLES) & set(frappe.get_roles())):
        frappe.throw(_("Hanya HRIS HR Admin, HRIS Manager, atau System Manager yang boleh menyetujui/menolak lembur libur."),
                     frappe.PermissionError)


def validasi(wh):
    _cek_role(wh)
    s = wh.holiday_ot_status
    catatan = (wh.holiday_ot_note or "").strip()
    if s == "Menunggu" or not s:
        wh.holiday_ot_approved_minutes = 0
    elif s == "Ditolak":
        if not catatan:
            frappe.throw(_("Catatan HRD wajib diisi bila lembur libur Ditolak."))
        wh.holiday_ot_approved_minutes = 0
    elif s == "Disetujui":
        a = int(wh.holiday_ot_approved_minutes or 0)
        if a <= 0:
            frappe.throw(_("Isi Lembur Libur Disetujui (menit) sebelum menandai Disetujui."))
        if a % BLOK:
            frappe.throw(_("Lembur Libur Disetujui harus kelipatan {0} menit.").format(BLOK))
        if a != int(wh.holiday_ot_recorded_minutes or 0) and not catatan:
            frappe.throw(_("Menit Disetujui berbeda dari Tercatat; isi Catatan HRD Lembur Libur."))


def isi_awal(dari, sampai, simpan=0):
    """Isi Tercatat/Menunggu untuk Working Hour lama tanpa menyimpan ulang dokumen.

    simpan=0: hanya menghitung (uji kering). simpan=1: menulis dan commit.
    """
    from hris.hris_payroll.services.period_lock import is_locked

    rows = frappe.db.sql(
        """select name, employee, work_date from `tabHRIS Working Hour`
           where work_date between %s and %s and ifnull(holiday_ot_status, '') = ''
             and (status in ('Libur', 'Tidak Terjadwal') or is_holiday = 1)""",
        (dari, sampai), as_dict=True,
    )
    isi = kunci = kosong = 0
    menit = 0
    for r in rows:
        if is_locked(r.employee, r.work_date):
            kunci += 1
            continue
        waktu = tap_hari(r.employee, r.work_date)
        if not waktu:
            kosong += 1
            continue
        m = menit_tercatat(waktu)
        if not m:
            kosong += 1
            continue
        isi += 1
        menit += m
        if int(simpan):
            frappe.db.set_value("HRIS Working Hour", r.name,
                                {"holiday_ot_recorded_minutes": m, "holiday_ot_status": "Menunggu"},
                                update_modified=False)
    if int(simpan):
        frappe.db.commit()
    print("%s %s s/d %s: diperiksa %d, diisi %d (%d menit), tanpa tap %d, periode Final %d"
          % ("DISIMPAN" if int(simpan) else "UJI KERING", dari, sampai, len(rows), isi, menit, kosong, kunci))
