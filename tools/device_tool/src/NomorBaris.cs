using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace HrisDeviceTool
{
    // Nomor urut baris di header baris DataGridView. Nomor mengikuti baris yang tampil
    // (setelah filter dan pengurutan), jadi nomor terakhir = jumlah data yang tampil.
    public static class NomorBaris
    {
        public static void Pasang(DataGridView g)
        {
            Pasang(g, null);
        }

        // awal: selisih nomor (untuk tabel berhalaman). Contoh halaman 2 berisi 200 baris: awal mengembalikan 200.
        public static void Pasang(DataGridView g, Func<long> awal)
        {
            g.RowHeadersVisible = true;
            g.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
            g.RowHeadersWidth = 48;
            g.RowPostPaint += delegate (object o, DataGridViewRowPostPaintEventArgs e)
            {
                DataGridView gr = (DataGridView)o;
                long dasar = awal == null ? 0 : awal();
                string s = (dasar + e.RowIndex + 1).ToString(CultureInfo.InvariantCulture);
                Rectangle r = new Rectangle(e.RowBounds.Left, e.RowBounds.Top, gr.RowHeadersWidth - 6, e.RowBounds.Height);
                TextRenderer.DrawText(e.Graphics, s, gr.Font, r, SystemColors.ControlText,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
        }
    }
}