"""Pembuatan dan perhitungan HRIS Payroll Slip (K-130); BPJS pada slip (K-133); PPh 21 TER (K-134)."""

import time
import uuid
from decimal import ROUND_HALF_UP, Decimal

import frappe
from frappe import _
from frappe.utils import cstr, flt, getdate, now_datetime

from hris.hris_payroll.doctype.hris_employee_pay.hris_employee_pay import boleh_baris
from hris.hris_payroll.services.giliran_bulan import giliran_bulan
from hris.hris_payroll.services.komponen_slip import _hari_bayar, kategori_hari
from hris.hris_payroll.services.payroll_bpjs import hitung_bpjs_slip
from hris.hris_payroll.services.payroll_pph21 import hitung_pph21_slip
from hris.hris_payroll.services.tunjangan_slip import (
    catat,
    kirim_ringkasan,
    mulai_ringkasan,
    nama_ganda,
    pesan_galat,
    susun_tunjangan,
)

SLIP = "HRIS Payroll Slip"
PERIOD = "HRIS Payroll Period"
WH = "HRIS Working Hour"
PERAN_PROSES = {"HRIS Payroll Manager", "HRIS Payroll Admin"}
CAKUPAN = ("Semua", "Karyawan", "Department", "Grup")
PENGALI_LEMBUR = 1.0  # K-98; cadangan bila HRIS Department Rule belum ada (K-136 4b)
SYNC_LIMIT = 150
STATUS_TTL = 3600
QUEUE_STALE_AFTER = 60
RUN_STALE_AFTER = 120
ACTIVE_KEY = "hris_slip_run_active"
SAVEPOINT = "hris_slip_item"
CONTOH_MAKS = 5
ERROR_MAKS = 20


# ---------- angka ----------
def _d(nilai):
    return Decimal(str(flt(nilai)))


def _rupiah(nilai):
    return int(Decimal(nilai).quantize(Decimal("1"), rounding=ROUND_HALF_UP))


def _rp(n):
    return "{0:,}".format(int(n)).replace(",", ".")


def _jam(x):
    return "{0:.2f}".format(float(x))


DEPT_RULE = "HRIS Department Rule"
DEPT_AKAR = "All Departments"
DEPT_DOC = "HRIS Department"


def _pengali_lembur(department, period_end):
    """Pengali lembur untuk satu slip dari HRIS Department Rule (K-136 tahap 4b).

    Mengembalikan (nilai, None) bila berhasil, atau (None, pesan) bila slip harus dilewati.
    Toleran: bila tabel HRIS Department Rule atau HRIS Department belum ada (erp sebelum
    migrate K-102), memakai konstanta PENGALI_LEMBUR seperti sebelumnya. Cabang ini boleh
    dihapus setelah K-102. resolve() mengembalikan dict {"nilai", "aturan", "department"}.
    """
    if not (frappe.db.table_exists(DEPT_RULE) and frappe.db.table_exists(DEPT_DOC)):
        return PENGALI_LEMBUR, None
    if not period_end:
        return None, _("Tanggal akhir periode kosong; pengali lembur tidak dapat ditentukan.")
    dept = department or DEPT_AKAR
    if not frappe.db.exists(DEPT_DOC, dept):
        return None, _("Department {0} tidak ditemukan di HRIS Department; pengali lembur tidak dapat ditentukan.").format(dept)
    from hris.hris_payroll.services.department_rule import resolve

    try:
        hasil = resolve(dept, getdate(period_end), "overtime_multiplier")
    except frappe.ValidationError as e:
        return None, _("Pengali lembur: {0}").format(cstr(e))
    except Exception as e:  # noqa: BLE001 - dilaporkan sebagai pesan, bukan nilai bawaan
        return None, _("Pengali lembur gagal dihitung ({0}): {1}").format(type(e).__name__, cstr(e))
    nilai = flt(hasil.get("nilai")) if isinstance(hasil, dict) else 0
    if nilai <= 0:
        return None, _("Hasil pengali lembur tidak valid: {0}").format(cstr(hasil))
    return nilai, None


def _pasang_pengali_harian(department, baris):
    """K-137 (E8 opsi B): pengali lembur per tanggal kerja.

    Hanya hari yang punya lembur dicari; hasil disimpan di baris["pengali"]. Mengembalikan
    pesan galat (slip dilewati) atau None. Tanpa tabel aturan, tidak mengubah apa pun.
    """
    if not (frappe.db.table_exists(DEPT_RULE) and frappe.db.table_exists(DEPT_DOC)):
        return None
    dept = department or DEPT_AKAR
    from hris.hris_payroll.services.department_rule import resolve

    cache = {}
    for b in baris:
        if int(b.get("overtime_minutes") or 0) <= 0 or not b.get("work_date"):
            continue
        tgl = getdate(b["work_date"])
        dept_hari = b.get("rule_department") or dept
        kunci = (dept_hari, tgl)
        if kunci not in cache:
            try:
                hasil = resolve(dept_hari, tgl, "overtime_multiplier")
            except frappe.ValidationError as e:
                return _("Pengali lembur tanggal {0}: {1}").format(tgl, cstr(e))
            except Exception as e:  # noqa: BLE001 - dilaporkan sebagai pesan
                return _("Pengali lembur tanggal {0} gagal dihitung ({1}): {2}").format(tgl, type(e).__name__, cstr(e))
            nilai = flt(hasil.get("nilai")) if isinstance(hasil, dict) else 0
            if nilai <= 0:
                return _("Hasil pengali lembur tanggal {0} tidak valid: {1}").format(tgl, cstr(hasil))
            cache[kunci] = nilai
        b["pengali"] = cache[kunci]
    _pasang_pengali_libur(dept, baris)
    return None


