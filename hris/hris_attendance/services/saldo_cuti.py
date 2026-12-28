"""G4b-2: saldo cuti tahunan dua lapis (Terpakai / Ditahan) dan Cuti Bersama.

SEMENTARA: jatah 12 hari per tahun kalender, sisa hangus. Pembagian jatah menunggu HRD
(ubah fungsi jatah()). Saldo selalu dihitung langsung dari Leave Request, Working Hour,
jadwal shift, dan HRIS Collective Leave; tidak ada angka yang diketik manual.

Status per hari Cuti Tahunan:
- Terpakai : Working Hour ada dan bertanda Leave Request itu.
- Ditahan  : Working Hour belum ada dan menurut jadwal hari kerja (seperti pinjam).
- Dilepas  : Working Hour ada tetapi tidak bertanda (ada tap / sudah diklasifikasi lain); tidak memotong.
Hari libur menurut jadwal atau Working Hour Libur/Tidak Terjadwal tidak dihitung.
"""
import frappe
from frappe import _
from frappe.utils import add_days, cint, getdate, today

from hris.hris_attendance.services import cuti_bertahap as cb

JATAH_DEFAULT = 12
TANDA = "Leave Request "


@frappe.whitelist()
def jatah_default():
    """Jatah dari HRIS Attendance Settings; 12 bila belum diisi."""
    if frappe.get_meta("HRIS Attendance Settings").has_field("annual_leave_quota"):
        v = frappe.db.get_single_value("HRIS Attendance Settings", "annual_leave_quota")
        if v and int(v) > 0:
            return int(v)
    return JATAH_DEFAULT


def jatah(employee, tahun):
    if frappe.db.table_exists("HRIS Leave Balance"):
        v = frappe.db.get_value("HRIS Leave Balance", {"employee": employee, "year": int(tahun)}, "allocated")
        if v is not None:
            return int(v)
    return jatah_default()


def _emp(employee):
    meta = frappe.get_meta("HRIS Employee")
    kolom = ["erpnext_employee", "status"] + [x for x in ("company", "department") if meta.has_field(x)]
    return frappe.db.get_value("HRIS Employee", employee, kolom, as_dict=True) or frappe._dict()


def _hari_kerja_jadwal(erp, day):
    try:
        from hris.hris_attendance.services.shift_schedule import get_schedule_for_date

        return bool(get_schedule_for_date(erp, day).get("works"))
    except Exception:  # noqa: BLE001 - tanpa jadwal: dihitung hari kalender
        return True


def kena(cl, emp):
    """Apakah karyawan (dict company, department) terkena Cuti Bersama cl."""
    if emp.get("company") and emp.company in {r.company for r in cl.get("exclude_companies") or []}:
        return False
    dept = emp.get("department")
    if dept and cl.get("exclude_departments"):
        d = frappe.db.get_value("HRIS Department", dept, ["lft", "rgt"], as_dict=True)
        for r in cl.exclude_departments:
            x = frappe.db.get_value("HRIS Department", r.department, ["lft", "rgt"], as_dict=True)
            if r.department == dept or (d and x and x.lft <= d.lft and d.rgt <= x.rgt):
                return False
    return True


def jumlah_terkena(cl):
    n = 0
    for e in frappe.get_all("HRIS Employee", filters={"status": "Aktif"}, pluck="name"):
        if kena(cl, _emp(e)):
            n += 1
    return n


def cuti_bersama(employee, tahun):
    if not frappe.db.table_exists("HRIS Collective Leave"):
        return []
    emp = _emp(employee)
    hasil = []
    for nama in frappe.get_all("HRIS Collective Leave", filters={"docstatus": 1, "year": int(tahun)},
                               order_by="from_date asc", pluck="name"):
        cl = frappe.get_doc("HRIS Collective Leave", nama)
        if kena(cl, emp):
            hasil.append(frappe._dict(sumber=cl.name, judul=cl.title, dari=getdate(cl.from_date),
                                      sampai=getdate(cl.to_date), hari=int(cl.days),
                                      status="Terpakai" if getdate(cl.to_date) < getdate(today()) else "Ditahan"))
    if hasil and aturan(tahun):
        # Tahap 2: per tanggal, dan hari yang karyawannya masuk tidak memotong jatah.
        from hris.hris_attendance.services.cuti_lebaran import tanggal_dipakai

        for c in hasil:
            c.tanggal = tanggal_dipakai(frappe.get_doc("HRIS Collective Leave", c.sumber), emp.get("erpnext_employee"))
            c.hari = len(c.tanggal)
        hasil = [c for c in hasil if c.hari]
    return hasil


