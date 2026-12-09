using System;
using System.Windows.Forms;

namespace HrisDeviceTool
{
    // Ctrl+F4 menutup dialog atau jendela anak yang sedang aktif (seperti menutup tab).
    // Jendela utama tidak ikut tertutup. Alt+F4 tidak diubah.
    public static class PintasanTutup
    {
        static bool terpasang;

        public static void Pasang()
        {
            if (terpasang) { return; }
            terpasang = true;
            Application.AddMessageFilter(new Penyaring());
        }

        sealed class Penyaring : IMessageFilter
        {
            const int WM_KEYDOWN = 0x0100;
            const int VK_F4 = 0x73;

            public bool PreFilterMessage(ref Message m)
            {
                try
                {
                    if (m.Msg == WM_KEYDOWN && (int)m.WParam == VK_F4
                        && (Control.ModifierKeys & Keys.Control) == Keys.Control
                        && (Control.ModifierKeys & Keys.Alt) != Keys.Alt)
                    {
                        Form f = Form.ActiveForm;
                        if (f != null && (f.Modal || f.Owner != null))
                        {
                            f.Close();
                            return true;
                        }
                    }
                }
                catch (Exception) { }
                return false;
            }
        }
    }
}