def _tgl_ringkas(baris, batas=5):
    """Tanggal kerja (dd-mm-yyyy), maksimal `batas`, sisanya diringkas."""
    tgl = sorted({getdate(b["work_date"]) for b in baris if b.get("work_date")})
    teks = ", ".join(t.strftime("%d-%m-%Y") for t in tgl[:batas])
    if len(tgl) > batas:
        teks += " dan %d tanggal lain" % (len(tgl) - batas)
    return teks or "-"


INSENTIF_RULE = "HRIS Daily Incentive Rule"
ATURAN_INSENTIF_AWAL = {
    "pay_on_cuti": 0, "pay_on_izin": 0, "pay_on_sakit": 1,
    "pay_on_mangkir": 0, "pay_on_telat": 1, "pay_on_pulang_cepat": 1,
}


def aturan_insentif_harian():
    """Toggle insentif Harian dari Single DocType; None bila DocType belum ada (mis. produksi): aturan lama."""
    if not frappe.db.exists("DocType", INSENTIF_RULE):
        return None
    aturan = dict(ATURAN_INSENTIF_AWAL)
    for k, v in frappe.db.get_singles_dict(INSENTIF_RULE).items():
        if k in aturan and v not in (None, ""):
            aturan[k] = int(flt(v))
    return aturan


def _hari_insentif(baris, aturan):
    """Mengembalikan (jumlah hari yang dikali insentif, teks dasar) menurut toggle."""
    hari = [
        {
            "tanggal": b.get("work_date"), "kategori": kategori_hari(b),
            "telat": flt(b.get("late_deduction_hours")) > 0,
            "pulang_cepat": flt(b.get("early_leave_deduction_hours")) > 0,
        }
        for b in baris
        if b.get("status") in ("Hadir", "Tidak Lengkap", "Tidak Hadir")
    ]
    tgl_bayar, _nb, _nt = _hari_bayar(hari, aturan)
    bagian = ["Hadir"]
    for kunci, nama in (("pay_on_cuti", "Cuti"), ("pay_on_izin", "Izin"), ("pay_on_sakit", "Sakit lengkap"), ("pay_on_mangkir", "Mangkir")):
        if aturan.get(kunci):
            bagian.append(nama)
    teks = " + ".join(bagian)
    if not aturan.get("pay_on_telat"):
        teks += ", tanpa hari telat"
    if not aturan.get("pay_on_pulang_cepat"):
        teks += ", tanpa hari pulang cepat"
    return len(tgl_bayar), teks