def hari_cuti(employee, tahun):
    """Daftar per hari Cuti Tahunan yang disetujui: _dict(tanggal, sumber, status)."""
    emp = _emp(employee)
    erp = emp.get("erpnext_employee")
    a, b = getdate("%s-01-01" % tahun), getdate("%s-12-31" % tahun)
    lrs = frappe.db.sql(
        """select lr.name, lr.from_date, lr.to_date from `tabHRIS Leave Request` lr
           join `tabHRIS Leave Type` t on t.name = lr.leave_type
           where lr.employee = %s and lr.docstatus = 1 and t.uses_annual_quota = 1
             and lr.from_date <= %s and lr.to_date >= %s order by lr.from_date""",
        (employee, b, a), as_dict=True)
    if not lrs:
        return []
    wh = {}
    if erp:
        for w in frappe.get_all("HRIS Working Hour", filters={"employee": erp, "work_date": ["between", [a, b]]},
                                fields=["work_date", "absence_note", "status"]):
            wh[getdate(w.work_date)] = w
    # Hari cuti bersama tidak dihitung dua kali dari Leave Request.
    bersama = {t for c in cuti_bersama(employee, tahun) for t in (c.get("tanggal") or [])}
    hasil = []
    for lr in lrs:
        d, akhir = max(getdate(lr.from_date), a), min(getdate(lr.to_date), b)
        while d <= akhir:
            w = wh.get(d)
            if w is not None:
                if w.absence_note == TANDA + lr.name:
                    st = "Terpakai"
                elif w.status in ("Libur", "Tidak Terjadwal"):
                    st = None
                else:
                    st = "Dilepas"
            else:
                st = "Ditahan" if (not erp or _hari_kerja_jadwal(erp, d)) else None
            if st and d not in bersama:
                hasil.append(frappe._dict(tanggal=d, sumber=lr.name, status=st))
            d = add_days(d, 1)
    return hasil


def aturan(tahun):
    """Pengaturan cuti bertahap untuk `tahun`, atau None (pakai hitungan lama).

    None bila: field belum di-migrate, saklar mati, atau tahun sebelum tahun mulai.
    """
    meta = frappe.get_meta("HRIS Attendance Settings")
    if not meta.has_field("annual_leave_accrual_enabled"):
        return None
    if not frappe.get_meta("HRIS Leave Balance").has_field("carry_manual"):
        return None

    def nilai(field, bawaan=0):
        return cint(frappe.db.get_single_value("HRIS Attendance Settings", field)) or bawaan

    if not nilai("annual_leave_accrual_enabled"):
        return None
    a = frappe._dict(
        mulai=nilai("annual_leave_start_year", 2027),
        hari=nilai("annual_leave_accrual_day", 26),
        batas_hari=nilai("annual_leave_carry_day", 26),
        batas_bulan=nilai("annual_leave_carry_month", 3),
        masa=nilai("annual_leave_min_months", 12),
        minus=nilai("annual_leave_allow_negative"),
    )
    return a if int(tahun) >= a.mulai else None


def tanggal_gabung(employee):
    v = frappe.db.get_value("HRIS Employee", employee, "date_of_joining")
    return getdate(v) if v else None


def _pemakaian(employee, tahun, kecuali=None):
    """Satu tanggal per hari cuti: Cuti Bersama + Leave Request (Terpakai dan Ditahan)."""
    hasil = []
    for c in cuti_bersama(employee, tahun):
        hasil += c.get("tanggal") or [c.dari] * c.hari
    hasil += [getdate(h.tanggal) for h in hari_cuti(employee, tahun)
              if h.sumber != kecuali and h.status in ("Terpakai", "Ditahan")]
    return hasil


