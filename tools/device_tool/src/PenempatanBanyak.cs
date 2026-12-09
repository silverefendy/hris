using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;
using HrisDeviceTool.Data;

namespace HrisDeviceTool
{
    public class HasilBanyak
    {
        public int Ditambah;
        public int Duplikat;
    }

    // Tambah aturan penempatan banyak sekaligus: satu aturan per kombinasi nilai x mesin.
    // Duplikat dilewati. Tidak mengubah skema. Tidak menyentuh mesin.
    public static class PenempatanBanyak
    {
        public const string PesanDuplikat = "Aturan yang sama sudah ada.";

        public static List<string> PecahId(string teks)
        {
            List<string> hasil = new List<string>();
            HashSet<string> lihat = new HashSet<string>();
            if (teks == null) { return hasil; }
            string[] bagian = teks.Split(new char[] { ',', ';', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string b in bagian)
            {
                string s = b.Trim();
                if (s.Length > 0 && lihat.Add(s)) { hasil.Add(s); }
            }
            return hasil;
        }

        // Mengembalikan "" bila selesai, atau pesan galat. Duplikat bukan galat.
        public static string Terapkan(SQLiteConnection c, string tipe, List<string> nilai, List<string> mesin,
            bool subIkut, string pengguna, string peran, HasilBanyak h)
        {
            if (nilai == null || nilai.Count == 0 || mesin == null || mesin.Count == 0) { return "Tidak ada kombinasi untuk disimpan."; }
            foreach (string n in nilai)
            {
                foreach (string m in mesin)
                {
                    string r = PenempatanDb.Tambah(c, tipe, n, m, subIkut, pengguna, peran) ?? "";
                    if (r.Length == 0) { h.Ditambah++; }
                    else if (r == PesanDuplikat) { h.Duplikat++; }
                    else { return "Berhenti pada " + n + " -> " + m + ": " + r + " (sudah ditambah " + h.Ditambah + ")."; }
                }
            }
            return "";
        }
    }

    public class PenempatanBanyakDialog : Form
    {
        ComboBox cmbTipe = new ComboBox();
        CheckedListBox clbNilai = new CheckedListBox();
        TextBox txtId = new TextBox();
        CheckedListBox clbMesin = new CheckedListBox();
        CheckBox chkSub = new CheckBox();
        Label lblNilai = new Label();
        Label lblBantu = new Label();
        List<string> daftarDept;

        public string Tipe = "";
        public List<string> NilaiList = new List<string>();
        public List<string> MesinList = new List<string>();
        public bool SubIkut = true;

        public PenempatanBanyakDialog(List<string> departments, List<string> mesinList)
        {
            daftarDept = departments ?? new List<string>();
            Text = "Tambah aturan penempatan (pilih banyak)";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 530);

            Label l1 = new Label();
            l1.Text = "Tipe";
            l1.AutoSize = true;
            l1.Location = new Point(12, 18);
            cmbTipe.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTipe.Items.AddRange(new object[] { "department", "orang", "kecuali" });
            cmbTipe.Location = new Point(130, 14);
            cmbTipe.Width = 200;

            lblNilai.AutoSize = true;
            lblNilai.Location = new Point(12, 52);

            clbNilai.Location = new Point(130, 48);
            clbNilai.Size = new Size(410, 150);
            clbNilai.CheckOnClick = true;
            foreach (string d in daftarDept) { clbNilai.Items.Add(d); }

            txtId.Location = new Point(130, 48);
            txtId.Size = new Size(410, 150);
            txtId.Multiline = true;
            txtId.ScrollBars = ScrollBars.Vertical;
            txtId.Visible = false;

            Label l3 = new Label();
            l3.Text = "Mesin";
            l3.AutoSize = true;
            l3.Location = new Point(12, 212);
            clbMesin.Location = new Point(130, 208);
            clbMesin.Size = new Size(410, 130);
            clbMesin.CheckOnClick = true;
            clbMesin.Items.Add("* (semua mesin)");
            if (mesinList != null) { foreach (string m in mesinList) { clbMesin.Items.Add(m); } }

