using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    public class PilihJariForm : Form
    {
        ListView lv = new ListView();
        Label lbl = new Label();
        bool sudahCadang;

        public PilihJariForm()
        {
            Text = "Pilih jari berbeda";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(820, 460);
            MinimumSize = new Size(640, 360);
            Padding = new Padding(8);

            lbl.Dock = DockStyle.Top;
            lbl.Height = 40;

            lv.Dock = DockStyle.Fill;
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.MultiSelect = false;
            lv.HideSelection = false;
            lv.Columns.Add("ID", 70);
            lv.Columns.Add("Nama", 200);
            lv.Columns.Add("Jari ke", 60);
            lv.Columns.Add("Mesin", 150);
            lv.Columns.Add("Isi", 50);
            lv.Columns.Add("Diambil", 140);
            lv.Columns.Add("Master", 90);

            FlowLayoutPanel bawah = new FlowLayoutPanel();
            bawah.Dock = DockStyle.Bottom;
            bawah.Height = 40;
            bawah.FlowDirection = FlowDirection.RightToLeft;
            bawah.Controls.Add(Gaya.Tombol("Tutup", 100, delegate { Close(); }));
            bawah.Controls.Add(Gaya.Tombol("Jadikan master...", 160, delegate { Jadikan(); }));

            Controls.Add(lv);
            Controls.Add(lbl);
            Controls.Add(bawah);
            Shown += delegate { Muat(); };
        }

        void Galat(string s) { MessageBox.Show(this, s, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }

        void Muat()
        {
            try
            {
                using (SQLiteConnection c = HdtDatabase.Buka(HdtDatabase.BerkasDefault()))
                {
                    byte[] kunci = Brankas.Buka(c);
                    if (kunci == null) { Close(); return; }
                    Cursor = Cursors.WaitCursor;
                    List<VarianJari> daftar = PilihJari.Daftar(c, TemplateMaster.Hitung(c, kunci));
                    lv.Items.Clear();
                    Dictionary<string, bool> belum = new Dictionary<string, bool>();
                    bool selang = false;
                    string grup = "";
                    List<string> isi = new List<string>();
                    foreach (VarianJari v in daftar)
                    {
                        string k = v.Id + "|" + v.Jari;
                        if (k != grup) { grup = k; selang = !selang; isi.Clear(); }
                        if (!isi.Contains(v.Hash)) { isi.Add(v.Hash); }
                        string huruf = ((char)('A' + Math.Min(isi.IndexOf(v.Hash), 25))).ToString();
                        if (!v.Selesai) { belum[k] = true; }
                        ListViewItem it = new ListViewItem(new string[] { v.Id, v.Nama, v.Jari.ToString(), v.Mesin, huruf, v.Diambil, v.DipakaiMaster ? "dipakai" : "" });
                        it.Tag = v;
                        if (selang) { it.BackColor = Color.FromArgb(238, 244, 251); }
                        lv.Items.Add(it);
                    }
                    lbl.Text = daftar.Count == 0 ? "Tidak ada jari yang berbeda antar mesin."
                        : "Belum dipilih: " + belum.Count + " jari. Pilih satu baris (mesin yang jarinya paling dipercaya), lalu Jadikan master. Huruf Isi yang sama = jarinya sama.\r\nHanya master di database yang berubah. Mesin tidak disentuh.";
                }
            }
            catch (Exception ex) { Galat("Gagal membaca: " + ex.Message); }
            finally { Cursor = Cursors.Default; }
        }

        void Jadikan()
        {
            if (!Peran.Boleh("OnPilihJari")) { return; }
            if (lv.SelectedItems.Count == 0) { Galat("Pilih satu baris dulu."); return; }
            VarianJari v = (VarianJari)lv.SelectedItems[0].Tag;
            if (v.DipakaiMaster) { MessageBox.Show(this, "Baris ini sudah dipakai master.", Text); return; }
            if (MessageBox.Show(this, "Jadikan jari ke " + v.Jari + " dari mesin " + v.Mesin + " sebagai master ID " + v.Id + " (" + v.Nama + ")?"
                + (v.Selesai ? "\r\n\r\nJari master yang sekarang akan diganti." : ""), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { return; }
            try
            {
                string berkas = HdtDatabase.BerkasDefault();
                using (SQLiteConnection c = HdtDatabase.Buka(berkas))
                {
                    byte[] kunci = Brankas.Buka(c);
                    if (kunci == null) { return; }
                    if (!sudahCadang)
                    {
                        HdtDatabase.Cadangkan(c, Path.Combine(Path.GetDirectoryName(berkas), "hdt_sebelum_pilih_jari_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".sqlite"));
                        sudahCadang = true;
                    }
                    PilihJari.Jadikan(c, kunci, v.Id, v.Jari, v.Mesin, Environment.UserName + "@" + Environment.MachineName, Peran.NamaAktif);
                }
                AuditLog.Kat = "sidik-jari";
                AuditLog.Tulis(Text, "ID " + v.Id + " jari " + v.Jari + " dari " + v.Mesin);
                Muat();
            }
            catch (Exception ex) { Galat("Gagal: " + ex.Message); }
        }
    }
}
