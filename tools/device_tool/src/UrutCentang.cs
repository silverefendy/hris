using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace HrisDeviceTool
{
    // Kolom "No" dan pengurutan lewat klik judul kolom. Klik "No": yang dicentang naik ke atas,
    // sehingga nomor baris tercentang paling bawah = jumlah yang dicentang.
    public static class UrutCentang
    {
        public static bool Sibuk; public static void Pasang(ListView lv)
        {
            NomorList.Pasang(lv);
            int terakhir = -1;
            bool naik = true;
            lv.ColumnClick += delegate (object o, ColumnClickEventArgs e)
            {
                if (lv.Columns[e.Column].Name == "colNomor") { terakhir = -1; CentangDiAtas(lv); return; }
                naik = terakhir == e.Column ? !naik : true;
                terakhir = e.Column;
                int kolom = e.Column;
                int arah = naik ? 1 : -1;
                Urut(lv, delegate (ListViewItem a, ListViewItem b) { return arah * Banding(Teks(a, kolom), Teks(b, kolom)); });
            };
        }

        public static void CentangDiAtas(ListView lv)
        {
            Urut(lv, delegate (ListViewItem a, ListViewItem b)
            {
                if (a.Checked != b.Checked) { return a.Checked ? -1 : 1; }
                return Banding(a.Text, b.Text);
            });
        }

        static string Teks(ListViewItem it, int k)
        {
            return k < it.SubItems.Count ? it.SubItems[k].Text : "";
        }

        static int Banding(string a, string b)
        {
            long x, y;
            if (long.TryParse(a, out x) && long.TryParse(b, out y)) { return x.CompareTo(y); }
            return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
        }

        static void Urut(ListView lv, Comparison<ListViewItem> banding)
        {
            List<ListViewItem> l = new List<ListViewItem>();
            foreach (ListViewItem it in lv.Items) { l.Add(it); }
            l.Sort(banding);
            Sibuk = true; lv.BeginUpdate();
            lv.Items.Clear();
            lv.Items.AddRange(l.ToArray());
            NomorList.Hitung(lv);
            lv.EndUpdate(); Sibuk = false;
        }
    }
}