def hitung_komponen(pay_type, amount, baris, pengali=PENGALI_LEMBUR, insentif=0, aturan_insentif=None):
    """Fungsi murni. baris = daftar dict hari kerja (status, scheduled_hours, late_deduction_hours,
    early_leave_deduction_hours, overtime_minutes, absence_deducted, absence_class).

    Mengembalikan {"error": teks} atau {"komponen", "ringkasan", "catatan", "tarif_jam"}.
    """
    gaji = _d(amount)
    ins = _d(insentif)
    kali = _d(pengali)
    # G3b: hari yang punya lembur libur tidak ikut lembur biasa (cegah dobel).
    baris = [dict(b, overtime_minutes=0) if cstr(b.get("holiday_ot_status")) else b for b in baris]
    hadir = [b for b in baris if b.get("status") == "Hadir"]
    tidak_lengkap_semua = [b for b in baris if b.get("status") == "Tidak Lengkap"]
    # C1: hasil tinjauan HRD. Tanpa hasil (belum ditinjau) diperlakukan seperti sebelumnya.
    tl_hadir = [b for b in tidak_lengkap_semua if b.get("incomplete_outcome") == "Dihitung Hadir"]
    tl_absen = [b for b in tidak_lengkap_semua if b.get("incomplete_outcome") == "Dihitung Tidak Hadir"]
    tidak_lengkap = [b for b in tidak_lengkap_semua if b.get("incomplete_outcome") not in ("Dihitung Hadir", "Dihitung Tidak Hadir")]
    absen = [b for b in baris if b.get("status") == "Tidak Hadir"]
    hari_kerja = hadir + tidak_lengkap_semua + absen
    if not hari_kerja:
        if pay_type == "Harian" and frappe.conf.get("hris_skip_harian_absen", 0):
            return {"error": _("Karyawan Harian tidak punya hari kerja pada periode ini (Working Hour belum dihitung, atau seluruhnya tidak hadir atau libur); tidak ada upah, slip tidak dibuat.")}
        return {"error": _("Tidak ada hari kerja terjadwal (Hadir, Tidak Lengkap, atau Tidak Hadir) pada periode ini. Working Hour mungkin belum dihitung.")}

    jam_total = sum((_d(b.get("scheduled_hours")) for b in hari_kerja), Decimal(0))
    jam_telat = sum((_d(b.get("late_deduction_hours")) for b in hadir), Decimal(0))
    jam_cepat = sum((_d(b.get("early_leave_deduction_hours")) for b in hadir), Decimal(0))
    menit_lembur = sum(int(b.get("overtime_minutes") or 0) for b in hadir)
    menit_lain = sum(int(b.get("overtime_minutes") or 0) for b in baris if b.get("status") != "Hadir")
    dipotong = [b for b in absen if b.get("absence_deducted")]
    belum_klas = [b for b in absen if not cstr(b.get("absence_class"))]
    if pay_type == "Bulanan" and frappe.conf.get("hris_absen_belum_klas_dipotong", 0):
        # Default Bulanan: Tidak Hadir tanpa klasifikasi dipotong sementara.
        dipotong = [b for b in absen if b.get("absence_deducted") or not cstr(b.get("absence_class"))]

    komponen = []
    catatan = []

    def tambah(nama, tipe, jumlah, dasar):
        komponen.append({"nama": nama, "tipe": tipe, "jumlah": _rupiah(jumlah), "dasar": dasar})

    tarif = Decimal(0)
    if pay_type == "Bulanan":
        if jam_total <= 0:
            return {"error": _("Jam terjadwal periode ini nol; tarif per jam tidak dapat dihitung.")}
        tarif = gaji / jam_total
        tarif_teks = _rp(_rupiah(tarif))
        tambah("Gaji Pokok", "Pendapatan", gaji, _("Gaji bulanan penuh"))
        if jam_telat > 0:
            tambah("Potongan Telat", "Potongan", jam_telat * tarif, "{0} jam x tarif {1}/jam".format(_jam(jam_telat), tarif_teks))
        if jam_cepat > 0:
            tambah("Potongan Pulang Cepat", "Potongan", jam_cepat * tarif, "{0} jam x tarif {1}/jam".format(_jam(jam_cepat), tarif_teks))
        n_potong = len(dipotong) + len(tl_absen)
        if n_potong:
            tambah(
                "Potongan Absen", "Potongan",
                gaji / Decimal(len(hari_kerja)) * n_potong,
                "{0} hari x gaji / {1} hari kerja".format(n_potong, len(hari_kerja))
                + (
                    " ({0} hari belum diklasifikasi, dipotong sementara)".format(
                        len([x for x in dipotong if not cstr(x.get("absence_class"))]))
                    if [x for x in dipotong if not cstr(x.get("absence_class"))] else ""
                ),
            )
        if menit_lembur > 0:
            kelompok = {}
            for b in hadir:
                mnt = int(b.get("overtime_minutes") or 0)
                if mnt <= 0:
                    continue
                p = _d(b.get("pengali")) if b.get("pengali") else kali
                g = kelompok.setdefault(p, {"menit": 0, "tgl": []})
                g["menit"] += mnt
                if b.get("work_date"):
                    g["tgl"].append(getdate(b["work_date"]))
            jumlah_lembur = Decimal(0)
            bagian = []
            rincian = []
            for p, g in sorted(kelompok.items(), key=lambda kv: kv[0]):
                jam_g = Decimal(g["menit"]) / Decimal(60)
                jumlah_lembur += jam_g * tarif * p
                bagian.append("{0} jam x tarif {1}/jam x {2}".format(_jam(jam_g), tarif_teks, p))
                if g["tgl"]:
                    rincian.append("{0} jam x {1} ({2} s/d {3})".format(
                        _jam(jam_g), p, min(g["tgl"]).strftime("%d-%m-%Y"), max(g["tgl"]).strftime("%d-%m-%Y")))
            tambah("Lembur", "Pendapatan", jumlah_lembur, " + ".join(bagian))
            if len(kelompok) > 1 and rincian:
                catatan.append(_("Pengali lembur berubah di periode ini: {0}.").format("; ".join(rincian)))
        if tidak_lengkap:
            catatan.append(_("{0} hari Tidak Lengkap belum ada hasil tinjauan HRD: tidak dipotong sampai HRD memutuskan.").format(len(tidak_lengkap)))
        if belum_klas and frappe.conf.get("hris_absen_belum_klas_dipotong", 0):
            catatan.append(_("{0} hari Tidak Hadir belum diklasifikasi, dipotong sementara sampai HRD mengklasifikasi ({1}).").format(len(belum_klas), _tgl_ringkas(belum_klas)))
        elif belum_klas:
            catatan.append(_("{0} hari Tidak Hadir belum diklasifikasi: tidak dipotong sampai HRD mengklasifikasi.").format(len(belum_klas)))
    elif pay_type == "Harian":
        from hris.hris_attendance.services.absence_rule import dibayar_harian

        hari_bayar = len(hadir) + len(tl_hadir)
        cuti_bayar = sakit_bayar = 0
        for b in absen:
            pokok_ok, ins_ok = dibayar_harian(cstr(b.get("absence_class")), b.get("absence_deducted"))
            if pokok_ok and ins_ok:
                sakit_bayar += 1
            elif pokok_ok:
                cuti_bayar += 1
        hari_pokok = hari_bayar + cuti_bayar + sakit_bayar
        dasar_pokok = "{0} hari Hadir".format(hari_bayar)
        if cuti_bayar:
            dasar_pokok += " + {0} hari Cuti".format(cuti_bayar)
        if sakit_bayar:
            dasar_pokok += " + {0} hari Sakit lengkap".format(sakit_bayar)
        tambah("Upah Harian", "Pendapatan", gaji * hari_pokok, "{0} x {1}".format(dasar_pokok, _rp(_rupiah(gaji))))
        hari_insentif = hari_bayar + sakit_bayar
        teks_insentif = "Hadir + Sakit lengkap"
        if aturan_insentif is not None:
            hari_insentif, teks_insentif = _hari_insentif(baris, aturan_insentif)
        if ins > 0 and hari_insentif:
            tambah("Insentif Harian", "Pendapatan", ins * hari_insentif,
                   "{0} hari ({1}) x {2}".format(hari_insentif, teks_insentif, _rp(_rupiah(ins))))
        if cuti_bayar or sakit_bayar:
            catatan.append(_("{0} hari Cuti dan {1} hari Sakit lengkap dibayar sesuai aturan Harian.").format(cuti_bayar, sakit_bayar))
        telat = cepat = lembur = Decimal(0)
        pengali_dipakai = set()
        tanpa_jam = 0
        for b in hadir:
            jam = _d(b.get("scheduled_hours"))
            tl = _d(b.get("late_deduction_hours"))
            ce = _d(b.get("early_leave_deduction_hours"))
            lm = Decimal(int(b.get("overtime_minutes") or 0)) / Decimal(60)
            if jam <= 0:
                if tl > 0 or ce > 0 or lm > 0:
                    tanpa_jam += 1
                continue
            per_jam = (gaji + ins) / jam
            telat += tl * per_jam
            cepat += ce * per_jam
            kali_b = _d(b.get("pengali")) if b.get("pengali") else kali
            lembur += lm * per_jam * kali_b
            if lm > 0:
                pengali_dipakai.add(kali_b)
        if jam_telat > 0 and telat > 0:
            tambah("Potongan Telat", "Potongan", telat, "{0} jam x upah / jam terjadwal hari itu".format(_jam(jam_telat)))
        if jam_cepat > 0 and cepat > 0:
            tambah("Potongan Pulang Cepat", "Potongan", cepat, "{0} jam x upah / jam terjadwal hari itu".format(_jam(jam_cepat)))
        if menit_lembur > 0 and lembur > 0:
            if len(pengali_dipakai) > 1:
                kali_teks = " / ".join(str(x) for x in sorted(pengali_dipakai))
            elif pengali_dipakai:
                kali_teks = next(iter(pengali_dipakai))
            else:
                kali_teks = kali
            tambah("Lembur", "Pendapatan", lembur, "{0} jam x upah / jam terjadwal x {1}".format(_jam(Decimal(menit_lembur) / Decimal(60)), kali_teks))
            if len(pengali_dipakai) > 1:
                catatan.append(_("Pengali lembur berubah di periode ini ({0}); dipakai per tanggal lembur.").format(kali_teks))
        if tidak_lengkap:
            catatan.append(_("{0} hari Tidak Lengkap belum ada hasil tinjauan HRD: tidak dibayar sampai HRD memutuskan.").format(len(tidak_lengkap)))
        if tanpa_jam:
            catatan.append(_("{0} hari Hadir tanpa jam terjadwal: potongan atau lembur hari itu tidak dihitung.").format(tanpa_jam))
    else:
        return {"error": _("Jenis gaji tidak dikenal: {0}.").format(pay_type)}

    _lembur_libur(pay_type, baris, hari_kerja, tarif, gaji, ins, tambah, catatan)

    if tl_hadir:
        catatan.append(_("{0} hari Tidak Lengkap diputuskan HRD Dihitung Hadir.").format(len(tl_hadir)))
    if tl_absen:
        catatan.append(_("{0} hari Tidak Lengkap diputuskan HRD Dihitung Tidak Hadir.").format(len(tl_absen)))
    if menit_lain > 0:
        catatan.append(_("{0} menit lembur pada hari bukan Hadir tidak dihitung (aturan belum diputuskan).").format(menit_lain))

    ringkasan = {
        "working_days": len(hari_kerja),
        "present_days": len(hadir) + len(tl_hadir),
        "absent_days": len(absen) + len(tl_absen),
        "absent_deducted_days": (len(dipotong) + len(tl_absen)) if pay_type == "Bulanan" else 0,
        "incomplete_days": len(tidak_lengkap),
        "unclassified_absent_days": len(belum_klas) if pay_type == "Bulanan" else 0,
        "scheduled_hours_total": float(jam_total),
        "late_deduction_hours": float(jam_telat),
        "early_deduction_hours": float(jam_cepat),
        "overtime_hours": float(Decimal(menit_lembur) / Decimal(60)),
    }
    return {
        "komponen": komponen,
        "ringkasan": ringkasan,
        "catatan": catatan,
        "tarif_jam": float(tarif.quantize(Decimal("0.01"))) if tarif else 0.0,
    }