def _konteks(employee, tahun, a, maks=None, manual=None):
    """Bahan hitungan satu tahun: tanggal perolehan, batas hangus, maksimal, sisa lama."""
    tahun = int(tahun)
    return frappe._dict(
        perolehan=cb.tanggal_perolehan(tahun, tanggal_gabung(employee), a.hari, a.masa),
        batas=cb.tanggal_aman(tahun, a.batas_bulan, a.batas_hari),
        maks=int(maks) if maks is not None else jatah(employee, tahun),
        lama=sisa_lama(employee, tahun, a, manual),
    )


def sisa_lama(employee, tahun, a, manual=None):
    """Sisa tahun lalu. Manual bila dicentang; otomatis hanya sesudah tahun mulai."""
    tahun = int(tahun)
    if manual is None:
        manual = frappe.db.get_value("HRIS Leave Balance", {"employee": employee, "year": tahun},
                                     ["carry_manual", "carry_opening"]) or (0, 0)
    if cint(manual[0]):
        return cint(manual[1])
    if tahun <= a.mulai:
        return 0
    k = _konteks(employee, tahun - 1, a)
    _lp, baru, _k = cb.simulasi(_pemakaian(employee, tahun - 1), k.perolehan, k.maks, k.lama, k.batas, a.minus)
    akhir = cb.tanggal_aman(tahun - 1, 12, 31)
    return max(0, cb.akrual(k.perolehan, akhir, k.maks) - baru)


def _lengkapi_bertahap(s, employee, tahun, a, kecuali, manual, per):
    """Timpa jatah dan sisa pada hasil saldo() memakai aturan bertahap."""
    tahun = int(tahun)
    awal, akhir = cb.tanggal_aman(tahun, 1, 1), cb.tanggal_aman(tahun, 12, 31)
    per = min(max(getdate(per or today()), awal), akhir)
    k = _konteks(employee, tahun, a, s.jatah, manual)
    pakai = _pemakaian(employee, tahun, kecuali)
    lama_pakai, _b, kurang = cb.simulasi(pakai, k.perolehan, k.maks, k.lama, k.batas, a.minus)
    lp, bp, _k = cb.simulasi([t for t in pakai if t <= per], k.perolehan, k.maks, k.lama, k.batas, a.minus)
    akr = cb.akrual(k.perolehan, per, k.maks)
    nanti = len([t for t in pakai if t > per])
    sisa = (k.lama - lp if per <= k.batas else 0) + akr - bp - nanti
    s.update(bertahap=1, akrual=akr, lama=k.lama, lama_terpakai=lama_pakai,
             hangus=max(0, k.lama - lama_pakai) if per > k.batas else 0, kurang=len(kurang),
             sisa=sisa if a.minus else max(0, sisa),
             tanpa_gabung=0 if tanggal_gabung(employee) else 1)
    return s


def saldo(employee, tahun, kecuali=None, jatah_override=None, manual=None, per=None):
    """_dict(jatah, terpakai, ditahan, sisa, rincian=[baris HRIS Leave Balance Item])."""
    j = int(jatah_override) if jatah_override is not None else jatah(employee, tahun)
    rincian, terpakai, ditahan = [], 0, 0
    if not employee:
        return frappe._dict(jatah=j, terpakai=0, ditahan=0, sisa=j, rincian=[])
    for c in cuti_bersama(employee, tahun):
        rincian.append({"source_type": "Cuti Bersama", "source": c.sumber, "from_date": c.dari, "to_date": c.sampai,
                        "days": c.hari, "status": c.status, "note": c.judul})
        if c.status == "Terpakai":
            terpakai += c.hari
        else:
            ditahan += c.hari
    kelompok = {}
    for h in hari_cuti(employee, tahun):
        if h.sumber == kecuali:
            continue
        kelompok.setdefault((h.sumber, h.status), []).append(h.tanggal)
    KET = {"Terpakai": "", "Ditahan": "Belum terjadi (seperti pinjam)", "Dilepas": "Ada tap / bukan Tidak Hadir; tidak memotong"}
    for (sumber, st), tgl in sorted(kelompok.items(), key=lambda kv: min(kv[1])):
        rincian.append({"source_type": "Leave Request", "source": sumber, "from_date": min(tgl), "to_date": max(tgl),
                        "days": len(tgl), "status": st, "note": KET[st]})
        if st == "Terpakai":
            terpakai += len(tgl)
        elif st == "Ditahan":
            ditahan += len(tgl)
    s = frappe._dict(jatah=j, terpakai=terpakai, ditahan=ditahan, sisa=j - terpakai - ditahan, rincian=rincian)
    a = aturan(tahun)
    return _lengkapi_bertahap(s, employee, tahun, a, kecuali, manual, per) if a else s


