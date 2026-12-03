using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LarperAmd
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new LauncherForm());
        }
    }

    internal sealed class LauncherForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly string _baseDir;
        private readonly string _iniPath;
        private readonly string _logPath;
        private readonly string _runtimeExe;
        private readonly string _bcpackPath;

        private readonly TextBox _exeBox;
        private readonly Button _browseBtn;
        private readonly ComboBox _resCombo;
        private readonly ComboBox _scaleCombo;
        private readonly CheckBox _fpsUnlockBox;
        private readonly CheckBox _borderlessBox;
        private readonly Button _launchBtn;
        private readonly ProgressBar _progressBar;
        private readonly Label _statusLabel;
        private readonly LinkLabel _warmLink;
        private readonly LinkLabel _logLink;

        private Process _gameProc;
        private Process _warmProc;
        private bool _isWarming;
        private bool _skipWarmRequested;

        private static readonly Regex ShaderCountRx = new Regex(@"^(\d+)\s+shaders in the cache,\s*(\d+)\s*s", RegexOptions.Compiled);

        private static readonly Color BgDark = Color.FromArgb(20, 20, 24);
        private static readonly Color PanelDark = Color.FromArgb(30, 31, 38);
        private static readonly Color InputBg = Color.FromArgb(22, 23, 28);
        private static readonly Color BorderCol = Color.FromArgb(55, 57, 68);
        private static readonly Color TextPrimary = Color.FromArgb(242, 242, 246);
        private static readonly Color TextMuted = Color.FromArgb(156, 160, 174);
        private static readonly Color AmdRed = Color.FromArgb(220, 38, 38);
        private static readonly Color AmdRedHover = Color.FromArgb(239, 58, 58);

        // Verified AMD RDNA preset
        private static readonly KeyValuePair<string, string>[] PresetEnv = new[]
        {
            new KeyValuePair<string, string>("VICTORY_TEXTURE_NO_WAIT", "1"),
            new KeyValuePair<string, string>("VICTORY_RELAY", "2"),
            new KeyValuePair<string, string>("VICTORY_WIDE_BACK", "1"),
            new KeyValuePair<string, string>("VICTORY_CARD_REHASH_RUNS", "1"),
            new KeyValuePair<string, string>("VICTORY_JOIN_COPIES", "1"),
            new KeyValuePair<string, string>("VICTORY_INDIRECT_WINDOW", "1"),
            new KeyValuePair<string, string>("VICTORY_RELAY_COPY", "1"),
            new KeyValuePair<string, string>("VICTORY_CARD_STEPS", "2"),
            new KeyValuePair<string, string>("VICTORY_INDIRECT_BATCH", "2"),
            new KeyValuePair<string, string>("VICTORY_MAP_THREADS", "1"),
            new KeyValuePair<string, string>("VICTORY_TITLE_PRIORITIES", "0"),
            new KeyValuePair<string, string>("VICTORY_CARD_AWAKE", "1"),
            new KeyValuePair<string, string>("VICTORY_SHOW_AFTER", "1"),
            new KeyValuePair<string, string>("VICTORY_AMBIENT", "0.8"),
            new KeyValuePair<string, string>("VICTORY_D3D12_DRED", "light"),
            new KeyValuePair<string, string>("VICTORY_CARD_BUFFERS_MIN_MB", "1"),
            new KeyValuePair<string, string>("VICTORY_CARD_BUFFERS_MIN_KB", "64"),
            new KeyValuePair<string, string>("VICTORY_CARD_SHARED", "4"),
            new KeyValuePair<string, string>("VICTORY_PORT_HIGH_BUFFERS", "0"),
            new KeyValuePair<string, string>("VICTORY_THIN", "1"),
            new KeyValuePair<string, string>("VICTORY_JOIN_PARTS", "32"),
            new KeyValuePair<string, string>("VICTORY_JOIN_LISTS", "160"),
            new KeyValuePair<string, string>("VICTORY_JOIN_SUBMIT", "1"),
            new KeyValuePair<string, string>("VICTORY_PLACED_ORDER", "1"),
            new KeyValuePair<string, string>("VICTORY_UPLOAD_AHEAD", "1"),
            new KeyValuePair<string, string>("VICTORY_PORT_CONSTANTS", "1"),
            new KeyValuePair<string, string>("VICTORY_PORT_DESCRIPTORS", "1"),
            new KeyValuePair<string, string>("VICTORY_PORT_CBV", "1"),
            new KeyValuePair<string, string>("VICTORY_PORT_GUARD", "1"),
            new KeyValuePair<string, string>("VICTORY_PORT_JOURNAL", "1"),
            new KeyValuePair<string, string>("VICTORY_PORT_BUFFERS", "1"),
            new KeyValuePair<string, string>("VICTORY_INPLACE", "2"),
            new KeyValuePair<string, string>("VICTORY_ASK_SPREAD", "0"),
            new KeyValuePair<string, string>("VICTORY_ASK_TEXTURES", "1"),
            new KeyValuePair<string, string>("VICTORY_RESIDENCY", "1"),
            new KeyValuePair<string, string>("VICTORY_SYNC_FINE", "1"),
            new KeyValuePair<string, string>("VICTORY_SECTION_MB", "32"),
            new KeyValuePair<string, string>("VICTORY_JOIN_BARRIERS", "1"),
            new KeyValuePair<string, string>("VICTORY_PORT_CONSTANTS_ORDER", "0"),
            new KeyValuePair<string, string>("VICTORY_MESH_LAUNCH", "0"),
            new KeyValuePair<string, string>("VICTORY_SUBMIT_FRAMES", "0"),
            new KeyValuePair<string, string>("VICTORY_BVH_MISS", "1"),
            new KeyValuePair<string, string>("VICTORY_DSP_PASSTHROUGH", "5"),
            new KeyValuePair<string, string>("VICTORY_LOG", "warn"),
        };

        public LauncherForm()
        {
            _baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            _iniPath = Path.Combine(_baseDir, "larper.ini");
            _logPath = Path.Combine(_baseDir, "larper.log");
            _runtimeExe = Path.Combine(_baseDir, "bin", "larper-runtime.exe");
            _bcpackPath = Path.Combine(_baseDir, "bin", "bcpack-tables.bin");

            Text = "Larper AMD";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(600, 366);
            BackColor = BgDark;
            ForeColor = TextPrimary;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            // Top crimson accent bar
            var accent = new Panel { Dock = DockStyle.Top, Height = 4, BackColor = AmdRed };
            Controls.Add(accent);

            // Title & subtitle
            var title = new Label
            {
                Text = "LARPER AMD",
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                ForeColor = TextPrimary,
                Location = new Point(24, 18),
                AutoSize = true
            };
            var subtitle = new Label
            {
                Text = "Portable RDNA Launcher  •  Select your Scarlett executable to play",
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = TextMuted,
                Location = new Point(26, 52),
                AutoSize = true
            };
            Controls.Add(title);
            Controls.Add(subtitle);

            // Card container
            var card = new Panel
            {
                Location = new Point(24, 84),
                Size = new Size(552, 168),
                BackColor = PanelDark
            };
            Controls.Add(card);

            var exeLabel = new Label
            {
                Text = "SCARLETT EXECUTABLE",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(16, 14),
                AutoSize = true
            };
            card.Controls.Add(exeLabel);

            _exeBox = new TextBox
            {
                Location = new Point(16, 34),
                Size = new Size(424, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5f)
            };
            card.Controls.Add(_exeBox);

            _browseBtn = new Button
            {
                Text = "Browse...",
                Location = new Point(448, 33),
                Size = new Size(88, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(46, 48, 58),
                ForeColor = TextPrimary,
                Cursor = Cursors.Hand
            };
            _browseBtn.FlatAppearance.BorderColor = BorderCol;
            _browseBtn.Click += (s, e) => BrowseExe();
            card.Controls.Add(_browseBtn);

            // Resolution
            var resLabel = new Label
            {
                Text = "OUTPUT RESOLUTION",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(16, 78),
                AutoSize = true
            };
            card.Controls.Add(resLabel);

            string nativeRes = Screen.PrimaryScreen.Bounds.Width + "x" + Screen.PrimaryScreen.Bounds.Height;
            _resCombo = new ComboBox
            {
                Location = new Point(16, 98),
                Size = new Size(165, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDown
            };
            var resPresets = new List<string> { nativeRes, "3440x1440", "2560x1440", "1920x1080", "3840x2160", "2560x1080" };
            var seenRes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in resPresets)
            {
                if (seenRes.Add(r)) _resCombo.Items.Add(r);
            }
            _resCombo.Text = nativeRes;
            card.Controls.Add(_resCombo);

            // Render scale
            var scaleLabel = new Label
            {
                Text = "RENDER SCALE",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(200, 78),
                AutoSize = true
            };
            card.Controls.Add(scaleLabel);

            _scaleCombo = new ComboBox
            {
                Location = new Point(200, 98),
                Size = new Size(105, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _scaleCombo.Items.AddRange(new object[] { "0.67", "0.70", "0.75", "0.80", "0.85", "0.90", "1.00" });
            _scaleCombo.SelectedItem = "0.75";
            card.Controls.Add(_scaleCombo);

            // Checkboxes
            _fpsUnlockBox = new CheckBox
            {
                Text = "60 FPS Unlock",
                Checked = true,
                Location = new Point(328, 92),
                AutoSize = true,
                ForeColor = TextPrimary
            };
            _borderlessBox = new CheckBox
            {
                Text = "Borderless Fullscreen",
                Checked = true,
                Location = new Point(328, 118),
                AutoSize = true,
                ForeColor = TextPrimary
            };
            card.Controls.Add(_fpsUnlockBox);
            card.Controls.Add(_borderlessBox);

            var tipLabel = new Label
            {
                Text = "Tip: Enable AMD Fluid Motion Frames (AFMF) for bin\\larper-runtime.exe in Adrenalin for ~2x FPS.",
                Font = new Font("Segoe UI", 8f),
                ForeColor = TextMuted,
                Location = new Point(16, 142),
                AutoSize = true
            };
            card.Controls.Add(tipLabel);

            // Launch button
            _launchBtn = new Button
            {
                Text = "LAUNCH GAME",
                Location = new Point(24, 266),
                Size = new Size(552, 46),
                FlatStyle = FlatStyle.Flat,
                BackColor = AmdRed,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _launchBtn.FlatAppearance.BorderSize = 0;
            _launchBtn.MouseEnter += (s, e) => { if (_launchBtn.Enabled) _launchBtn.BackColor = _isWarming ? Color.FromArgb(72, 76, 92) : AmdRedHover; };
            _launchBtn.MouseLeave += (s, e) => { if (_launchBtn.Enabled) _launchBtn.BackColor = _isWarming ? Color.FromArgb(56, 59, 72) : AmdRed; };
            _launchBtn.Click += async (s, e) => await OnPrimaryButtonClickAsync();
            Controls.Add(_launchBtn);

            // Progress bar (visible during shader pre-compilation)
            _progressBar = new ProgressBar
            {
                Location = new Point(24, 318),
                Size = new Size(552, 8),
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 28,
                Visible = false
            };
            Controls.Add(_progressBar);

            // Status bar
            _statusLabel = new Label
            {
                Text = "Ready",
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(24, 333),
                Size = new Size(390, 20)
            };
            Controls.Add(_statusLabel);

            _warmLink = new LinkLabel
            {
                Text = "Warm Shaders",
                LinkColor = TextMuted,
                ActiveLinkColor = Color.White,
                VisitedLinkColor = TextMuted,
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(422, 333),
                AutoSize = true
            };
            _warmLink.Click += async (s, e) => await ManualWarmAsync();
            Controls.Add(_warmLink);

            _logLink = new LinkLabel
            {
                Text = "Open Log",
                LinkColor = TextMuted,
                ActiveLinkColor = Color.White,
                VisitedLinkColor = TextMuted,
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(518, 333),
                AutoSize = true,
                Visible = false
            };
            _logLink.Click += (s, e) =>
            {
                if (File.Exists(_logPath))
                {
                    try { Process.Start("notepad.exe", _logPath); } catch { }
                }
            };
            Controls.Add(_logLink);

            FormClosing += (s, e) =>
            {
                try { if (_warmProc != null && !_warmProc.HasExited) _warmProc.Kill(); } catch { }
            };

            LoadSettings();
            if (File.Exists(_logPath)) _logLink.Visible = true;
            UpdateReadyStatus();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int));
            }
            catch { }
        }

        private string WarmMarkerPath()
        {
            return Path.Combine(_baseDir, "cache", "shaders", ".warmed");
        }

        private bool IsShadersWarmed(string gameDir)
        {
            try
            {
                var marker = WarmMarkerPath();
                if (File.Exists(marker))
                {
                    var recorded = File.ReadAllText(marker).Trim();
                    if (string.Equals(recorded, gameDir, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                // Also treat a pre-populated cache (>= 10,000 shader files) as warmed
                var shadersDir = Path.Combine(_baseDir, "cache", "shaders");
                if (Directory.Exists(shadersDir))
                {
                    int count = 0;
                    foreach (var _ in Directory.EnumerateFiles(shadersDir, "*", SearchOption.AllDirectories))
                    {
                        if (++count >= 10000) return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private void UpdateReadyStatus()
        {
            var exe = _exeBox.Text.Trim();
            if (!string.IsNullOrEmpty(exe) && File.Exists(exe))
            {
                var gameDir = Path.GetDirectoryName(exe);
                if (!IsShadersWarmed(gameDir))
                    _statusLabel.Text = "First run: shaders will pre-compile automatically on launch.";
                else
                    _statusLabel.Text = "Ready  •  Shader cache warmed";
            }
            else
            {
                _statusLabel.Text = "Ready";
            }
        }

        private void BrowseExe()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Select Scarlett Executable (e.g. game_scarlett_master.exe)";
                dlg.Filter = "Scarlett Executable (*.exe)|*.exe|All Files (*.*)|*.*";
                dlg.CheckFileExists = true;
                if (!string.IsNullOrWhiteSpace(_exeBox.Text))
                {
                    try
                    {
                        var dir = Path.GetDirectoryName(_exeBox.Text);
                        if (Directory.Exists(dir)) dlg.InitialDirectory = dir;
                    }
                    catch { }
                }
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _exeBox.Text = dlg.FileName;
                    SaveSettings();
                    UpdateReadyStatus();
                }
            }
        }

        private void LoadSettings()
        {
            if (!File.Exists(_iniPath)) return;
            try
            {
                foreach (var raw in File.ReadAllLines(_iniPath))
                {
                    var idx = raw.IndexOf('=');
                    if (idx <= 0) continue;
                    var k = raw.Substring(0, idx).Trim();
                    var v = raw.Substring(idx + 1).Trim();
                    if (k == "exe_path") _exeBox.Text = v;
                    else if (k == "output" && !string.IsNullOrEmpty(v)) _resCombo.Text = v;
                    else if (k == "scale" && _scaleCombo.Items.Contains(v)) _scaleCombo.SelectedItem = v;
                    else if (k == "fps_unlock") _fpsUnlockBox.Checked = (v != "0");
                    else if (k == "borderless") _borderlessBox.Checked = (v != "0");
                }
            }
            catch { }
        }

        private void SaveSettings()
        {
            try
            {
                var lines = new[]
                {
                    "exe_path=" + _exeBox.Text.Trim(),
                    "output=" + _resCombo.Text.Trim(),
                    "scale=" + (_scaleCombo.SelectedItem != null ? _scaleCombo.SelectedItem.ToString() : "0.75"),
                    "fps_unlock=" + (_fpsUnlockBox.Checked ? "1" : "0"),
                    "borderless=" + (_borderlessBox.Checked ? "1" : "0"),
                };
                File.WriteAllLines(_iniPath, lines);
            }
            catch { }
        }

        private void PopulateRuntimeEnv(ProcessStartInfo psi, string gameDir, string cacheDir, string dataDir)
        {
            var toRemove = new List<string>();
            foreach (string key in psi.EnvironmentVariables.Keys)
            {
                if (key.StartsWith("VICTORY_", StringComparison.OrdinalIgnoreCase))
                    toRemove.Add(key);
            }
            foreach (var key in toRemove) psi.EnvironmentVariables.Remove(key);

            foreach (var kv in PresetEnv)
                psi.EnvironmentVariables[kv.Key] = kv.Value;

            psi.EnvironmentVariables["VICTORY_GAME_DIR"] = gameDir;
            psi.EnvironmentVariables["VICTORY_CACHE_DIR"] = cacheDir;
            psi.EnvironmentVariables["VICTORY_DATA_DIR"] = dataDir;
            psi.EnvironmentVariables["VICTORY_LIVE"] = Path.Combine(_baseDir, "live.txt");
            if (File.Exists(_bcpackPath))
                psi.EnvironmentVariables["VICTORY_BCPACK_TABLES"] = _bcpackPath;

            var res = _resCombo.Text.Trim();
            if (!string.IsNullOrEmpty(res))
                psi.EnvironmentVariables["VICTORY_OUTPUT_WIDE"] = res;

            var scale = _scaleCombo.SelectedItem != null ? _scaleCombo.SelectedItem.ToString() : "0.75";
            psi.EnvironmentVariables["VICTORY_RENDER_SCALE"] = scale;
            psi.EnvironmentVariables["VICTORY_BORDERLESS"] = _borderlessBox.Checked ? "1" : "0";
            if (_fpsUnlockBox.Checked)
                psi.EnvironmentVariables["VICTORY_FRAME_INTERVAL_MS"] = "16.667";
        }

        private bool EnsureTargetExe(out string targetExe)
        {
            targetExe = _exeBox.Text.Trim();
            if (string.IsNullOrEmpty(targetExe) || !File.Exists(targetExe))
            {
                BrowseExe();
                targetExe = _exeBox.Text.Trim();
                if (string.IsNullOrEmpty(targetExe) || !File.Exists(targetExe))
                {
                    _statusLabel.Text = "Please select a valid Scarlett executable.";
                    return false;
                }
            }
            if (!File.Exists(_runtimeExe))
            {
                MessageBox.Show(this, "Missing runtime executable:\n" + _runtimeExe, "Larper AMD", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            SaveSettings();
            return true;
        }

        private async Task OnPrimaryButtonClickAsync()
        {
            if (_isWarming)
            {
                // User clicked "SKIP & LAUNCH NOW"
                _skipWarmRequested = true;
                _launchBtn.Enabled = false;
                _statusLabel.Text = "Skipping remaining shaders, launching game...";
                try { if (_warmProc != null && !_warmProc.HasExited) _warmProc.Kill(); } catch { }
                return;
            }

            string targetExe;
            if (!EnsureTargetExe(out targetExe)) return;

            var gameDir = Path.GetDirectoryName(targetExe);
            if (!IsShadersWarmed(gameDir))
            {
                await WarmShadersAsync(gameDir, launchAfter: true);
            }

            await LaunchGameAsync(targetExe);
        }

        private async Task ManualWarmAsync()
        {
            if (_isWarming || _gameProc != null) return;
            string targetExe;
            if (!EnsureTargetExe(out targetExe)) return;
            var gameDir = Path.GetDirectoryName(targetExe);
            await WarmShadersAsync(gameDir, launchAfter: false);
            UpdateReadyStatus();
        }

        private async Task WarmShadersAsync(string gameDir, bool launchAfter)
        {
            var cacheDir = Path.Combine(_baseDir, "cache");
            var dataDir = Path.Combine(_baseDir, "data");
            Directory.CreateDirectory(cacheDir);
            Directory.CreateDirectory(dataDir);

            _isWarming = true;
            _skipWarmRequested = false;
            _browseBtn.Enabled = false;
            _warmLink.Enabled = false;
            _progressBar.Visible = true;
            _launchBtn.BackColor = Color.FromArgb(56, 59, 72);
            _launchBtn.Text = launchAfter ? "SKIP & LAUNCH NOW" : "CANCEL WARM-UP";
            _statusLabel.Text = "Pre-compiling shaders (first run)... scanning game files...";

            var psi = new ProcessStartInfo
            {
                FileName = _runtimeExe,
                Arguments = "shaders \"" + gameDir + "\"",
                WorkingDirectory = _baseDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            PopulateRuntimeEnv(psi, gameDir, cacheDir, dataDir);

            try
            {
                _warmProc = new Process { StartInfo = psi };
                _warmProc.Start();

                int exitCode = await Task.Run(() =>
                {
                    var errDrain = Task.Run(() =>
                    {
                        try { while (_warmProc.StandardError.ReadLine() != null) { } } catch { }
                    });
                    try
                    {
                        string line;
                        while ((line = _warmProc.StandardOutput.ReadLine()) != null)
                        {
                            var m = ShaderCountRx.Match(line.Trim());
                            if (m.Success)
                            {
                                var count = int.Parse(m.Groups[1].Value);
                                var secs = m.Groups[2].Value;
                                BeginInvoke((Action)(() =>
                                {
                                    if (_isWarming && !_skipWarmRequested)
                                        _statusLabel.Text = string.Format("Pre-compiling shaders... {0:N0} cached ({1}s)", count, secs);
                                }));
                            }
                        }
                    }
                    catch { }
                    _warmProc.WaitForExit();
                    try { errDrain.Wait(1000); } catch { }
                    return _warmProc.ExitCode;
                });

                if (exitCode == 0 && !_skipWarmRequested)
                {
                    try
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(WarmMarkerPath()));
                        File.WriteAllText(WarmMarkerPath(), gameDir);
                    }
                    catch { }
                    _statusLabel.Text = "Shader cache warmed! Launching...";
                }
            }
            catch (Exception ex)
            {
                _statusLabel.Text = "Shader pre-compile warning: " + ex.Message;
            }
            finally
            {
                _warmProc = null;
                _isWarming = false;
                _progressBar.Visible = false;
                _browseBtn.Enabled = true;
                _warmLink.Enabled = true;
                _launchBtn.Enabled = true;
                _launchBtn.BackColor = AmdRed;
                _launchBtn.Text = "LAUNCH GAME";
            }
        }

        private void SeedPipelineHints(string cacheDir)
        {
            try
            {
                var binDir = Path.Combine(_baseDir, "bin");
                var pipeDir = Path.Combine(cacheDir, "pipelines");
                Directory.CreateDirectory(pipeDir);

                foreach (var name in new[] { "early-pipelines.txt", "slow-pipelines.txt" })
                {
                    var seedPath = Path.Combine(binDir, name);
                    if (!File.Exists(seedPath)) continue;

                    var dstPath = Path.Combine(pipeDir, name);
                    if (!File.Exists(dstPath))
                    {
                        File.Copy(seedPath, dstPath, false);
                        continue;
                    }

                    // Merge any missing seed entries into existing file without losing user entries
                    var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var line in File.ReadAllLines(dstPath))
                    {
                        var trimmed = line.Trim();
                        if (trimmed.Length == 0) continue;
                        var key = trimmed.Split(' ')[0];
                        existing.Add(key);
                    }

                    var toAppend = new List<string>();
                    foreach (var line in File.ReadAllLines(seedPath))
                    {
                        var trimmed = line.Trim();
                        if (trimmed.Length == 0) continue;
                        var key = trimmed.Split(' ')[0];
                        if (existing.Add(key))
                            toAppend.Add(trimmed);
                    }

                    if (toAppend.Count > 0)
                        File.AppendAllLines(dstPath, toAppend);
                }
            }
            catch { }
        }

        private async Task LaunchGameAsync(string targetExe)
        {
            var gameDir = Path.GetDirectoryName(targetExe);
            var cacheDir = Path.Combine(_baseDir, "cache");
            var dataDir = Path.Combine(_baseDir, "data");
            Directory.CreateDirectory(cacheDir);
            Directory.CreateDirectory(dataDir);
            SeedPipelineHints(cacheDir);

            // Clean up any stray runtime process
            try
            {
                foreach (var p in Process.GetProcessesByName("larper-runtime"))
                {
                    try { p.Kill(); } catch { }
                }
            }
            catch { }

            var psi = new ProcessStartInfo
            {
                FileName = _runtimeExe,
                Arguments = "run \"" + targetExe + "\" --execute --console series-x",
                WorkingDirectory = _baseDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
            };
            PopulateRuntimeEnv(psi, gameDir, cacheDir, dataDir);

            _launchBtn.Enabled = false;
            _browseBtn.Enabled = false;
            _warmLink.Enabled = false;
            _launchBtn.BackColor = Color.FromArgb(80, 40, 40);
            _launchBtn.Text = "RUNNING...";
            _statusLabel.Text = "Launching " + Path.GetFileName(targetExe) + "...";
            _logLink.Visible = true;

            try
            {
                _gameProc = new Process { StartInfo = psi };
                _gameProc.Start();

                int code = await Task.Run(() =>
                {
                    using (var log = new StreamWriter(_logPath, false, System.Text.Encoding.UTF8, 65536))
                    {
                        var errTask = Task.Run(() =>
                        {
                            string line;
                            while ((line = _gameProc.StandardError.ReadLine()) != null)
                            {
                                lock (log) { log.WriteLine(line); }
                            }
                        });
                        var outTask = Task.Run(() =>
                        {
                            string line;
                            while ((line = _gameProc.StandardOutput.ReadLine()) != null)
                            {
                                lock (log) { log.WriteLine(line); }
                            }
                        });
                        _gameProc.WaitForExit();
                        Task.WaitAll(errTask, outTask);
                        log.Flush();
                        return _gameProc.ExitCode;
                    }
                });

                _statusLabel.Text = "Game exited (code " + code + "). Saves stored in .\\data\\";
            }
            catch (Exception ex)
            {
                _statusLabel.Text = "Launch failed: " + ex.Message;
                MessageBox.Show(this, "Failed to launch:\n" + ex.Message, "Larper AMD", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _gameProc = null;
                _launchBtn.Enabled = true;
                _browseBtn.Enabled = true;
                _warmLink.Enabled = true;
                _launchBtn.BackColor = AmdRed;
                _launchBtn.Text = "LAUNCH GAME";
            }
        }
    }
}