# ---------- hak ----------
def _wajib_peran():
    user = frappe.session.user
    if user == "Administrator" or set(frappe.get_roles(user)) & PERAN_PROSES:
        return
    frappe.throw(_("Hanya HRIS Payroll Manager atau HRIS Payroll Admin yang boleh memproses slip gaji."), frappe.PermissionError)


# ---------- satu karyawan ----------
def proses_karyawan(period, he_name):
    """Membuat atau menghitung ulang satu slip. Mengembalikan ("dibuat"|"diperbarui", nama slip)
    atau ("dilewati", alasan)."""
    he = frappe.db.get_value(
        "HRIS Employee", he_name,
        ["name", "employee_name", "company", "department", "employee_group", "erpnext_employee",
         "date_of_joining", "resign_date", "status"],
        as_dict=True,
    )
    if not he:
        return "dilewati", _("Karyawan tidak ditemukan.")
    if not he.erpnext_employee:
        return "dilewati", _("Belum tersambung ke Employee ERPNext (sinkron belum berhasil).")
    if he.company != period.company:
        return "dilewati", _("Company karyawan berbeda dengan Company periode.")

    awal, akhir = getdate(period.period_start), getdate(period.period_end)
    baris_gaji = frappe.db.sql(
        """
        select name, pay_type, amount, effective_from, effective_to
        from `tabHRIS Employee Pay`
        where employee = %(e)s and payroll_schedule = %(j)s
          and effective_from <= %(akhir)s
          and (effective_to is null or effective_to >= %(awal)s)
        order by effective_from
        """,
        {"e": he.name, "j": period.payroll_schedule, "awal": awal, "akhir": akhir},
        as_dict=True,
    )
    if not baris_gaji:
        return "dilewati", _("Tidak punya baris gaji pada jadwal ini untuk periode ini.")
    if len(baris_gaji) > 1:
        return "dilewati", _("Baris gaji berubah di tengah periode ({0} baris); belum didukung, tangani manual.").format(len(baris_gaji))
    gaji = baris_gaji[0]
    gaji["incentive_amount"] = (
        flt(frappe.db.get_value("HRIS Employee Pay", gaji.name, "incentive_amount"))
        if frappe.db.has_column("HRIS Employee Pay", "incentive_amount") else 0
    )
    if not boleh_baris(gaji.pay_type):
        return "dilewati", _("Tidak berhak memproses jenis gaji {0}.").format(gaji.pay_type)

    if gaji.pay_type == "Bulanan":
        masuk = getdate(he.date_of_joining) if he.date_of_joining else None
        keluar = getdate(he.resign_date) if (he.resign_date and he.status == "Resign") else None
        if (
            getdate(gaji.effective_from) > awal
            or (gaji.effective_to and getdate(gaji.effective_to) < akhir)
            or (masuk and masuk > awal)
            or (keluar and keluar < akhir)
        ):
            return "dilewati", _("Karyawan Bulanan masuk, keluar, atau berganti gaji di tengah periode; pro-rata belum dibuat, tangani manual.")

    rows = frappe.get_all(
        WH,
        filters={"employee": he.erpnext_employee, "work_date": ["between", [str(awal), str(akhir)]]},
        fields=["status", "scheduled_hours", "late_deduction_hours", "early_leave_deduction_hours",
                "overtime_minutes", "absence_deducted", "absence_class", "work_date", "holiday_ot_status", "holiday_ot_approved_minutes"]
        + (["rule_department"] if frappe.db.has_column(WH, "rule_department") else [])
        + (["incomplete_outcome"] if frappe.db.has_column(WH, "incomplete_outcome") else []),
    )
    if not rows:
        if gaji.pay_type == "Harian" and frappe.conf.get("hris_skip_harian_absen", 0):
            return "dilewati", _("Karyawan Harian tidak punya hari kerja pada periode ini (Working Hour belum dihitung, atau seluruhnya tidak hadir atau libur); tidak ada upah, slip tidak dibuat.")
        return "dilewati", _("Tidak ada data Working Hour pada periode ini (belum dihitung).")

    pengali_lembur_slip, galat_pengali_lembur = _pengali_lembur(he.department, period.period_end)
    if galat_pengali_lembur:
        return "dilewati", galat_pengali_lembur

    baris_hitung = [dict(r) for r in rows]
    galat_tanggal = _pasang_pengali_harian(he.department, baris_hitung)
    if galat_tanggal:
        return "dilewati", galat_tanggal
    hasil = hitung_komponen(gaji.pay_type, gaji.amount, baris_hitung, pengali=pengali_lembur_slip,
                            insentif=gaji.get("incentive_amount") or 0, aturan_insentif=aturan_insentif_harian())
    if hasil.get("error"):
        return "dilewati", hasil["error"]

    tunj = susun_tunjangan(he, gaji.pay_type, awal, akhir, baris_hitung, giliran_bulan(period))
    if tunj["galat"]:
        pesan = pesan_galat(tunj["galat"])
        catat("galat", he.name, pesan)
        return "dilewati", pesan
    hasil["komponen"].extend(tunj["komponen"])
    hasil["catatan"].extend(tunj["catatan"])

    bpjs = hitung_bpjs_slip(he, period, gaji, hasil)
    if bpjs.get("dilewati"):
        return "dilewati", bpjs["dilewati"]
    hasil["komponen"].extend(bpjs["komponen"])
    hasil["catatan"].extend(bpjs["catatan"])
    pph21 = hitung_pph21_slip(he, period, gaji, hasil)
    if pph21.get("dilewati"):
        return "dilewati", pph21["dilewati"]
    hasil["komponen"].extend(pph21["komponen"])
    hasil["catatan"].extend(pph21["catatan"])

    kunci = "{0}|{1}".format(period.name, he.name)
    ada = frappe.db.get_value(SLIP, {"unique_key": kunci}, ["name", "status"], as_dict=True)
    if ada:
        if ada.status != "Draft":
            return "dilewati", _("Slip {0} berstatus {1} (terkunci).").format(ada.name, ada.status)
        doc = frappe.get_doc(SLIP, ada.name)
        doc.set("components", [r for r in doc.components if r.source == "Manual"])
        jenis = "diperbarui"
    else:
        doc = frappe.new_doc(SLIP)
        jenis = "dibuat"

    doc.payroll_period = period.name
    doc.employee = he.name
    doc.employee_name = he.employee_name
    doc.erpnext_employee = he.erpnext_employee
    doc.company = he.company
    doc.payroll_schedule = period.payroll_schedule
    doc.period_start = period.period_start
    doc.period_end = period.period_end
    doc.pay_date = period.pay_date
    doc.status = "Draft"
    doc.unique_key = kunci
    doc.pay_type = gaji.pay_type
    doc.base_amount = gaji.amount
    doc.hourly_rate = hasil["tarif_jam"]
    doc.overtime_multiplier = pengali_lembur_slip
    doc.employee_pay = gaji.name
    doc.employee_group = he.employee_group
    doc.department = he.department
    for fieldname, nilai in hasil["ringkasan"].items():
        doc.set(fieldname, nilai)
    ganda = nama_ganda(tunj["komponen"], doc.components)
    if ganda:
        hasil["catatan"].extend(ganda)
        tunj["periksa"] = True
    doc.calc_notes = "\n".join(hasil["catatan"])
    doc.calculated_on = now_datetime()
    doc.calculated_by = frappe.session.user
    doc.set("bpjs_items", [])
    for baris_bpjs in bpjs["rincian"]:
        doc.append("bpjs_items", baris_bpjs)
    for k in hasil["komponen"]:
        doc.append("components", {
            "component": k["nama"], "component_type": k["tipe"], "amount": k["jumlah"],
            "basis": k["dasar"], "source": "Otomatis", "reason": "",
            "taxable": k.get("taxable", 1),
        })
    baris_urut = sorted(doc.components, key=lambda r: 0 if r.source == "Otomatis" else 1)
    for nomor, r in enumerate(baris_urut, 1):
        r.idx = nomor
    doc.components = baris_urut
    doc.flags.dari_layanan = True
    if jenis == "dibuat":
        doc.insert(ignore_permissions=True)
    else:
        doc.save(ignore_permissions=True)
    if tunj["periksa"]:
        catat("periksa", doc.name)
    return jenis, doc.name


