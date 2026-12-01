using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    // Dialog kecil untuk layar Master user.
    public static class MasterDialog
    {
        // Mengembalikan nama baru, atau null bila dibatalkan.
        public static string TanyaNama(IWin32Window pemilik, string id, string awal)
        {
            using (Form f = new Form())
            {
                f.Text = "Ubah nama";
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MinimizeBox = false;
                f.MaximizeBox = false;
                f.ClientSize = new Size(420, 120);
                Label l = new Label();
                l.Text = "Nama untuk ID " + id + ":";
                l.Location = new Point(12, 12);
                l.AutoSize = true;
                TextBox t = new TextBox();
                t.Location = new Point(12, 36);
                t.Width = 396;
                t.MaxLength = MasterUbah.MaksNama;
                t.Text = awal;
                Button ok = new Button();
                ok.Text = "Simpan";
                ok.DialogResult = DialogResult.OK;
                ok.Location = new Point(228, 78);
                ok.Size = new Size(85, 28);
                Button batal = new Button();
                batal.Text = "Batal";
                batal.DialogResult = DialogResult.Cancel;
                batal.Location = new Point(323, 78);
                batal.Size = new Size(85, 28);
                f.Controls.Add(l);
                f.Controls.Add(t);
                f.Controls.Add(ok);
                f.Controls.Add(batal);
                f.AcceptButton = ok;
                f.CancelButton = batal;
                if (f.ShowDialog(pemilik) != DialogResult.OK) { return null; }
                return t.Text;
            }
        }

        static int AwalPrivilege(int? p)
        {
            if (p.HasValue && p.Value >= 0 && p.Value <= 3) { return p.Value; }
            return 0;
        }

        // Menampilkan nilai per mesin lalu meminta nama dan privilege yang dipakai. False bila dibatalkan.
        public static bool Konflik(IWin32Window pemilik, string id, List<MesinMaster> rincian, string namaAwal, int? privAwal, out string nama, out int privilege)
        {
            nama = "";
            privilege = 0;
            using (Form f = new Form())
            {
                f.Text = "Selesaikan konflik - ID " + id;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MinimizeBox = false;
                f.MaximizeBox = false;
                f.ClientSize = new Size(620, 440);

                Label l1 = new Label();
                l1.Text = "Nilai pada tiap mesin (dari snapshot user mesin):";
                l1.Location = new Point(12, 10);
                l1.AutoSize = true;

                DataGridView g = Gaya.Tabel(new string[] { "Mesin", "Nama di mesin", "Privilege" }, new int[] { 120, 260, 120 });
                g.Location = new Point(12, 32);
                g.Size = new Size(596, 190);
                foreach (MesinMaster m in rincian)
                {
                    g.Rows.Add(m.Mesin, m.Nama, DaftarMaster.NamaPrivilege(m.Privilege));
                }
                g.ClearSelection();

                Label l2 = new Label();
                l2.Text = "Nama yang dipakai (boleh diketik sendiri):";
                l2.Location = new Point(12, 236);
                l2.AutoSize = true;
                ComboBox cn = new ComboBox();
                cn.DropDownStyle = ComboBoxStyle.DropDown;
                cn.Location = new Point(12, 258);
                cn.Width = 596;
                cn.MaxLength = MasterUbah.MaksNama;
                List<string> unik = new List<string>();
                if (!string.IsNullOrEmpty(namaAwal)) { unik.Add(namaAwal); }
                foreach (MesinMaster m in rincian)
                {
                    if (m.Nama.Length > 0 && !unik.Contains(m.Nama)) { unik.Add(m.Nama); }
                }
                foreach (string s in unik) { cn.Items.Add(s); }
                cn.Text = namaAwal;

                Label l3 = new Label();
                l3.Text = "Privilege yang dipakai:";
                l3.Location = new Point(12, 296);
                l3.AutoSize = true;
                ComboBox cp = new ComboBox();
                cp.DropDownStyle = ComboBoxStyle.DropDownList;
                cp.Location = new Point(12, 318);
                cp.Width = 250;
                cp.Items.Add("0 - User");
                cp.Items.Add("1 - Enroller");
                cp.Items.Add("2 - Admin");
                cp.Items.Add("3 - Super admin");
                cp.SelectedIndex = AwalPrivilege(privAwal);

                Label l4 = new Label();
                l4.Text = "Privilege di atas 0 memberi hak mengelola mesin dan butuh peran administrator.";
                l4.Location = new Point(12, 350);
                l4.Size = new Size(596, 20);
                l4.ForeColor = Color.FromArgb(160, 60, 0);

                Button ok = new Button();
                ok.Text = "Konfirmasi";
                ok.DialogResult = DialogResult.OK;
                ok.Location = new Point(428, 398);
                ok.Size = new Size(90, 30);
                Button batal = new Button();
                batal.Text = "Batal";
                batal.DialogResult = DialogResult.Cancel;
                batal.Location = new Point(522, 398);
                batal.Size = new Size(86, 30);

                f.Controls.Add(l1);
                f.Controls.Add(g);
                f.Controls.Add(l2);
                f.Controls.Add(cn);
                f.Controls.Add(l3);
                f.Controls.Add(cp);
                f.Controls.Add(l4);
                f.Controls.Add(ok);
                f.Controls.Add(batal);
                f.AcceptButton = ok;
                f.CancelButton = batal;
                if (f.ShowDialog(pemilik) != DialogResult.OK) { return false; }
                nama = cn.Text;
                privilege = cp.SelectedIndex;
                return true;
            }
        }
    }
}