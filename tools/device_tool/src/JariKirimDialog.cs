using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Memilih jari tertentu untuk satu orang. Hanya memilih, tidak menulis apa pun.
    public class JariKirimDialog : Form
    {
        static readonly string[] Nama = { "Kelingking", "Jari manis", "Jari tengah", "Telunjuk", "Jempol",
            "Jempol", "Telunjuk", "Jari tengah", "Jari manis", "Kelingking" };
        CheckBox[] cek = new CheckBox[10];
        public List<int> Dipilih = new List<int>();

        public JariKirimDialog(string orang, List<JariKirim> ada, List<JariKirim> kini)
        {
            Text = "Pilih jari yang dikirim";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(460, 290);
            Judul(orang, 14, 12, 430);
            Judul("Tangan kiri", 14, 44, 180);
            Judul("Tangan kanan", 240, 44, 180);
            for (int i = 0; i < 5; i++)
            {
                Buat(4 - i, 14, 72 + i * 30, ada, kini);
                Buat(5 + i, 240, 72 + i * 30, ada, kini);
            }
            Button ok = Tombol("Pakai pilihan ini", 14, 150);
            ok.Click += delegate
            {
                Dipilih.Clear();
                for (int f = 0; f < 10; f++) { if (cek[f].Checked) { Dipilih.Add(f); } }
                if (Dipilih.Count == 0) { MessageBox.Show(this, "Centang minimal satu jari.", Text); return; }
                DialogResult = DialogResult.OK;
            };
            Tombol("Otomatis", 174, 130).DialogResult = DialogResult.Retry;
            Button batal = Tombol("Batal", 346, 100);
            batal.DialogResult = DialogResult.Cancel;
            CancelButton = batal;
        }

        void Judul(string teks, int x, int y, int w)
        {
            Label l = new Label();
            l.UseMnemonic = false;
            l.Text = teks;
            l.Font = new Font(Font, FontStyle.Bold);
            l.SetBounds(x, y, w, 22);
            Controls.Add(l);
        }

        void Buat(int jari, int x, int y, List<JariKirim> ada, List<JariKirim> kini)
        {
            bool punya = ada.Exists(delegate (JariKirim a) { return a.Jari == jari; });
            CheckBox c = new CheckBox();
            c.SetBounds(x, y, 200, 24);
            c.Text = Nama[jari] + (punya ? "" : " (belum ada)");
            c.Enabled = punya;
            c.Checked = punya && kini != null && kini.Exists(delegate (JariKirim a) { return a.Jari == jari; });
            cek[jari] = c;
            Controls.Add(c);
        }

        Button Tombol(string teks, int x, int w)
        {
            Button b = new Button();
            b.Text = teks;
            b.SetBounds(x, 240, w, 32);
            Controls.Add(b);
            return b;
        }
    }
}