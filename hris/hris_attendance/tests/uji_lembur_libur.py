"""Uji G3a lembur hari libur. Semua perubahan di-rollback.

    bench --site hris-uji.local execute hris.hris_attendance.tests.uji_lembur_libur.jalankan
"""
from datetime import datetime

import frappe

from hris.hris_attendance.services import lembur_libur as ll
from hris.hris_payroll.services.period_lock import is_locked

gagal = 0


def cek(kode, uraian, ok, info=""):
    global gagal
    if not ok:
        gagal += 1
    print(("OK     " if ok else "GAGAL  ") + kode + " " + uraian + (("  |  " + str(info)) if info else ""))


def ditolak(fn):
    try:
        fn()
        return False, ""
    except Exception as e:
        frappe.clear_messages()
        return True, str(e)[:110]


def cari(sql_status, minimal_tap):
    rows = frappe.db.sql("""select name, employee, work_date from `tabHRIS Working Hour`
        where {0} and ifnull(punch_count, 0) >= %s order by work_date desc limit 300""".format(sql_status),
        minimal_tap, as_dict=True)
    for r in rows:
        if not is_locked(r.employee, r.work_date):
            if minimal_tap < 2 or ll.menit_tercatat(ll.tap_hari(r.employee, r.work_date)) >= 30:
                return r
    return None


def run():
    global gagal
    gagal = 0
    frappe.set_user("Administrator")
    try:
        _uji()
    except Exception:
        gagal += 1
        print("GAGAL  galat tak terduga:\n" + frappe.get_traceback())
    finally:
        frappe.db.rollback()
        frappe.clear_messages()
    print()
    print("SEMUA LULUS" if gagal == 0 else "ADA YANG GAGAL: %d" % gagal)


jalankan = run


def _uji():
    t = lambda h, m: datetime(2026, 11, 1, h, m)
    hasil = (ll.menit_tercatat([t(8, 0), t(15, 10)]), ll.menit_tercatat([t(8, 0)]),
             ll.menit_tercatat([t(8, 0), t(8, 29)]), ll.menit_tercatat([]))
    cek("T1", "hitung Tercatat: 08.00-15.10=420, 1 tap=0, 29 menit=0, kosong=0", hasil == (420, 0, 0, 0), hasil)

    w = cari("status in ('Libur','Tidak Terjadwal')", 2)
    cek("T2a", "ada Working Hour hari libur dengan >= 2 tap", w is not None, w and (w.name, str(w.work_date)))
    if not w:
        return
    wh = frappe.get_doc("HRIS Working Hour", w.name)
    wh.holiday_ot_status = ""
    wh.save()
    harap = ll.menit_tercatat(ll.tap_hari(w.employee, w.work_date))
    cek("T2", "simpan -> Tercatat terisi, status Menunggu",
        wh.holiday_ot_recorded_minutes == harap and harap > 0 and wh.holiday_ot_status == "Menunggu",
        "%s menit, %s" % (wh.holiday_ot_recorded_minutes, wh.holiday_ot_status))

    def setuju(menit, catatan=""):
        d = frappe.get_doc("HRIS Working Hour", w.name)
        d.holiday_ot_status = "Disetujui"
        d.holiday_ot_approved_minutes = menit
        d.holiday_ot_note = catatan
        d.save()
        return d

    rec = wh.holiday_ot_recorded_minutes
    lain = rec - 30 if rec >= 60 else rec + 30
    ok, m = ditolak(lambda: setuju(lain))
    cek("T3", "Disetujui beda dari Tercatat tanpa catatan ditolak", ok, m)
    ok, m = ditolak(lambda: setuju(rec + 15, "uji"))
    cek("T4", "bukan kelipatan 30 ditolak", ok, m)
    d = setuju(rec)
    cek("T5", "Disetujui = Tercatat tersimpan", d.holiday_ot_approved_minutes == rec, rec)
    d = setuju(lain, "potong istirahat")
    d.save()
    cek("T5b", "simpan ulang tidak menimpa keputusan HRD",
        d.holiday_ot_status == "Disetujui" and d.holiday_ot_approved_minutes == lain, d.holiday_ot_approved_minutes)

    def tolak(catatan):
        x = frappe.get_doc("HRIS Working Hour", w.name)
        x.holiday_ot_status = "Ditolak"
        x.holiday_ot_note = catatan
        x.save()
        return x
    ok, m = ditolak(lambda: tolak(""))
    x = tolak("bukan perintah lembur")
    cek("T6", "Ditolak tanpa catatan ditolak; dengan catatan Disetujui jadi 0",
        ok and x.holiday_ot_approved_minutes == 0, m)

    h = cari("status = 'Hadir' and ifnull(is_holiday, 0) = 0", 1)
    if h:
        hh = frappe.get_doc("HRIS Working Hour", h.name)
        hh.save()
        cek("T7", "hari kerja biasa tidak mendapat lembur libur",
            not hh.holiday_ot_status and not hh.holiday_ot_recorded_minutes, (hh.holiday_ot_status, hh.holiday_ot_recorded_minutes))
    else:
        cek("T7", "hari kerja biasa (data tidak ditemukan)", False)

    cek("T8", "field Pengali Lembur Hari Libur ada di Department Rule",
        frappe.get_meta("HRIS Department Rule").get_field("holiday_overtime_multiplier") is not None)
