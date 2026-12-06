using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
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
        private readonly string _binDir;
        private readonly string _iniPath;
        private readonly string _logPath;
        private readonly string _controlsPath;
        private readonly string _runtimeExe;
        private readonly string _bcpackPath;
        private readonly string _profilePath;
        private readonly string _pipelinesPath;
        private readonly string _fidelityFxDir;

        private readonly TextBox _exeBox;
        private readonly Button _browseBtn;
        private readonly ComboBox _resCombo;
        private readonly ComboBox _scaleCombo;
        private readonly ComboBox _fpsCombo;
        private readonly ComboBox _fsrCombo;
        private readonly CheckBox _fsrFgBox;
        private readonly CheckBox _borderlessBox;
        private readonly CheckBox _waterFastBox;
        private readonly CheckBox _fpsOverlayBox;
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
        private static readonly Regex PipelineCountRx = new Regex(@"^(\d+)\s+of\s+(\d+),\s*(\d+)\s*s", RegexOptions.Compiled);

        private static readonly Color BgDark = Color.FromArgb(20, 20, 24);
        private static readonly Color PanelDark = Color.FromArgb(30, 31, 38);
        private static readonly Color InputBg = Color.FromArgb(22, 23, 28);
        private static readonly Color BorderCol = Color.FromArgb(55, 57, 68);
        private static readonly Color TextPrimary = Color.FromArgb(242, 242, 246);
        private static readonly Color TextMuted = Color.FromArgb(156, 160, 174);
        private static readonly Color AmdRed = Color.FromArgb(220, 38, 38);
        private static readonly Color AmdRedHover = Color.FromArgb(239, 58, 58);

        // Verified RDNA + 0.8.3.5 runtime preset
        private static readonly KeyValuePair<string, string>[] PresetEnv = new[]
        {
            new KeyValuePair<string, string>("VICTORY_AMBIENT", "0.8"),
            new KeyValuePair<string, string>("VICTORY_AMBIENT_AIR", "1.5"),
            new KeyValuePair<string, string>("VICTORY_AMBIENT_SPECULAR", "1"),
            new KeyValuePair<string, string>("VICTORY_ASK_FIRST", "1"),
            new KeyValuePair<string, string>("VICTORY_CARD_AWAKE", "1"),
            new KeyValuePair<string, string>("VICTORY_CARD_BUFFERS_MIN_KB", "64"),
            new KeyValuePair<string, string>("VICTORY_CARD_REHASH_RUNS", "1"),
            new KeyValuePair<string, string>("VICTORY_CARD_STEPS", "2"),
            new KeyValuePair<string, string>("VICTORY_EARLY_DEPTH", "1"),
            new KeyValuePair<string, string>("VICTORY_FAULT_UNLOCKED", "1"),
            new KeyValuePair<string, string>("VICTORY_GUARD_HOT", "50"),
            new KeyValuePair<string, string>("VICTORY_HEAP_SYNC_AT_SUBMIT", "1"),
            new KeyValuePair<string, string>("VICTORY_HEAP_SYNC_FIRST", "1"),
            new KeyValuePair<string, string>("VICTORY_HELPER_PRIORITY", "1"),
            new KeyValuePair<string, string>("VICTORY_INDIRECT_BATCH", "2"),
            new KeyValuePair<string, string>("VICTORY_INDIRECT_WINDOW", "1"),
            new KeyValuePair<string, string>("VICTORY_JOIN_COPIES", "1"),
            new KeyValuePair<string, string>("VICTORY_JOIN_PARTS", "8"),
            new KeyValuePair<string, string>("VICTORY_LAUNCHER_KEYS", "1"),
            new KeyValuePair<string, string>("VICTORY_LEVELS_ON_DEMAND", "0"),
            new KeyValuePair<string, string>("VICTORY_MAP_THREADS", "1"),
            new KeyValuePair<string, string>("VICTORY_OFF_LINE", "1"),
            new KeyValuePair<string, string>("VICTORY_PASSES_HOT", "1"),
            new KeyValuePair<string, string>("VICTORY_PIPELINE_BOOK", "1"),
            new KeyValuePair<string, string>("VICTORY_POOL_SMALL", "0"),
            new KeyValuePair<string, string>("VICTORY_PRELUDE_UPLOADS", "1"),
            new KeyValuePair<string, string>("VICTORY_QUEUE_HOST_TEXTURES", "0"),
            new KeyValuePair<string, string>("VICTORY_RELAY", "2"),
            new KeyValuePair<string, string>("VICTORY_RELAY_COPY", "1"),
            new KeyValuePair<string, string>("VICTORY_RIPE_BLOCKS", "0"),
            new KeyValuePair<string, string>("VICTORY_SHOW_AFTER", "1"),
            new KeyValuePair<string, string>("VICTORY_SHOW_NEW_LATER", "1"),
            new KeyValuePair<string, string>("VICTORY_SOFT_VIEWS", "copies"),
            new KeyValuePair<string, string>("VICTORY_SPANS_QUICK", "1"),
            new KeyValuePair<string, string>("VICTORY_STORE_BESIDE", "1"),
            new KeyValuePair<string, string>("VICTORY_SUBMIT_SPLIT", "1"),
            new KeyValuePair<string, string>("VICTORY_SYNC_FINE", "1"),
            new KeyValuePair<string, string>("VICTORY_SYNC_IN_PLACE", "1"),
            new KeyValuePair<string, string>("VICTORY_TABLED_REREAD", "1"),
            new KeyValuePair<string, string>("VICTORY_TEXSPK_PASS_MS", "8"),
            new KeyValuePair<string, string>("VICTORY_TEXTURE_CATCHUP", "0"),
            new KeyValuePair<string, string>("VICTORY_TEXTURE_NO_WAIT", "1"),
            new KeyValuePair<string, string>("VICTORY_TEXTURE_POOL", "1"),
            new KeyValuePair<string, string>("VICTORY_THIN", "1"),
            new KeyValuePair<string, string>("VICTORY_UPLOAD_AHEAD", "1"),
            new KeyValuePair<string, string>("VICTORY_WC_NO_BACK", "1"),
            new KeyValuePair<string, string>("VICTORY_WC_NO_BACK_MIN_KB", "1024"),
            new KeyValuePair<string, string>("VICTORY_WIDE_BACK", "1"),
            new KeyValuePair<string, string>("VICTORY_DSP_PASSTHROUGH", "5"),
            new KeyValuePair<string, string>("VICTORY_LOG", "warn"),
        };

        public LauncherForm()
        {
            _baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            _binDir = Path.Combine(_baseDir, "bin");
            _iniPath = Path.Combine(_baseDir, "larper.ini");
            _logPath = Path.Combine(_baseDir, "larper.log");
            _controlsPath = Path.Combine(_baseDir, "controls.txt");
            _runtimeExe = Path.Combine(_binDir, "larper-runtime.exe");
            _bcpackPath = Path.Combine(_binDir, "bcpack-tables.bin");
            _profilePath = Path.Combine(_binDir, "profile.toml");
            _pipelinesPath = Path.Combine(_binDir, "pipelines.bin");
            _fidelityFxDir = Path.Combine(_baseDir, "fidelityfx");

            Text = "Larper AMD";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(620, 442);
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
                Location = new Point(24, 16),
                AutoSize = true
            };
            var subtitle = new Label
            {
                Text = "Portable RDNA Launcher  •  Full-Speed Patch, Title Profile, FSR & PSO Pre-Compile",
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                ForeColor = TextMuted,
                Location = new Point(26, 50),
                AutoSize = true
            };
            Controls.Add(title);
            Controls.Add(subtitle);

            // Card container
            var card = new Panel
            {
                Location = new Point(24, 80),
                Size = new Size(572, 248),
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
                Size = new Size(444, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5f)
            };
            card.Controls.Add(_exeBox);

            _browseBtn = new Button
            {
                Text = "Browse...",
                Location = new Point(468, 33),
                Size = new Size(88, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(46, 48, 58),
                ForeColor = TextPrimary,
                Cursor = Cursors.Hand
            };
            _browseBtn.FlatAppearance.BorderColor = BorderCol;
            _browseBtn.Click += (s, e) => BrowseExe();
            card.Controls.Add(_browseBtn);

            // Row 1: Resolution, Render Scale, Frame Rate
            var resLabel = new Label
            {
                Text = "OUTPUT RESOLUTION",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(16, 76),
                AutoSize = true
            };
            card.Controls.Add(resLabel);

            string nativeRes = Screen.PrimaryScreen.Bounds.Width + "x" + Screen.PrimaryScreen.Bounds.Height;
            _resCombo = new ComboBox
            {
                Location = new Point(16, 96),
                Size = new Size(168, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDown
            };
            var resPresets = new List<string> { "2560x1440", nativeRes, "3440x1440", "2560x1080", "1920x1080", "3840x2160" };
            var seenRes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in resPresets)
            {
                if (seenRes.Add(r)) _resCombo.Items.Add(r);
            }
            _resCombo.Text = "2560x1440";
            card.Controls.Add(_resCombo);

            var scaleLabel = new Label
            {
                Text = "RENDER SCALE",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(202, 76),
                AutoSize = true
            };
            card.Controls.Add(scaleLabel);

            _scaleCombo = new ComboBox
            {
                Location = new Point(202, 96),
                Size = new Size(108, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _scaleCombo.Items.AddRange(new object[] { "0.67", "0.70", "0.75", "0.80", "0.85", "0.90", "1.00" });
            _scaleCombo.SelectedItem = "0.75";
            card.Controls.Add(_scaleCombo);

            var fpsLabel = new Label
            {
                Text = "FRAME RATE CAP",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(328, 76),
                AutoSize = true
            };
            card.Controls.Add(fpsLabel);

            _fpsCombo = new ComboBox
            {
                Location = new Point(328, 96),
                Size = new Size(116, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _fpsCombo.Items.AddRange(new object[] { "30 FPS", "40 FPS", "60 FPS", "Unlocked" });
            _fpsCombo.SelectedItem = "60 FPS";
            card.Controls.Add(_fpsCombo);

            // Row 2: FSR Upscaling + Checkboxes
            var fsrLabel = new Label
            {
                Text = "FSR UPSCALING (NEEDS .\\fidelityfx\\)",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(16, 138),
                AutoSize = true
            };
            card.Controls.Add(fsrLabel);

            _fsrCombo = new ComboBox
            {
                Location = new Point(16, 158),
                Size = new Size(168, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _fsrCombo.Items.AddRange(new object[] { "Off", "Quality (67%)", "Balanced (58%)", "Performance (50%)", "Ultra Perf (33%)" });
            _fsrCombo.SelectedItem = Directory.Exists(_fidelityFxDir) ? "Quality (67%)" : "Off";
            card.Controls.Add(_fsrCombo);

            _fsrFgBox = new CheckBox
            {
                Text = "FSR 2x Frame Gen",
                Checked = false,
                Location = new Point(202, 146),
                AutoSize = true,
                ForeColor = TextPrimary
            };
            _borderlessBox = new CheckBox
            {
                Text = "Borderless Fullscreen",
                Checked = true,
                Location = new Point(202, 172),
                AutoSize = true,
                ForeColor = TextPrimary
            };
            _waterFastBox = new CheckBox
            {
                Text = "Fast Water (No Dark Patches)",
                Checked = true,
                Location = new Point(368, 146),
                AutoSize = true,
                ForeColor = TextPrimary
            };
            _fpsOverlayBox = new CheckBox
            {
                Text = "In-Game FPS Counter",
                Checked = true,
                Location = new Point(368, 172),
                AutoSize = true,
                ForeColor = TextPrimary
            };
            card.Controls.Add(_fsrFgBox);
            card.Controls.Add(_borderlessBox);
            card.Controls.Add(_waterFastBox);
            card.Controls.Add(_fpsOverlayBox);

            var tipLabel = new Label
            {
                Text = "In-game: press F1 for live settings & mouse/key controls, F3 for stats HUD. Drop FidelityFX SDK 2.x into .\\fidelityfx\\ for FSR 4/3.1 + FG.",
                Font = new Font("Segoe UI", 7.8f),
                ForeColor = TextMuted,
                Location = new Point(16, 206),
                Size = new Size(540, 32)
            };
            card.Controls.Add(tipLabel);

            // Launch button
            _launchBtn = new Button
            {
                Text = "LAUNCH GAME",
                Location = new Point(24, 342),
                Size = new Size(572, 46),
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

            // Progress bar (visible during shader/pipeline pre-compilation)
            _progressBar = new ProgressBar
            {
                Location = new Point(24, 394),
                Size = new Size(572, 8),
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
                Location = new Point(24, 409),
                Size = new Size(410, 20)
            };
            Controls.Add(_statusLabel);

            _warmLink = new LinkLabel
            {
                Text = "Warm Cache",
                LinkColor = TextMuted,
                ActiveLinkColor = Color.White,
                VisitedLinkColor = TextMuted,
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(442, 409),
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
                Location = new Point(536, 409),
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

        private string ShaderWarmMarkerPath()
        {
            return Path.Combine(_baseDir, "cache", "shaders", ".warmed");
        }

        private string PipelineWarmMarkerPath()
        {
            return Path.Combine(_baseDir, "cache", "pipelines", ".warmed");
        }

        private bool IsShadersWarmed(string gameDir)
        {
            try
            {
                var marker = ShaderWarmMarkerPath();
                if (File.Exists(marker))
                {
                    var recorded = File.ReadAllText(marker).Trim();
                    if (string.Equals(recorded, gameDir, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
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

        private bool IsPipelinesWarmed()
        {
            if (!File.Exists(_pipelinesPath)) return true;
            try
            {
                if (File.Exists(PipelineWarmMarkerPath())) return true;
                var warmDone = Path.Combine(_baseDir, "cache", "pipelines", "warm-done.txt");
                if (File.Exists(warmDone) && new FileInfo(warmDone).Length > 1000000)
                    return true;
            }
            catch { }
            return false;
        }

        private void UpdateReadyStatus()
        {
            var exe = _exeBox.Text.Trim();
            var profileTag = File.Exists(_profilePath) ? "Profile loaded" : "No profile";
            if (!string.IsNullOrEmpty(exe) && File.Exists(exe))
            {
                var gameDir = Path.GetDirectoryName(exe);
                if (!IsShadersWarmed(gameDir) || !IsPipelinesWarmed())
                    _statusLabel.Text = "First run: shaders & pipelines will pre-compile automatically (" + profileTag + ").";
                else
                    _statusLabel.Text = "Ready  •  Cache warmed  •  " + profileTag;
            }
            else
            {
                _statusLabel.Text = "Ready  •  " + profileTag;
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
                    else if (k == "fps_cap" && _fpsCombo.Items.Contains(v)) _fpsCombo.SelectedItem = v;
                    else if (k == "fps_unlock") _fpsCombo.SelectedItem = (v == "0") ? "30 FPS" : "60 FPS";
                    else if (k == "fsr" && _fsrCombo.Items.Contains(v)) _fsrCombo.SelectedItem = v;
                    else if (k == "fsr_fg") _fsrFgBox.Checked = (v == "1");
                    else if (k == "borderless") _borderlessBox.Checked = (v != "0");
                    else if (k == "water_fast") _waterFastBox.Checked = (v != "0");
                    else if (k == "fps_overlay") _fpsOverlayBox.Checked = (v != "0");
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
                    "fps_cap=" + (_fpsCombo.SelectedItem != null ? _fpsCombo.SelectedItem.ToString() : "60 FPS"),
                    "fsr=" + (_fsrCombo.SelectedItem != null ? _fsrCombo.SelectedItem.ToString() : "Off"),
                    "fsr_fg=" + (_fsrFgBox.Checked ? "1" : "0"),
                    "borderless=" + (_borderlessBox.Checked ? "1" : "0"),
                    "water_fast=" + (_waterFastBox.Checked ? "1" : "0"),
                    "fps_overlay=" + (_fpsOverlayBox.Checked ? "1" : "0"),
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
            psi.EnvironmentVariables["VICTORY_LAUNCHER_DIR"] = _binDir;
            psi.EnvironmentVariables["VICTORY_CONTROLS_FILE"] = _controlsPath;

            if (File.Exists(_profilePath))
                psi.EnvironmentVariables["VICTORY_TITLE_PROFILE_DIR"] = _binDir;
            if (File.Exists(_bcpackPath))
                psi.EnvironmentVariables["VICTORY_BCPACK_TABLES"] = _bcpackPath;

            var res = _resCombo.Text.Trim();
            if (string.Equals(res, "2560x1440", StringComparison.OrdinalIgnoreCase))
            {
                psi.EnvironmentVariables["VICTORY_NATIVE_1440P"] = "1";
            }
            else if (!string.IsNullOrEmpty(res))
            {
                psi.EnvironmentVariables["VICTORY_OUTPUT_SIZE"] = res;
                psi.EnvironmentVariables["VICTORY_OUTPUT_WIDE"] = res;
            }

            psi.EnvironmentVariables["VICTORY_DISPLAY"] = _borderlessBox.Checked ? "borderless" : "fullscreen";
            psi.EnvironmentVariables["VICTORY_BORDERLESS"] = _borderlessBox.Checked ? "1" : "0";

            var fsrSel = _fsrCombo.SelectedItem != null ? _fsrCombo.SelectedItem.ToString() : "Off";
            bool hasFfx = Directory.Exists(_fidelityFxDir);
            if (hasFfx)
                psi.EnvironmentVariables["VICTORY_FIDELITYFX_DIR"] = _fidelityFxDir;

            if (hasFfx && fsrSel != "Off")
            {
                string mode = "quality";
                if (fsrSel.StartsWith("Balanced")) mode = "balanced";
                else if (fsrSel.StartsWith("Performance")) mode = "performance";
                else if (fsrSel.StartsWith("Ultra")) mode = "ultra_performance";
                psi.EnvironmentVariables["VICTORY_FSR_UPSCALE"] = mode;
                if (_fsrFgBox.Checked)
                    psi.EnvironmentVariables["VICTORY_FSR_FRAMEGEN"] = "1";
            }
            else
            {
                var scale = _scaleCombo.SelectedItem != null ? _scaleCombo.SelectedItem.ToString() : "0.75";
                psi.EnvironmentVariables["VICTORY_RENDER_SCALE"] = scale;
            }

            var fpsSel = _fpsCombo.SelectedItem != null ? _fpsCombo.SelectedItem.ToString() : "60 FPS";
            if (fpsSel == "40 FPS")
                psi.EnvironmentVariables["VICTORY_FRAME_INTERVAL_MS"] = "25";
            else if (fpsSel == "60 FPS")
                psi.EnvironmentVariables["VICTORY_FRAME_INTERVAL_MS"] = "16.667";
            else if (fpsSel == "Unlocked")
                psi.EnvironmentVariables["VICTORY_FRAME_INTERVAL_MS"] = "0";

            if (_waterFastBox.Checked)
                psi.EnvironmentVariables["VICTORY_WATER_LEAVE_OUT"] = "1";
            if (_fpsOverlayBox.Checked)
                psi.EnvironmentVariables["VICTORY_FPS_OVERLAY"] = "1";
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
                _skipWarmRequested = true;
                _launchBtn.Enabled = false;
                _statusLabel.Text = "Skipping remaining pre-compilation, launching game...";
                try { if (_warmProc != null && !_warmProc.HasExited) _warmProc.Kill(); } catch { }
                return;
            }

            string targetExe;
            if (!EnsureTargetExe(out targetExe)) return;

            var gameDir = Path.GetDirectoryName(targetExe);
            if (!IsShadersWarmed(gameDir) || !IsPipelinesWarmed())
            {
                await WarmAllAsync(gameDir, launchAfter: true);
            }

            await LaunchGameAsync(targetExe);
        }

        private async Task ManualWarmAsync()
        {
            if (_isWarming || _gameProc != null) return;
            string targetExe;
            if (!EnsureTargetExe(out targetExe)) return;
            var gameDir = Path.GetDirectoryName(targetExe);
            await WarmAllAsync(gameDir, launchAfter: false);
            UpdateReadyStatus();
        }

        private async Task WarmAllAsync(string gameDir, bool launchAfter)
        {
            var cacheDir = Path.Combine(_baseDir, "cache");
            var dataDir = Path.Combine(_baseDir, "data");
            Directory.CreateDirectory(cacheDir);
            Directory.CreateDirectory(dataDir);

            _isWarming = true;
            _skipWarmRequested = false;
            _browseBtn.Enabled = false;
            _warmLink.Enabled = false;
            _progressBar.Style = ProgressBarStyle.Marquee;
            _progressBar.Visible = true;
            _launchBtn.BackColor = Color.FromArgb(56, 59, 72);
            _launchBtn.Text = launchAfter ? "SKIP & LAUNCH NOW" : "CANCEL WARM-UP";

            try
            {
                // Stage 1: Translate Xbox shaders -> PC DXIL
                if (!IsShadersWarmed(gameDir))
                {
                    _statusLabel.Text = "Stage 1/2: Translating shaders (first run)...";
                    int code = await RunWarmStepAsync(
                        "shaders \"" + gameDir + "\"",
                        gameDir, cacheDir, dataDir,
                        line =>
                        {
                            var m = ShaderCountRx.Match(line);
                            if (m.Success)
                            {
                                var count = int.Parse(m.Groups[1].Value);
                                var secs = m.Groups[2].Value;
                                BeginInvoke((Action)(() =>
                                {
                                    if (_isWarming && !_skipWarmRequested)
                                        _statusLabel.Text = string.Format("Stage 1/2: Translating shaders... {0:N0} cached ({1}s)", count, secs);
                                }));
                            }
                        });
                    if (code == 0 && !_skipWarmRequested)
                    {
                        try
                        {
                            Directory.CreateDirectory(Path.GetDirectoryName(ShaderWarmMarkerPath()));
                            File.WriteAllText(ShaderWarmMarkerPath(), gameDir);
                        }
                        catch { }
                    }
                }

                // Stage 2: Pre-compile AMD D3D12 PSOs from pipelines.bin
                if (!_skipWarmRequested && !IsPipelinesWarmed())
                {
                    _statusLabel.Text = "Stage 2/2: Pre-compiling GPU pipelines (one-time)...";
                    int code = await RunWarmStepAsync(
                        "warm",
                        gameDir, cacheDir, dataDir,
                        line =>
                        {
                            var m = PipelineCountRx.Match(line);
                            if (m.Success)
                            {
                                var done = int.Parse(m.Groups[1].Value);
                                var total = int.Parse(m.Groups[2].Value);
                                var secs = m.Groups[3].Value;
                                int pct = total > 0 ? Math.Min(100, (int)((long)done * 100 / total)) : 0;
                                BeginInvoke((Action)(() =>
                                {
                                    if (_isWarming && !_skipWarmRequested)
                                    {
                                        _progressBar.Style = ProgressBarStyle.Continuous;
                                        _progressBar.Minimum = 0;
                                        _progressBar.Maximum = 100;
                                        _progressBar.Value = pct;
                                        _statusLabel.Text = string.Format("Stage 2/2: Compiling pipelines... {0:N0} / {1:N0} ({2}% • {3}s)", done, total, pct, secs);
                                    }
                                }));
                            }
                        });
                    if (code == 0 && !_skipWarmRequested)
                    {
                        try
                        {
                            Directory.CreateDirectory(Path.GetDirectoryName(PipelineWarmMarkerPath()));
                            File.WriteAllText(PipelineWarmMarkerPath(), "ok");
                        }
                        catch { }
                    }
                }

                if (!_skipWarmRequested)
                    _statusLabel.Text = launchAfter ? "Cache warmed! Launching..." : "Shader & pipeline cache warmed!";
            }
            catch (Exception ex)
            {
                _statusLabel.Text = "Pre-compile warning: " + ex.Message;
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

        private async Task<int> RunWarmStepAsync(string arguments, string gameDir, string cacheDir, string dataDir, Action<string> onLine)
        {
            var psi = new ProcessStartInfo
            {
                FileName = _runtimeExe,
                Arguments = arguments,
                WorkingDirectory = _baseDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            PopulateRuntimeEnv(psi, gameDir, cacheDir, dataDir);

            _warmProc = new Process { StartInfo = psi };
            _warmProc.Start();

            return await Task.Run(() =>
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
                        onLine(line.Trim());
                    }
                }
                catch { }
                _warmProc.WaitForExit();
                try { errDrain.Wait(1000); } catch { }
                return _warmProc.ExitCode;
            });
        }

        private void SeedPipelineHints(string cacheDir)
        {
            try
            {
                var pipeDir = Path.Combine(cacheDir, "pipelines");
                Directory.CreateDirectory(pipeDir);

                foreach (var name in new[] { "early-pipelines.txt", "slow-pipelines.txt" })
                {
                    var seedPath = Path.Combine(_binDir, name);
                    if (!File.Exists(seedPath)) continue;

                    var dstPath = Path.Combine(pipeDir, name);
                    if (!File.Exists(dstPath))
                    {
                        File.Copy(seedPath, dstPath, false);
                        continue;
                    }

                    var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var line in File.ReadAllLines(dstPath))
                    {
                        var trimmed = line.Trim();
                        if (trimmed.Length == 0) continue;
                        existing.Add(trimmed.Split(' ')[0]);
                    }

                    var toAppend = new List<string>();
                    foreach (var line in File.ReadAllLines(seedPath))
                    {
                        var trimmed = line.Trim();
                        if (trimmed.Length == 0) continue;
                        if (existing.Add(trimmed.Split(' ')[0]))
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
            _statusLabel.Text = "Launching " + Path.GetFileName(targetExe) + "... (F1 menu, F3 stats)";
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
