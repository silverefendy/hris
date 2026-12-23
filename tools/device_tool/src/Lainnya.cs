using System;
using System.Drawing;
using System.Windows.Forms;

namespace HrisDeviceTool
{
    // Tombol "More": aksi yang jarang dipakai dikumpulkan dalam satu menu.
    public static class Lainnya
    {
        public static Button Tombol(params object[] pasangan)
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.ShowImageMargin = false;
            for (int i = 0; i + 1 < pasangan.Length; i += 2)
            {
                EventHandler aksi = (EventHandler)pasangan[i + 1];
                ToolStripItem item = menu.Items.Add((string)pasangan[i]);
                item.Padding = new Padding(8, 4, 8, 4);
                item.Click += aksi;
            }
            Button b = Gaya.Tombol("More \u25BE", 90, null);
            b.Click += delegate { menu.Show(b, new Point(0, b.Height + 2)); };
            b.Disposed += delegate { menu.Dispose(); };
            return b;
        }
    }
}