@frappe.whitelist()
def hitung_ulang_slip(name):
    _wajib_peran()
    slip = frappe.get_doc(SLIP, name)
    period = frappe.get_doc(PERIOD, slip.payroll_period)
    if period.status != "Draft" or slip.status != "Draft":
        frappe.throw(_("Slip hanya dihitung ulang saat Periode Gaji dan slip berstatus Draft."))
    if not boleh_baris(slip.pay_type):
        frappe.throw(_("Anda tidak berhak memproses jenis gaji {0}.").format(slip.pay_type), frappe.PermissionError)
    jenis, info = proses_karyawan(period, slip.employee)
    if jenis == "dilewati":
        frappe.throw(info)
    return info


# ---------- massal ----------
def _kandidat(period, cakupan, employee, department, employee_group):
    if cakupan not in CAKUPAN:
        frappe.throw(_("Cakupan tidak dikenal: {0}.").format(cakupan))
    butuh = {"Karyawan": employee, "Department": department, "Grup": employee_group}
    if cakupan in butuh and not butuh[cakupan]:
        frappe.throw(_("Pilih {0} untuk cakupan {0}.").format(cakupan))
    nama = frappe.db.sql_list(
        """
        select distinct ep.employee from `tabHRIS Employee Pay` ep
        where ep.payroll_schedule = %(j)s and ep.effective_from <= %(akhir)s
          and (ep.effective_to is null or ep.effective_to >= %(awal)s)
        """,
        {"j": period.payroll_schedule, "awal": period.period_start, "akhir": period.period_end},
    )
    if cakupan == "Karyawan":
        nama = [n for n in nama if n == employee]
        if not nama:
            frappe.throw(_("Karyawan ini tidak punya baris gaji pada jadwal dan periode ini."))
    elif cakupan in ("Department", "Grup") and nama:
        kolom = "department" if cakupan == "Department" else "employee_group"
        nilai = department if cakupan == "Department" else employee_group
        nama = frappe.get_all("HRIS Employee", filters={"name": ["in", nama], kolom: nilai}, pluck="name")
    return sorted(nama)


