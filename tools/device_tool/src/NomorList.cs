using System;
using System.Globalization;
using System.Windows.Forms;

namespace HrisDeviceTool
{
    // Nomor urut untuk ListView. Kolom "No" ditambahkan di AKHIR (indeks kolom lain tidak bergeser),
    // lalu ditampilkan paling kiri lewat DisplayIndex. Hitung() dipanggil setelah isi atau urutan berubah.
    public static class NomorList
    {
        const string NamaKolom = "colNomor";

        public static void Pasang(ListView lv)
        {
            if (lv.Columns.ContainsKey(NamaKolom)) { return; }
            ColumnHeader h = lv.Columns.Add(NamaKolom, "No", 45);
            h.TextAlign = HorizontalAlignment.Right;
            try { h.DisplayIndex = 0; } catch (Exception) { }
        }

        public static void Hitung(ListView lv)
        {
            int k = lv.Columns.IndexOfKey(NamaKolom);
            if (k < 0) { return; }
            int n = 1;
            foreach (ListViewItem it in lv.Items)
            {
                while (it.SubItems.Count <= k) { it.SubItems.Add(""); }
                it.SubItems[k].Text = n.ToString(CultureInfo.InvariantCulture);
                n++;
            }
        }
    }
}