            chkSub.Text = "Sub-department ikut";
            chkSub.Checked = true;
            chkSub.AutoSize = true;
            chkSub.Location = new Point(130, 346);

            lblBantu.AutoSize = false;
            lblBantu.Location = new Point(12, 378);
            lblBantu.Size = new Size(528, 90);

            Button ok = new Button();
            ok.Text = "Simpan";
            ok.Size = new Size(100, 30);
            ok.Location = new Point(330, 486);
            ok.Click += delegate { Simpan(); };
            Button batal = new Button();
            batal.Text = "Batal";
            batal.Size = new Size(100, 30);
            batal.Location = new Point(440, 486);
            batal.DialogResult = DialogResult.Cancel;

            Controls.Add(l1);
            Controls.Add(cmbTipe);
            Controls.Add(lblNilai);
            Controls.Add(clbNilai);
            Controls.Add(txtId);
            Controls.Add(l3);
            Controls.Add(clbMesin);
            Controls.Add(chkSub);
            Controls.Add(lblBantu);
            Controls.Add(ok);
            Controls.Add(batal);
            AcceptButton = ok;
            CancelButton = batal;

            cmbTipe.SelectedIndexChanged += delegate { Segarkan(); };
            cmbTipe.SelectedIndex = 0;
        }

        void Segarkan()
        {
            string tipe = Convert.ToString(cmbTipe.SelectedItem);
            if (tipe == "department")
            {
                clbNilai.Visible = true;
                txtId.Visible = false;
                lblNilai.Text = "Department";
                chkSub.Enabled = true;
                lblBantu.Text = "Setiap department yang dicentang digabung dengan setiap mesin yang dicentang (satu aturan per kombinasi). Duplikat dilewati.";
            }
            else
            {
                clbNilai.Visible = false;
                txtId.Visible = true;
                lblNilai.Text = "ID";
                chkSub.Enabled = false;
                if (tipe == "orang") { lblBantu.Text = "Ketik satu atau banyak ID, atau * untuk semua orang. Setiap ID digabung dengan setiap mesin yang dicentang. Pisahkan ID dengan koma, spasi, atau baris baru."; }
                else { lblBantu.Text = "Mengeluarkan ID dari mesin yang dicentang, walaupun aturan lain memasukkannya."; }
            }
        }

        void Simpan()
        {
            string tipe = Convert.ToString(cmbTipe.SelectedItem);
            List<string> nilai = new List<string>();
            if (tipe == "department")
            {
                foreach (object o in clbNilai.CheckedItems) { nilai.Add(Convert.ToString(o)); }
            }
            else
            {
                nilai = PenempatanBanyak.PecahId(txtId.Text);
            }

            List<string> mesin = new List<string>();
            if (clbMesin.GetItemChecked(0)) { mesin.Add("*"); }
            else
            {
                for (int i = 1; i < clbMesin.Items.Count; i++)
                {
                    if (clbMesin.GetItemChecked(i)) { mesin.Add(Convert.ToString(clbMesin.Items[i])); }
                }
            }

            if (nilai.Count == 0)
            {
                MessageBox.Show(this, "Department atau ID belum diisi.", "Penempatan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (mesin.Count == 0)
            {
                MessageBox.Show(this, "Pilih minimal satu mesin, atau * (semua mesin).", "Penempatan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int kombinasi = nilai.Count * mesin.Count;
            if (kombinasi > 50)
            {
                if (MessageBox.Show(this, "Ini akan membuat sampai " + kombinasi + " aturan (" + nilai.Count + " x " + mesin.Count + "). Lanjutkan?",
                    "Penempatan", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) { return; }
            }

            Tipe = tipe;
            NilaiList = nilai;
            MesinList = mesin;
            SubIkut = chkSub.Enabled && chkSub.Checked;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}