def _cache():
    c = frappe.cache
    if hasattr(c, "set_value"):
        return c
    return c()


def _key(run_id):
    return "hris_slip_run:" + str(run_id)


def _save(run_id, status):
    status["updated"] = time.time()
    _cache().set_value(_key(run_id), status, expires_in_sec=STATUS_TTL)


def _load(run_id):
    return _cache().get_value(_key(run_id))


def _proses(period, names, run_id=None, status=None, commit=False):
    hasil = {"total": len(names), "dibuat": 0, "diperbarui": 0, "dilewati": 0, "gagal": 0, "alasan": {}, "errors": []}
    mulai_ringkasan()
    for i, n in enumerate(names, 1):
        frappe.db.savepoint(SAVEPOINT)
        try:
            jenis, info = proses_karyawan(period, n)
            if jenis == "dilewati":
                hasil["dilewati"] += 1
                a = hasil["alasan"].setdefault(cstr(info), {"jumlah": 0, "contoh": []})
                a["jumlah"] += 1
                if len(a["contoh"]) < CONTOH_MAKS:
                    a["contoh"].append(n)
            else:
                hasil[jenis] += 1
        except Exception as exc:
            frappe.db.rollback(save_point=SAVEPOINT)
            hasil["gagal"] += 1
            if len(hasil["errors"]) < ERROR_MAKS:
                hasil["errors"].append("{0}: {1}".format(n, str(exc)[:150]))
            frappe.log_error(title="HRIS Payroll Slip: gagal {0}".format(n), message=frappe.get_traceback())
        if commit:
            frappe.db.commit()
        if status is not None and (i % 5 == 0 or i == len(names)):
            status.update(done=i, dibuat=hasil["dibuat"], diperbarui=hasil["diperbarui"], dilewati=hasil["dilewati"],
                          gagal=hasil["gagal"], alasan=hasil["alasan"], errors=list(hasil["errors"]))
            _save(run_id, status)
    kirim_ringkasan(period)
    if commit:
        frappe.db.commit()
    return hasil


