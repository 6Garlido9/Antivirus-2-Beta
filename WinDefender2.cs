using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace WinDefender2V1
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { Application.Run(new MainForm()); }
            catch (Exception ex)
            {
                string log = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "startup-error.txt");
                try { File.WriteAllText(log, ex.ToString()); } catch { }
                MessageBox.Show("Win Defender 2 could not start. Details were saved to startup-error.txt.\r\n\r\n" + ex.Message,
                    "Startup error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    sealed class MainForm : Form
    {
        readonly Color bg = Color.FromArgb(15, 20, 28);
        readonly Color panel = Color.FromArgb(23, 30, 40);
        readonly Color mint = Color.FromArgb(141, 231, 208);
        readonly Color text = Color.FromArgb(239, 244, 249);
        readonly Color muted = Color.FromArgb(151, 164, 181);
        readonly Label pickedName = new Label();
        readonly Label databaseStatus = new Label();
        readonly Button browseButton = new Button();
        readonly Button repairButton = new Button();
        readonly Button onlineButton = new Button();
        readonly Button hashButton = new Button();
        readonly Button engineButton = new Button();
        readonly Button selfTestButton = new Button();
        readonly TextBox results = new TextBox();
        readonly BackgroundWorker hashWorker = new BackgroundWorker();
        readonly BackgroundWorker engineWorker = new BackgroundWorker();
        string selectedPath;
        string lastSha256;
        readonly string signaturesRoot;

        public MainForm()
        {
            Text = "Win Defender 2 — V1.0";
            Size = new Size(1080, 750);
            MinimumSize = new Size(1000, 680);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = bg;
            ForeColor = text;
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            signaturesRoot = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Signatures");

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(28), ColumnCount = 2, RowCount = 1, BackColor = bg };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
            Controls.Add(root);

            var main = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, BackColor = bg };
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 98));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 106));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            root.Controls.Add(main, 0, 0);

            var header = new Panel { Dock = DockStyle.Fill };
            header.Controls.Add(new Label { Text = "✳", ForeColor = mint, BackColor = Color.FromArgb(33, 54, 55), Font = new Font("Segoe UI", 19, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(0, 2, 36, 36) });
            header.Controls.Add(new Label { Text = "WIN DEFENDER 2", ForeColor = text, Font = new Font("Segoe UI", 10, FontStyle.Bold), Location = new Point(48, 12), AutoSize = true });
            header.Controls.Add(new Label { Text = "LOCAL REVIEW · V1.0", ForeColor = mint, Font = new Font("Segoe UI", 8, FontStyle.Bold), Location = new Point(190, 14), AutoSize = true });
            main.Controls.Add(header, 0, 0);

            var intro = new Panel { Dock = DockStyle.Fill };
            intro.Controls.Add(new Label { Text = "YOUR FILE. YOUR CALL.", ForeColor = mint, Font = new Font("Segoe UI", 8, FontStyle.Bold), Location = new Point(1, 0), AutoSize = true });
            intro.Controls.Add(new Label { Text = "Inspect a file locally.", ForeColor = text, Font = new Font("Segoe UI Semibold", 21), Location = new Point(0, 22), AutoSize = true });
            intro.Controls.Add(new Label { Text = "The selected file is read, not executed or uploaded. No automatic cleanup.", ForeColor = muted, Font = new Font("Segoe UI", 9.5f), Location = new Point(2, 63), AutoSize = true });
            main.Controls.Add(intro, 0, 1);

            var choose = Card();
            choose.Controls.Add(new Label { Text = "CHOOSE A FILE TO REVIEW", ForeColor = muted, Font = new Font("Segoe UI", 8, FontStyle.Bold), Location = new Point(18, 14), AutoSize = true });
            pickedName.Text = "No file selected";
            pickedName.ForeColor = text;
            pickedName.Location = new Point(18, 42);
            pickedName.Size = new Size(460, 24);
            pickedName.AutoEllipsis = true;
            choose.Controls.Add(pickedName);
            browseButton.Text = "Choose file  +";
            StyleButton(browseButton, mint, Color.FromArgb(17, 31, 29));
            browseButton.Location = new Point(18, 77);
            browseButton.Size = new Size(135, 40);
            browseButton.Click += (s, e) => ChooseFile();
            choose.Controls.Add(browseButton);
            hashButton.Text = "Hash signature";
            hashButton.Location = new Point(165, 77);
            hashButton.Size = new Size(145, 40);
            StyleButton(hashButton, Color.FromArgb(42, 56, 68), text);
            hashButton.Click += (s, e) => Scan();
            choose.Controls.Add(hashButton);
            engineButton.Text = "Deep local scan";
            engineButton.Location = new Point(322, 77);
            engineButton.Size = new Size(145, 40);
            StyleButton(engineButton, Color.FromArgb(35, 75, 66), mint);
            engineButton.Click += (s, e) => ScanWithKicomAV();
            choose.Controls.Add(engineButton);
            onlineButton.Text = "Search hash online";
            onlineButton.Location = new Point(479, 77);
            onlineButton.Size = new Size(150, 40);
            StyleButton(onlineButton, Color.FromArgb(42, 56, 68), text);
            onlineButton.Enabled = false;
            onlineButton.Click += (s, e) => SearchHashOnline();
            choose.Controls.Add(onlineButton);
            hashWorker.DoWork += (s, e) => e.Result = BuildQuickCheck((string)e.Argument);
            hashWorker.RunWorkerCompleted += (s, e) =>
            {
                if (e.Error != null)
                {
                    lastSha256 = null;
                    results.Text = "Quick hash check failed:\r\n" + e.Error.Message;
                }
                else
                {
                    HashOutcome outcome = (HashOutcome)e.Result;
                    lastSha256 = outcome.Sha256;
                    results.Text = outcome.Text;
                }
                SetScanControlsEnabled(true);
            };
            engineWorker.DoWork += (s, e) => e.Result = InvokeKicomAV((EngineRequest)e.Argument);
            engineWorker.RunWorkerCompleted += (s, e) =>
            {
                results.Text = e.Error == null ? (string)e.Result : "KicomAV scan failed:\r\n" + e.Error.Message;
                SetScanControlsEnabled(true);
            };
            main.Controls.Add(choose, 0, 2);

            main.Controls.Add(new Label { Text = "SCAN NOTES", ForeColor = muted, Font = new Font("Segoe UI", 8, FontStyle.Bold), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 3);
            var resultCard = Card();
            results.Dock = DockStyle.Fill;
            results.Multiline = true;
            results.ReadOnly = true;
            results.ScrollBars = ScrollBars.Vertical;
            results.BorderStyle = BorderStyle.None;
            results.BackColor = panel;
            results.ForeColor = text;
            results.Font = new Font("Consolas", 9);
            results.Padding = new Padding(12);
            results.Text = "Choose a file for a quick whole-file hash check or a deeper local scan. A clean result is not proof of safety.";
            resultCard.Controls.Add(results);
            main.Controls.Add(resultCard, 0, 4);

            var dbCard = Card();
            dbCard.Controls.Add(new Label { Text = "LOCAL SIGNATURE SNAPSHOT", ForeColor = mint, Font = new Font("Segoe UI", 8, FontStyle.Bold), Location = new Point(16, 10), AutoSize = true });
            databaseStatus.Text = "Checking signature files...";
            databaseStatus.ForeColor = muted;
            databaseStatus.Location = new Point(16, 34);
            databaseStatus.Size = new Size(440, 50);
            dbCard.Controls.Add(databaseStatus);
            repairButton.Text = "Update local checksum";
            repairButton.Location = new Point(470, 32);
            repairButton.Size = new Size(165, 34);
            StyleButton(repairButton, Color.FromArgb(42, 56, 68), text);
            repairButton.Click += (s, e) => RepairDatabase();
            repairButton.Enabled = false;
            dbCard.Controls.Add(repairButton);
            selfTestButton.Text = "Run harmless self-test";
            selfTestButton.Location = new Point(470, 71);
            selfTestButton.Size = new Size(165, 26);
            StyleButton(selfTestButton, Color.FromArgb(35, 75, 66), mint);
            selfTestButton.Click += (s, e) => RunSelfTest();
            dbCard.Controls.Add(selfTestButton);
            main.Controls.Add(dbCard, 0, 5);

            main.Controls.Add(new Label { Text = "No automatic cleanup · Offline signature snapshot · A no-match result is not proof of safety", ForeColor = muted, Font = new Font("Segoe UI", 8), TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, 6);

            var side = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 0, 8, 0), Margin = new Padding(28, 22, 0, 0) };
            root.Controls.Add(side, 1, 0);
            side.Controls.Add(new Label { Text = "I’ll look,\nnot touch.", ForeColor = Color.FromArgb(211, 231, 225), BackColor = panel, Font = new Font("Segoe UI", 9), TextAlign = ContentAlignment.MiddleCenter, Size = new Size(128, 54), Location = new Point(48, 8) });
            side.Controls.Add(new Mascot { Size = new Size(170, 195), BackColor = Color.Transparent, Location = new Point(28, 74) });
            side.Controls.Add(new Label { Text = "WHAT V1.0 CHECKS", ForeColor = mint, Font = new Font("Segoe UI", 8, FontStyle.Bold), Location = new Point(0, 286), Size = new Size(230, 22) });
            side.Controls.Add(new Label { Text = "• Whole-file hash entries\r\n• Local KicomAV scan engine\r\n• Bundled YARA rules\r\n• Read-only self-test", ForeColor = muted, Font = new Font("Segoe UI", 9), Location = new Point(0, 316), Size = new Size(235, 105) });
            side.Controls.Add(new Label { Text = "Scans run as your Windows user, not in an isolated sandbox. A no-match result does not prove a file is safe.", ForeColor = Color.FromArgb(220, 187, 124), Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(0, 438), Size = new Size(238, 92) });

            RefreshDatabaseStatus();
        }

        Panel Card() { return new Panel { Dock = DockStyle.Fill, BackColor = panel }; }

        Button MakeButton(string label, Color back, Color fore)
        {
            var b = new Button { Text = label };
            StyleButton(b, back, fore);
            return b;
        }

        void StyleButton(Button b, Color back, Color fore)
        {
            b.BackColor = back;
            b.ForeColor = fore;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Color.FromArgb(72, 90, 103);
            b.FlatAppearance.BorderSize = 1;
            b.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
        }

        void ChooseFile()
        {
            using (var d = new OpenFileDialog { Title = "Choose a file to inspect", CheckFileExists = true, Multiselect = false })
            {
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    selectedPath = d.FileName;
                    lastSha256 = null;
                    onlineButton.Enabled = false;
                    pickedName.Text = Path.GetFileName(selectedPath);
                    results.Text = "Ready. Choose Hash signature or Deep local scan.";
                }
            }
        }

        void Scan()
        {
            if (String.IsNullOrEmpty(selectedPath) || !File.Exists(selectedPath))
            {
                results.Text = "Choose a file first.";
                return;
            }
            if (hashWorker.IsBusy || engineWorker.IsBusy) return;
            SetScanControlsEnabled(false);
            lastSha256 = null;
            results.Text = "Computing SHA-256 and MD5, then checking the local whole-file list...";
            hashWorker.RunWorkerAsync(selectedPath);
        }

        HashOutcome BuildQuickCheck(string path)
        {
            var info = new FileInfo(path);
            string sha256;
            string md5;
            using (var stream = File.OpenRead(path))
            using (var sha = SHA256.Create()) sha256 = Hex(sha.ComputeHash(stream));
            using (var stream = File.OpenRead(path))
            using (var hash = MD5.Create()) md5 = Hex(hash.ComputeHash(stream));

            var signatures = LoadFullFileSignatures();
            string key = info.Length.ToString(CultureInfo.InvariantCulture) + ":" + md5;
            List<string> names;
            bool found = signatures.TryGetValue(key, out names);

            var sb = new StringBuilder();
            sb.AppendLine(signatures.Count == 0 ? "NO WHOLE-FILE DATABASE INSTALLED" : (found ? "KNOWN WHOLE-FILE HASH MATCH" : "NO WHOLE-FILE HASH MATCH"));
            sb.AppendLine(signatures.Count == 0 ? "No local whole-file signatures were available." : "This checks exact size and MD5 only. No-match is not a safety verdict.");
            sb.AppendLine();
            sb.AppendLine("Name: " + info.Name);
            sb.AppendLine("Size: " + info.Length.ToString("N0") + " bytes");
            sb.AppendLine("MD5: " + md5);
            sb.AppendLine("SHA-256: " + sha256);
            sb.AppendLine("Local whole-file entries: " + CountSignatureEntries(signatures).ToString("N0"));
            if (found)
            {
                sb.AppendLine();
                sb.AppendLine("Signature names:");
                foreach (string name in names.Distinct()) sb.AppendLine("• " + name);
            }
            sb.AppendLine();
            sb.AppendLine("Scope: exact whole-file entries from two local .mdb files. This does not run the deep scanner or inspect file sections.");
            sb.AppendLine("Online lookup sends the SHA-256 hash to VirusTotal, not the file. The public query may be stored there.");
            return new HashOutcome(sha256, sb.ToString());
        }

        void SetScanControlsEnabled(bool enabled)
        {
            browseButton.Enabled = enabled;
            hashButton.Enabled = enabled;
            engineButton.Enabled = enabled;
            selfTestButton.Enabled = enabled;
            onlineButton.Enabled = enabled && !String.IsNullOrEmpty(lastSha256);
            if (enabled) RefreshDatabaseStatus();
            else repairButton.Enabled = false;
        }

        void SearchHashOnline()
        {
            if (String.IsNullOrEmpty(lastSha256))
            {
                MessageBox.Show(this, "Check a file first so its SHA-256 is available.", "No hash yet", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show(this, "This sends only the SHA-256 hash to VirusTotal, not the file bytes. The public hash query may be stored by the service. Continue?", "Public hash lookup", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                string url = "https://www.virustotal.com/gui/file/" + lastSha256;
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not open the public hash report:\r\n" + ex.Message, "Browser error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void ScanWithKicomAV()
        {
            if (String.IsNullOrEmpty(selectedPath) || !File.Exists(selectedPath))
            {
                results.Text = "Choose a file first.";
                return;
            }
            if (hashWorker.IsBusy || engineWorker.IsBusy) return;
            string python = FindPython();
            string worker = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Engine", "scan_worker.py");
            if (String.IsNullOrEmpty(python) || !File.Exists(worker))
            {
                results.Text = "The local scan engine is not ready. See README.txt for the bundled Python setup details.\r\n\r\nThe selected file was not scanned.";
                return;
            }
            SetScanControlsEnabled(false);
            results.Text = "Deep local scan running... The file is read by the KicomAV-derived engine under your Windows account. No cleanup or signature updates are enabled. Archive parsing may use temporary files.";
            engineWorker.RunWorkerAsync(new EngineRequest(python, worker, selectedPath));
        }

        void RunSelfTest()
        {
            if (hashWorker.IsBusy || engineWorker.IsBusy) return;
            string python = FindPython();
            string worker = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Engine", "scan_worker.py");
            if (String.IsNullOrEmpty(python) || !File.Exists(worker))
            {
                results.Text = "The local scan engine is not ready. Check the bundled Python environment in Engine.";
                return;
            }
            SetScanControlsEnabled(false);
            results.Text = "Running the harmless local self-test. It creates a temporary marker text file, checks the local YARA path and verifies the offline/read-only guards, then removes the temporary file.";
            engineWorker.RunWorkerAsync(new EngineRequest(python, worker, null, true));
        }

        string FindPython()
        {
            string local = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Engine", ".venv", "Scripts", "python.exe");
            if (File.Exists(local)) return local;
            string path = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string part in path.Split(Path.PathSeparator))
            {
                if (String.IsNullOrWhiteSpace(part)) continue;
                string candidate = Path.Combine(part.Trim().Trim('"'), "python.exe");
                if (File.Exists(candidate)) return candidate;
            }
            return null;
        }

        string InvokeKicomAV(EngineRequest request)
        {
            string workerArguments = request.SelfTest
                ? "\"" + request.WorkerPath + "\" --selftest"
                : "\"" + request.WorkerPath + "\" " + Convert.ToBase64String(Encoding.UTF8.GetBytes(request.TargetPath));
            var start = new ProcessStartInfo(request.PythonPath, workerArguments);
            start.UseShellExecute = false;
            start.CreateNoWindow = true;
            start.RedirectStandardOutput = true;
            start.RedirectStandardError = true;
            start.WorkingDirectory = Path.GetDirectoryName(request.WorkerPath);
            using (Process process = new Process())
            {
                process.StartInfo = start;
                var output = new StringBuilder();
                var errorOutput = new StringBuilder();
                process.OutputDataReceived += (s, e) => { if (e.Data != null) AppendLimited(output, e.Data); };
                process.ErrorDataReceived += (s, e) => { if (e.Data != null) AppendLimited(errorOutput, e.Data); };
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                if (!process.WaitForExit(600000))
                {
                    try { process.Kill(); } catch { }
                    return "Local scan timed out after 10 minutes. No automatic cleanup was performed.";
                }
                process.WaitForExit();
                string outputText = output.ToString();
                string[] lines = outputText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                string record = lines.Reverse().FirstOrDefault(line => line.StartsWith("DETECTED\t", StringComparison.Ordinal) || line.StartsWith("NO_DETECTION\t", StringComparison.Ordinal) || line.StartsWith("SELFTEST_OK\t", StringComparison.Ordinal) || line.StartsWith("SELFTEST_FAIL\t", StringComparison.Ordinal) || line.StartsWith("ERROR\t", StringComparison.Ordinal));
                if (String.IsNullOrEmpty(record)) return "Local scan returned no structured result.\r\n" + errorOutput.ToString();
                string[] fields = record.Split(new[] { '\t' }, 2);
                string detail = "";
                try { if (fields.Length > 1) detail = Encoding.UTF8.GetString(Convert.FromBase64String(fields[1])); }
                catch { detail = "The worker returned malformed result details."; }
                if (fields[0] == "SELFTEST_OK") return "SELF-TEST PASSED\r\n\r\n" + detail + "\r\n\r\nThis verifies the local YARA scan path and WD2's offline/read-only guards. It is not a malware detection coverage test.";
                if (fields[0] == "SELFTEST_FAIL") return "SELF-TEST FAILED\r\n\r\n" + detail + "\r\n\r\nCheck the bundled engine files and local rules.";
                if (fields[0] == "DETECTED") return "LOCAL ENGINE DETECTED A MATCH\r\n\r\n" + detail + "\r\n\r\nNo automatic cleanup was performed.";
                if (fields[0] == "NO_DETECTION") return "LOCAL ENGINE FOUND NO MATCH\r\n\r\n" + detail + "\r\n\r\nKeep Microsoft Defender enabled.";
                if (fields[0] == "ERROR") return "Local scan error:\r\n" + detail + (errorOutput.Length == 0 ? "" : "\r\n\r\n" + errorOutput.ToString());
                return "Local scan returned an unrecognized result.\r\n" + outputText;
            }
        }

        static void AppendLimited(StringBuilder target, string line)
        {
            const int limit = 65536;
            if (target.Length >= limit) return;
            int remaining = limit - target.Length;
            if (line.Length > remaining) line = line.Substring(0, remaining);
            target.AppendLine(line);
        }

        Dictionary<string, List<string>> LoadFullFileSignatures()
        {
            var table = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in new[] { Path.Combine(signaturesRoot, "db", "adware.mdb"), Path.Combine(signaturesRoot, "db", "emalware.mdb") })
            {
                if (!File.Exists(file)) continue;
                foreach (string raw in File.ReadLines(file, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                    string[] parts = line.Split(new[] { ':' }, 3);
                    long size;
                    if (parts.Length < 3 || !Int64.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out size)) continue;
                    string digest = parts[1].Trim().ToLowerInvariant();
                    if (digest.Length != 32 || !digest.All(IsHex)) continue;
                    string name = parts[2].Split('#')[0].Trim();
                    if (name.StartsWith("<n>", StringComparison.OrdinalIgnoreCase)) name = name.Substring(3).Trim();
                    string key = size.ToString(CultureInfo.InvariantCulture) + ":" + digest;
                    List<string> names;
                    if (!table.TryGetValue(key, out names)) { names = new List<string>(); table[key] = names; }
                    if (name.Length > 0) names.Add(name);
                }
            }
            return table;
        }

        int CountSignatureEntries(Dictionary<string, List<string>> signatures)
        {
            return signatures.Values.Sum(v => v.Count);
        }

        void RefreshDatabaseStatus()
        {
            try
            {
                string updateRoot = Path.Combine(signaturesRoot, "update");
                string manifest = Path.Combine(updateRoot, "update.cfg");
                int count = CountSignatureEntries(LoadFullFileSignatures());
                bool hasRules = Directory.Exists(updateRoot) && (
                    Directory.EnumerateFiles(updateRoot, "*.yar", SearchOption.AllDirectories).Any() ||
                    Directory.EnumerateFiles(updateRoot, "*.yara", SearchOption.AllDirectories).Any() ||
                    Directory.EnumerateFiles(updateRoot, "*.zip", SearchOption.AllDirectories).Any() ||
                    Directory.EnumerateFiles(updateRoot, "*.yac", SearchOption.AllDirectories).Any() ||
                    Directory.EnumerateFiles(updateRoot, "*.yarc", SearchOption.AllDirectories).Any());
                bool hasData = count > 0 || hasRules;
                if (!File.Exists(manifest))
                {
                    databaseStatus.Text = hasData
                        ? "Local signatures are present, but no manifest is available. Integrity and source are unverified. Whole-file entries: " + count.ToString("N0") + "."
                        : "No signature data is included. Add licensed data under Signatures. The self-test can still check the local scan path.";
                    databaseStatus.ForeColor = hasData ? Color.FromArgb(220, 187, 124) : muted;
                    repairButton.Enabled = false;
                    return;
                }
                var mismatches = GetManifestMismatches();
                if (mismatches.Count == 0)
                {
                    databaseStatus.Text = "Listed update files match the local manifest only. Source and .mdb authenticity are unverified. Whole-file entries: " + count.ToString("N0") + ".";
                    databaseStatus.ForeColor = mint;
                    repairButton.Enabled = false;
                }
                else if (mismatches.Count == 1 && String.Equals(mismatches[0].RelativePath, "whitelist.txt", StringComparison.OrdinalIgnoreCase) && mismatches[0].ActualHash.Length == 64 && mismatches[0].ActualHash.All(IsHex))
                {
                    databaseStatus.Text = "Local whitelist checksum mismatch. The button backs up update.cfg and updates its checksum only; it cannot verify who supplied the file.";
                    databaseStatus.ForeColor = Color.FromArgb(220, 187, 124);
                    repairButton.Enabled = true;
                }
                else
                {
                    databaseStatus.Text = "Database needs review. Mismatches: " + String.Join(", ", mismatches.Select(m => m.RelativePath).ToArray());
                    databaseStatus.ForeColor = Color.FromArgb(242, 138, 138);
                    repairButton.Enabled = false;
                }
            }
            catch (Exception ex)
            {
                databaseStatus.Text = "Database check failed: " + ex.Message;
                databaseStatus.ForeColor = Color.FromArgb(242, 138, 138);
                repairButton.Enabled = false;
            }
        }

        List<ManifestMismatch> GetManifestMismatches()
        {
            string updateRoot = Path.Combine(signaturesRoot, "update");
            string manifest = Path.Combine(updateRoot, "update.cfg");
            if (!File.Exists(manifest)) throw new FileNotFoundException("update.cfg is missing.", manifest);
            var mismatches = new List<ManifestMismatch>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int entryCount = 0;
            int lineNumber = 0;
            foreach (string raw in File.ReadLines(manifest, Encoding.UTF8))
            {
                lineNumber++;
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                Match match = Regex.Match(line, "^([A-Fa-f0-9]{64})\\s+(.+)$");
                if (!match.Success)
                {
                    mismatches.Add(new ManifestMismatch("update.cfg line " + lineNumber.ToString(CultureInfo.InvariantCulture), "malformed"));
                    continue;
                }
                entryCount++;
                string manifestRelative = match.Groups[2].Value.Trim().Replace('\\', '/');
                if (manifestRelative.Length == 0 || !seen.Add(manifestRelative))
                {
                    mismatches.Add(new ManifestMismatch("update.cfg line " + lineNumber.ToString(CultureInfo.InvariantCulture), "empty or duplicate path"));
                    continue;
                }
                string relative = manifestRelative.Replace('/', Path.DirectorySeparatorChar);
                string full = SafeManifestPath(updateRoot, relative);
                if (!File.Exists(full))
                {
                    mismatches.Add(new ManifestMismatch(relative, "missing"));
                    continue;
                }
                string actual = HashFile(full, SHA256.Create());
                if (!String.Equals(match.Groups[1].Value, actual, StringComparison.OrdinalIgnoreCase))
                    mismatches.Add(new ManifestMismatch(relative, actual));
            }
            if (entryCount == 0) mismatches.Add(new ManifestMismatch("update.cfg", "no valid entries"));
            if (!seen.Contains("whitelist.txt")) mismatches.Add(new ManifestMismatch("whitelist.txt", "not listed"));
            return mismatches;
        }

        string SafeManifestPath(string basePath, string relative)
        {
            if (Path.IsPathRooted(relative) || relative.Split(Path.DirectorySeparatorChar).Contains(".."))
                throw new InvalidDataException("Manifest contains an unsafe path.");
            string root = Path.GetFullPath(basePath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(Path.Combine(basePath, relative));
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Manifest path leaves the update folder.");
            return full;
        }

        void RepairDatabase()
        {
            try
            {
                var mismatches = GetManifestMismatches();
                if (mismatches.Count != 1 || !String.Equals(mismatches[0].RelativePath, "whitelist.txt", StringComparison.OrdinalIgnoreCase) || mismatches[0].ActualHash.Length != 64 || !mismatches[0].ActualHash.All(IsHex))
                {
                    RefreshDatabaseStatus();
                    MessageBox.Show(this, "The database changed since it was checked. Repair stopped; review the reported mismatches.", "Repair stopped", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string updateRoot = Path.Combine(signaturesRoot, "update");
                string manifest = Path.Combine(updateRoot, "update.cfg");
                string whitelist = Path.Combine(updateRoot, "whitelist.txt");
                if (MessageBox.Show(this, "This changes update.cfg to match the current local whitelist.txt and saves a backup. It does not authenticate or validate the whitelist contents. Continue?", "Update local checksum", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

                string actual = HashFile(whitelist, SHA256.Create());
                string content = File.ReadAllText(manifest, Encoding.UTF8);
                int replacements = 0;
                string updated = Regex.Replace(content, "(?im)^([A-Fa-f0-9]{64})(\\s+whitelist\\.txt\\s*)$", delegate(Match m)
                {
                    replacements++;
                    return actual + m.Groups[2].Value;
                });
                if (replacements != 1) throw new InvalidDataException("Expected exactly one whitelist.txt entry in update.cfg.");

                string backup = manifest + ".backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
                string temp = manifest + ".tmp";
                File.WriteAllText(temp, updated, new UTF8Encoding(false));
                try { File.Replace(temp, manifest, backup); }
                catch { if (File.Exists(temp)) File.Delete(temp); throw; }

                RefreshDatabaseStatus();
                MessageBox.Show(this, "The local manifest checksum was updated. This confirms consistency only, not trust. Backup saved as:\r\n" + Path.GetFileName(backup), "Local checksum updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                databaseStatus.Text = "Repair failed: " + ex.Message;
                databaseStatus.ForeColor = Color.FromArgb(242, 138, 138);
                repairButton.Enabled = false;
                MessageBox.Show(this, ex.Message, "Repair failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        static string HashFile(string path, HashAlgorithm algorithm)
        {
            using (algorithm)
            using (var stream = File.OpenRead(path)) return Hex(algorithm.ComputeHash(stream));
        }

        static string Hex(byte[] value) { return BitConverter.ToString(value).Replace("-", "").ToLowerInvariant(); }
        static bool IsHex(char c) { return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'); }

        sealed class ManifestMismatch
        {
            public readonly string RelativePath;
            public readonly string ActualHash;
            public ManifestMismatch(string relativePath, string actualHash) { RelativePath = relativePath; ActualHash = actualHash; }
        }

        sealed class HashOutcome
        {
            public readonly string Sha256;
            public readonly string Text;
            public HashOutcome(string sha256, string text) { Sha256 = sha256; Text = text; }
        }

        sealed class EngineRequest
        {
            public readonly string PythonPath;
            public readonly string WorkerPath;
            public readonly string TargetPath;
            public readonly bool SelfTest;
            public EngineRequest(string pythonPath, string workerPath, string targetPath, bool selfTest = false)
            {
                PythonPath = pythonPath;
                WorkerPath = workerPath;
                TargetPath = targetPath;
                SelfTest = selfTest;
            }
        }
    }

    sealed class Mascot : Control
    {
        public Mascot()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var glow = new SolidBrush(Color.FromArgb(141, 231, 208)))
            using (var body = new SolidBrush(Color.FromArgb(221, 249, 241)))
            using (var face = new SolidBrush(Color.FromArgb(40, 54, 68)))
            using (var smile = new Pen(Color.FromArgb(141, 231, 208), 3))
            {
                e.Graphics.FillEllipse(glow, 80, 5, 14, 14);
                e.Graphics.FillRectangle(glow, 85, 17, 4, 17);
                e.Graphics.FillRoundedRectangle(body, 30, 33, 112, 90, 22);
                e.Graphics.FillRoundedRectangle(face, 44, 47, 84, 60, 16);
                e.Graphics.FillEllipse(glow, 63, 66, 10, 13);
                e.Graphics.FillEllipse(glow, 98, 66, 10, 13);
                e.Graphics.DrawArc(smile, 70, 77, 32, 20, 15, 150);
                e.Graphics.FillRoundedRectangle(glow, 53, 118, 66, 47, 14);
                e.Graphics.FillRoundedRectangle(body, 64, 158, 15, 28, 6);
                e.Graphics.FillRoundedRectangle(body, 94, 158, 15, 28, 6);
            }
        }
    }

    static class GraphicsExtensions
    {
        public static void FillRoundedRectangle(this Graphics g, Brush b, int x, int y, int w, int h, int r)
        {
            using (var p = new System.Drawing.Drawing2D.GraphicsPath())
            {
                p.AddArc(x, y, r, r, 180, 90);
                p.AddArc(x + w - r, y, r, r, 270, 90);
                p.AddArc(x + w - r, y + h - r, r, r, 0, 90);
                p.AddArc(x, y + h - r, r, r, 90, 90);
                p.CloseFigure();
                g.FillPath(b, p);
            }
        }
    }
}