def habis(employee, tanggal):
    """1 bila jatah sudah habis sebelum tanggal ini (urutan menurut tanggal cuti)."""
    tgl = getdate(tanggal)
    th = tgl.year
    a = aturan(th)
    if a:
        if a.minus:
            return 0
        k = _konteks(employee, th, a)
        sisa = cb.tersedia(_pemakaian(employee, th), k.perolehan, k.maks, k.lama, k.batas, tgl)
        return 1 if sisa <= 0 else 0
    pakai = sum(c.hari for c in cuti_bersama(employee, th))
    pakai += len([h for h in hari_cuti(employee, th) if h.status in ("Terpakai", "Ditahan") and h.tanggal < tgl])
    return 1 if pakai >= jatah(employee, th) else 0


def perkiraan_hari(doc):
    return len(_tanggal_perkiraan(doc))


def _tanggal_perkiraan(doc):
    """Hari kerja yang akan memakai jatah dari satu Leave Request (tahun dari from_date)."""
    erp = frappe.db.get_value("HRIS Employee", doc.employee, "erpnext_employee")
    a = getdate(doc.from_date)
    b = min(getdate(doc.to_date), getdate("%s-12-31" % a.year))
    wh = {}
    if erp:
        for w in frappe.get_all("HRIS Working Hour", filters={"employee": erp, "work_date": ["between", [a, b]]},
                                fields=["work_date", "status"]):
            wh[getdate(w.work_date)] = w.status
    bersama = {t for c in cuti_bersama(doc.employee, a.year) for t in (c.get("tanggal") or [])}
    n, d = [], a
    while d <= b:
        st = wh.get(d)
        if d not in bersama and (st == "Tidak Hadir" or (st is None and (not erp or _hari_kerja_jadwal(erp, d)))):
            n.append(d)
        d = add_days(d, 1)
    return n


def ringkas_lr(doc):
    tahun = getdate(doc.from_date).year
    a = aturan(tahun)
    if a:
        _ringkas_bertahap(doc, tahun, a)
        return
    s = saldo(doc.employee, getdate(doc.from_date).year, kecuali=doc.name)
    doc.annual_balance_before = s.sisa
    doc.annual_balance_after = s.sisa - perkiraan_hari(doc)


def _ringkas_bertahap(doc, tahun, a):
    """Sisa dinilai pada tanggal cuti. Nilai "sesudah" negatif = jumlah hari potong gaji."""
    if not tanggal_gabung(doc.employee) and doc.status != "Ditolak":
        frappe.throw(_("Tanggal Bergabung karyawan {0} masih kosong. Lengkapi di HRIS Employee "
                       "sebelum mengajukan cuti tahunan.").format(doc.employee))
    k = _konteks(doc.employee, tahun, a)
    pakai = _pemakaian(doc.employee, tahun, kecuali=doc.name)
    baru = [getdate(t) for t in _tanggal_perkiraan(doc)]
    sebelum = cb.tersedia(pakai, k.perolehan, k.maks, k.lama, k.batas, getdate(doc.from_date), a.minus)
    kurang = lambda x: len(cb.simulasi(x, k.perolehan, k.maks, k.lama, k.batas, a.minus)[2])  # noqa: E731
    tambahan = kurang(pakai + baru) - kurang(pakai)
    doc.annual_balance_before = sebelum
    if tambahan > 0:
        doc.annual_balance_after = -tambahan
    elif baru:
        besok = add_days(max(baru), 1)
        doc.annual_balance_after = cb.tersedia(pakai + baru, k.perolehan, k.maks, k.lama, k.batas,
                                               getdate(besok), a.minus)
    else:
        doc.annual_balance_after = sebelum