@frappe.whitelist()
def buat_slip(periode, cakupan="Semua", employee=None, department=None, employee_group=None):
    _wajib_peran()
    period = frappe.get_doc(PERIOD, periode)
    if period.status != "Draft":
        frappe.throw(_("Slip hanya dibuat atau dihitung ulang saat periode berstatus Draft (sekarang {0}). Untuk koreksi, kembalikan periode ke Draft.").format(period.status))
    names = _kandidat(period, cakupan or "Semua", employee, department, employee_group)
    if not names:
        return {"mode": "sync", "total": 0, "dibuat": 0, "diperbarui": 0, "dilewati": 0, "gagal": 0, "alasan": {}, "errors": [],
                "message": _("Tidak ada karyawan dengan baris gaji pada jadwal dan periode ini.")}
    if len(names) <= SYNC_LIMIT:
        hasil = _proses(period, names)
        hasil["mode"] = "sync"
        return hasil
    aktif = _cache().get_value(ACTIVE_KEY)
    if aktif:
        s = _load(aktif)
        if s and s.get("state") in ("Antre", "Berjalan") and time.time() - s.get("updated", 0) < 180:
            frappe.throw(_("Masih ada proses slip berjalan ({0} dari {1}). Tunggu sampai selesai.").format(s.get("done"), s.get("total")))
    run_id = uuid.uuid4().hex[:12]
    status = {"run_id": run_id, "state": "Antre", "user": frappe.session.user, "total": len(names), "done": 0,
              "dibuat": 0, "diperbarui": 0, "dilewati": 0, "gagal": 0, "alasan": {}, "errors": []}
    _save(run_id, status)
    _cache().set_value(ACTIVE_KEY, run_id, expires_in_sec=STATUS_TTL)
    frappe.enqueue("hris.hris_payroll.services.payroll_slip.run_batch", queue="long", timeout=3600,
                   run_id=run_id, periode=periode, names=names)
    return {"mode": "background", "run_id": run_id, "total": len(names)}


