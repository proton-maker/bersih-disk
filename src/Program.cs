using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("BersihDisk")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace BersihDisk
{
    class MainForm : Form
    {
        readonly Label disk = new Label();
        readonly ListView list = new ListView();
        readonly Label status = new Label();
        readonly Button scan = new Button();
        readonly Button clean = new Button();
        bool busy;

        MainForm()
        {
            Text = "BersihDisk";
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(820, 440);
            MinimumSize = new Size(640, 380);
            StartPosition = FormStartPosition.CenterScreen;

            disk.SetBounds(12, 10, 796, 24);
            disk.Font = new Font("Segoe UI Semibold", 11f);

            list.SetBounds(12, 40, 796, 340);
            list.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            list.View = View.Details;
            list.CheckBoxes = true;
            list.FullRowSelect = true;
            list.ShowItemToolTips = true;
            list.Columns.Add("Yang dibersihkan", 330);
            list.Columns.Add("Ukuran", 90, HorizontalAlignment.Right);
            list.Columns.Add("Akibat", 350);

            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            foreach (var t in Cleaner.Targets(profile, local, windows))
            {
                if (!Directory.Exists(t.Path)) continue;
                var i = new ListViewItem(new[] { t.Name, "-", t.Effect });
                i.Tag = t;
                i.Checked = t.Default;
                i.ToolTipText = t.Path;
                list.Items.Add(i);
            }

            status.SetBounds(12, 397, 540, 24);
            status.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            status.AutoEllipsis = true;

            scan.Text = "Pindai ulang";
            scan.SetBounds(568, 392, 110, 34);
            scan.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            scan.Click += delegate { Start(false); };

            clean.Text = "Bersihkan";
            clean.SetBounds(688, 392, 120, 34);
            clean.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            clean.Click += delegate { Confirm(); };

            Controls.AddRange(new Control[] { disk, list, status, scan, clean });
            Shown += delegate { Start(false); };
            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (busy) { e.Cancel = true; status.Text = "Tunggu sampai proses selesai."; }
            };
            ShowDisk();
        }

        static string Size_(long b)
        {
            if (b >= 1L << 30) return (b / (double)(1L << 30)).ToString("0.0") + " GB";
            return (b / (double)(1L << 20)).ToString("0") + " MB";
        }

        void ShowDisk()
        {
            var d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
            disk.Text = "Disk " + d.Name + "  kosong " + Size_(d.AvailableFreeSpace) + " dari " + Size_(d.TotalSize);
        }

        void Confirm()
        {
            var names = "";
            foreach (ListViewItem i in list.CheckedItems)
                names += "\n- " + i.Text + " (" + i.SubItems[1].Text + ")";
            if (names == "") { status.Text = "Belum ada yang dicentang."; return; }

            var answer = MessageBox.Show(this,
                "Hapus permanen isi berikut? Tidak bisa dibatalkan.\n" + names,
                "Konfirmasi", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer == DialogResult.Yes) Start(true);
        }

        void Start(bool delete)
        {
            if (busy) return;
            var items = new List<ListViewItem>();
            var targets = new List<Target>();
            foreach (ListViewItem i in list.Items)
            {
                if (delete && !i.Checked) continue;
                items.Add(i);
                targets.Add((Target)i.Tag);
            }

            busy = true;
            scan.Enabled = clean.Enabled = list.Enabled = false;
            long total = 0;
            int skipped = 0;

            var w = new BackgroundWorker();
            w.WorkerReportsProgress = true;
            w.DoWork += delegate
            {
                for (int n = 0; n < targets.Count; n++)
                {
                    w.ReportProgress(n, null);
                    var r = Cleaner.Run(targets[n], delete);
                    total += r.Bytes;
                    skipped += r.Skipped;
                    w.ReportProgress(n, r);
                }
            };
            w.ProgressChanged += delegate(object s, ProgressChangedEventArgs e)
            {
                var r = (Result)e.UserState;
                var item = items[e.ProgressPercentage];
                if (r == null) status.Text = (delete ? "Membersihkan: " : "Memindai: ") + item.Text;
                else item.SubItems[1].Text = delete ? "-" + Size_(r.Bytes) : Size_(r.Bytes);
            };
            w.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
            {
                busy = false;
                scan.Enabled = clean.Enabled = list.Enabled = true;
                ShowDisk();
                if (e.Error != null) status.Text = "Gagal: " + e.Error.Message;
                else if (delete) status.Text = "Selesai. Terhapus " + Size_(total) + ", dilewati " + skipped + " item (dipakai / tanpa izin).";
                else status.Text = "Bisa dibersihkan sampai " + Size_(total) + ". Centang lalu klik Bersihkan.";
            };
            w.RunWorkerAsync();
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
