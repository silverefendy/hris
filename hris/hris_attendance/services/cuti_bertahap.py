"""Hitungan cuti bertahap. Fungsi murni (tanpa database), supaya mudah diuji."""
import calendar
from datetime import date


def tanggal_aman(tahun, bulan, hari):
    """Tanggal 30 di bulan Februari menjadi hari terakhir Februari."""
    return date(tahun, bulan, min(hari, calendar.monthrange(tahun, bulan)[1]))


def tambah_bulan(tgl, n):
    m = tgl.month - 1 + n
    return tanggal_aman(tgl.year + m // 12, m % 12 + 1, tgl.day)


def tanggal_perolehan(tahun, gabung, hari=26, masa_bulan=12):
    """Daftar tanggal dalam `tahun` saat karyawan mendapat 1 hari cuti."""
    if not gabung:
        return []
    berhak = tambah_bulan(gabung, masa_bulan)
    semua = [tanggal_aman(tahun, b, hari) for b in range(1, 13)]
    return [d for d in semua if d >= berhak]


def akrual(perolehan, per, maks):
    return min(maks, len([d for d in perolehan if d <= per]))


def simulasi(pemakaian, perolehan, maks, lama, batas, boleh_minus=False):
    """Jalankan pemakaian (satu tanggal = satu hari cuti) menurut urutan tanggal.

    Sampai `batas`, sisa lama dipakai dulu. Hari yang tidak tertutup saldo masuk `kurang`
    (potong gaji) dan TIDAK mengurangi akrual bulan berikutnya.
    Hasil: (sisa lama terpakai, akrual terpakai, daftar tanggal kurang).
    """
    lama_pakai, baru_pakai, kurang = 0, 0, []
    for t in sorted(pemakaian):
        if t <= batas and lama_pakai < lama:
            lama_pakai += 1
        elif boleh_minus or akrual(perolehan, t, maks) > baru_pakai:
            baru_pakai += 1
        else:
            kurang.append(t)
    return lama_pakai, baru_pakai, kurang


def tersedia(pemakaian, perolehan, maks, lama, batas, per, boleh_minus=False):
    """Saldo pada tanggal `per`, sesudah pemakaian yang tanggalnya sebelum `per`."""
    lp, bp, _ = simulasi([t for t in pemakaian if t < per], perolehan, maks, lama, batas, boleh_minus)
    return (lama - lp if per <= batas else 0) + akrual(perolehan, per, maks) - bp