def run_batch(run_id, periode, names, commit=True):
    status = _load(run_id) or {"run_id": run_id}
    status["state"] = "Berjalan"
    _save(run_id, status)
    try:
        period = frappe.get_doc(PERIOD, periode)
        hasil = _proses(period, names, run_id=run_id, status=status, commit=commit)
        status.update(state="Selesai", done=hasil["total"], dibuat=hasil["dibuat"], diperbarui=hasil["diperbarui"],
                      dilewati=hasil["dilewati"], gagal=hasil["gagal"], alasan=hasil["alasan"], errors=list(hasil["errors"]))
        _save(run_id, status)
    except Exception:
        frappe.db.rollback()
        frappe.log_error(title="HRIS Payroll Slip: proses background gagal", message=frappe.get_traceback())
        frappe.db.commit()
        status.update(state="Gagal", message=_("Proses berhenti karena error. Lihat Error Log."))
        _save(run_id, status)
        raise
    finally:
        if _cache().get_value(ACTIVE_KEY) == run_id:
            _cache().delete_value(ACTIVE_KEY)


@frappe.whitelist()
def get_status(run_id):
    _wajib_peran()
    status = _load(run_id)
    if not status:
        return {"state": "Tidak Ada", "message": _("Status tidak ditemukan atau sudah kedaluwarsa (lebih dari 1 jam).")}
    umur = int(time.time() - status.get("updated", time.time()))
    status["warning"] = None
    if status.get("state") == "Antre" and umur > QUEUE_STALE_AFTER:
        status["warning"] = _("Belum diambil worker selama {0} detik. Worker background kemungkinan mati.").format(umur)
    elif status.get("state") == "Berjalan" and umur > RUN_STALE_AFTER:
        status["warning"] = _("Tidak ada kemajuan selama {0} detik. Periksa Error Log dan worker.").format(umur)
    return status



# G3b: lembur hari libur (hanya menit yang Disetujui HRD di Working Hour).
def _pasang_pengali_libur(department, baris):
    """Isi b["pengali_libur"] per tanggal dari holiday_overtime_multiplier. Kosong atau galat = 1."""
    from hris.hris_payroll.services.department_rule import resolve

    cache = {}
    for b in baris:
        if cstr(b.get("holiday_ot_status")) != "Disetujui" or not b.get("work_date"):
            continue
        kunci = (b.get("rule_department") or department, getdate(b["work_date"]))
        if kunci not in cache:
            try:
                hasil = resolve(kunci[0], kunci[1], "holiday_overtime_multiplier")
                nilai = flt(hasil.get("nilai")) if isinstance(hasil, dict) else 0
            except Exception:  # noqa: BLE001 - aturan kosong berarti 1
                nilai = 0
            cache[kunci] = nilai if nilai > 0 else 1
        b["pengali_libur"] = cache[kunci]


def _jam_standar(hari_kerja):
    """Jam terjadwal yang paling sering muncul di periode (jam standar shift)."""
    hitung = {}
    for b in hari_kerja:
        j = _d(b.get("scheduled_hours"))
        if j > 0:
            hitung[j] = hitung.get(j, 0) + 1
    if not hitung:
        return Decimal(0)
    return sorted(hitung.items(), key=lambda kv: (-kv[1], -kv[0]))[0][0]


def _lembur_libur(pay_type, baris, hari_kerja, tarif, gaji, ins, tambah, catatan):
    ok = [b for b in baris if cstr(b.get("holiday_ot_status")) == "Disetujui"
          and int(b.get("holiday_ot_approved_minutes") or 0) > 0]
    tunggu = [b for b in baris if cstr(b.get("holiday_ot_status")) == "Menunggu"]
    if ok:
        if pay_type == "Bulanan":
            per_jam = tarif
        else:
            jam = _jam_standar(hari_kerja)
            per_jam = (gaji + ins) / jam if jam > 0 else Decimal(0)
        if per_jam <= 0:
            catatan.append(_("Lembur hari libur tidak dihitung: jam standar shift tidak diketahui."))
        else:
            total = Decimal(0)
            menit = 0
            kali = set()
            for b in ok:
                m = int(b.get("holiday_ot_approved_minutes") or 0)
                p = _d(b.get("pengali_libur")) if b.get("pengali_libur") else Decimal(1)
                total += Decimal(m) / Decimal(60) * per_jam * p
                menit += m
                kali.add(p)
            tambah("Lembur Hari Libur", "Pendapatan", total, "{0} jam x {1}/jam x {2} ({3})".format(
                _jam(Decimal(menit) / Decimal(60)), _rp(_rupiah(per_jam)),
                " / ".join(str(x) for x in sorted(kali)), _tgl_ringkas(ok)))
    if tunggu:
        catatan.append(_("Ada {0} hari lembur libur tercatat yang belum ditinjau HRD ({1}); belum dibayar.").format(
            len(tunggu), _tgl_ringkas(tunggu)))
