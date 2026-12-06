using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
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
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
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
        private readonly string _fsrDir;
        private readonly string _iniPath;
        private readonly string _logPath;
        private readonly string _bindingsPath;
        private readonly string _runtimeExe;
        private readonly string _shaderReplaceDir;

        private readonly TextBox _exeBox;
        private readonly Button _browseBtn;
        private readonly ComboBox _resCombo;
        private readonly ComboBox _fpsCombo;
        private readonly ComboBox _upscalerCombo;
        private readonly ComboBox _inputCombo;
        private readonly CheckBox _skipIntroBox;
        private readonly CheckBox _perfOverlayBox;
        private readonly CheckBox _autoIsolateBox;
        private readonly Button _launchBtn;
        private readonly ProgressBar _progressBar;
        private readonly Label _statusLabel;
        private readonly LinkLabel _logLink;

        private Process _gameProc;

        private static readonly string[] DefaultSkipShaders = new[]
        {
            "878933b499cfa14d",
            "a567b9ef845fb680",
            "f16876929fa64f9f",
            "c1eee35dbc50a9ef",
        };
        private readonly HashSet<string> _skipShaders = new HashSet<string>(DefaultSkipShaders, StringComparer.OrdinalIgnoreCase);

        private static readonly Color BgDark = Color.FromArgb(20, 20, 24);
        private static readonly Color PanelDark = Color.FromArgb(30, 31, 38);
        private static readonly Color InputBg = Color.FromArgb(22, 23, 28);
        private static readonly Color BorderCol = Color.FromArgb(55, 57, 68);
        private static readonly Color TextPrimary = Color.FromArgb(242, 242, 246);
        private static readonly Color TextMuted = Color.FromArgb(156, 160, 174);
        private static readonly Color AmdRed = Color.FromArgb(220, 38, 38);
        private static readonly Color AmdRedHover = Color.FromArgb(239, 58, 58);

        // Official AMD FidelityFX SDK 2.4.0 signed binaries (GPUOpen)
        private const string FfxBaseUrl = "https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/raw/7539ae8b6568ad29ed78a753404351daf3b5cca7/Kits/FidelityFX/signedbin";
        private static readonly KeyValuePair<string, string>[] FfxFiles = new[]
        {
            new KeyValuePair<string, string>("amd_fidelityfx_loader_dx12.dll", "E2191D3C0828BE45EB8AFFD4E3EC0378F2293ADC345B772A7170EDCF3B021ECB"),
            new KeyValuePair<string, string>("amd_fidelityfx_upscaler_dx12.dll", "AAD4FCCCCB29084A655F9A4F9F613BD22C8C03FB4A0F8840148CC6543B4CCACE"),
            new KeyValuePair<string, string>("amd_fidelityfx_framegeneration_dx12.dll", "E6843252F58B0341A0D80F6A20BC0D840643EE95BC48C22CAC08745344577BB6"),
        };

        public LauncherForm()
        {
            _baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            _binDir = Path.Combine(_baseDir, "bin");
            _fsrDir = Path.Combine(_binDir, "fsr");
            _iniPath = Path.Combine(_baseDir, "larper.ini");
            _logPath = Path.Combine(_baseDir, "larper.log");
            _bindingsPath = Path.Combine(_baseDir, "bindings.ini");
            _runtimeExe = Path.Combine(_binDir, "larper-runtime.exe");
            _shaderReplaceDir = Path.Combine(_binDir, "shader-replace");

            Text = "Larper AMD";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(620, 488);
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
                Text = "Portable RDNA Launcher  •  Native AMD FSR 4 / 3.1, FSR Frame Gen & 8-Thread Engine",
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
                Size = new Size(572, 298),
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

            // Row 1: Resolution, Frame Rate, Upscaler
            var resLabel = new Label
            {
                Text = "OUTPUT RESOLUTION",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(16, 78),
                AutoSize = true
            };
            card.Controls.Add(resLabel);

            _resCombo = new ComboBox
            {
                Location = new Point(16, 98),
                Size = new Size(165, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDown
            };
            var nativeRes = Screen.PrimaryScreen != null
                ? Screen.PrimaryScreen.Bounds.Width + "x" + Screen.PrimaryScreen.Bounds.Height
                : "2560x1440";
            var resPresets = new[] { "2560x1440", nativeRes, "3440x1440", "2560x1080", "3840x1600", "5120x1440", "1920x1080", "3840x2160", "1664x936", "default" };
            var seenRes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in resPresets)
            {
                if (seenRes.Add(r)) _resCombo.Items.Add(r);
            }
            _resCombo.Text = nativeRes;
            card.Controls.Add(_resCombo);

            var fpsLabel = new Label
            {
                Text = "FRAME RATE CAP",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(199, 78),
                AutoSize = true
            };
            card.Controls.Add(fpsLabel);

            _fpsCombo = new ComboBox
            {
                Location = new Point(199, 98),
                Size = new Size(118, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _fpsCombo.Items.AddRange(new object[] { "60 FPS", "40 FPS", "30 FPS" });
            _fpsCombo.SelectedItem = "60 FPS";
            card.Controls.Add(_fpsCombo);

            var upLabel = new Label
            {
                Text = "UPSCALER",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(335, 78),
                AutoSize = true
            };
            card.Controls.Add(upLabel);

            _upscalerCombo = new ComboBox
            {
                Location = new Point(335, 98),
                Size = new Size(221, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _upscalerCombo.Items.AddRange(new object[] { "AMD FSR (FSR 4 / 3.1 + FG)", "Title Default (Off)" });
            _upscalerCombo.SelectedIndex = 0;
            card.Controls.Add(_upscalerCombo);

            // Row 2: Input Mode
            var inputLabel = new Label
            {
                Text = "INPUT MODE",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(16, 136),
                AutoSize = true
            };
            card.Controls.Add(inputLabel);

            _inputCombo = new ComboBox
            {
                Location = new Point(16, 156),
                Size = new Size(540, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _inputCombo.Items.AddRange(new object[]
            {
                "Xbox Controller (Native XInput)",
                "PlayStation / SDL3 Controller",
                "Mouse & Keyboard + Controller (bindings.ini)"
            });
            _inputCombo.SelectedIndex = 0;
            card.Controls.Add(_inputCombo);

            // Row 3: Checkboxes
            _skipIntroBox = new CheckBox
            {
                Text = "Skip Intro Video",
                Checked = true,
                Location = new Point(16, 194),
                AutoSize = true,
                ForeColor = TextPrimary
            };
            _perfOverlayBox = new CheckBox
            {
                Text = "Show Performance Overlay (F9)",
                Checked = false,
                Location = new Point(199, 194),
                AutoSize = true,
                ForeColor = TextPrimary
            };
            card.Controls.Add(_skipIntroBox);
            card.Controls.Add(_perfOverlayBox);

            _autoIsolateBox = new CheckBox
            {
                Text = "Auto-isolate AMD shader crashes (first-launch debug)",
                Checked = false,
                Location = new Point(16, 222),
                AutoSize = true,
                ForeColor = TextPrimary
            };
            card.Controls.Add(_autoIsolateBox);

            var tipLabel = new Label
            {
                Text = "In-game: press F10 for live FSR quality, sharpening & FSR Frame Generation settings, and F9 for live FPS/VRAM stats. Key bindings: .\\bindings.ini",
                Font = new Font("Segoe UI", 8f),
                ForeColor = TextMuted,
                Location = new Point(16, 250),
                Size = new Size(540, 36)
            };
            card.Controls.Add(tipLabel);

            // Launch button
            _launchBtn = new Button
            {
                Text = "LAUNCH GAME",
                Location = new Point(24, 392),
                Size = new Size(572, 46),
                FlatStyle = FlatStyle.Flat,
                BackColor = AmdRed,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _launchBtn.FlatAppearance.BorderSize = 0;
            _launchBtn.MouseEnter += (s, e) => { if (_launchBtn.Enabled) _launchBtn.BackColor = AmdRedHover; };
            _launchBtn.MouseLeave += (s, e) => { if (_launchBtn.Enabled) _launchBtn.BackColor = AmdRed; };
            _launchBtn.Click += async (s, e) => await LaunchGameAsync();
            Controls.Add(_launchBtn);

            // Progress bar (visible while fetching AMD FidelityFX DLLs or isolating shaders)
            _progressBar = new ProgressBar
            {
                Location = new Point(24, 444),
                Size = new Size(572, 6),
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
                Location = new Point(24, 457),
                Size = new Size(480, 20)
            };
            Controls.Add(_statusLabel);

            _logLink = new LinkLabel
            {
                Text = "Open Log",
                LinkColor = TextMuted,
                ActiveLinkColor = Color.White,
                VisitedLinkColor = TextMuted,
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(536, 457),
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

        private bool HasFidelityFx()
        {
            foreach (var f in FfxFiles)
            {
                if (!File.Exists(Path.Combine(_fsrDir, f.Key))) return false;
            }
            return true;
        }

        private void UpdateReadyStatus()
        {
            var fsrStatus = HasFidelityFx() ? "AMD FSR 4/3.1 + FG ready" : "AMD FidelityFX will download on launch";
            var srStatus = Directory.Exists(_shaderReplaceDir) ? "HLSL shader pack active" : "Standard shaders";
            _statusLabel.Text = "Ready  •  " + fsrStatus + "  •  " + srStatus;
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
                    else if (k == "fps_cap" && _fpsCombo.Items.Contains(v)) _fpsCombo.SelectedItem = v;
                    else if (k == "upscaler" && _upscalerCombo.Items.Contains(v)) _upscalerCombo.SelectedItem = v;
                    else if (k == "input_mode" && _inputCombo.Items.Contains(v)) _inputCombo.SelectedItem = v;
                    else if (k == "skip_intro") _skipIntroBox.Checked = (v != "0");
                    else if (k == "perf_overlay") _perfOverlayBox.Checked = (v == "1");
                    else if (k == "auto_isolate") _autoIsolateBox.Checked = (v == "1");
                    else if (k == "skip_shaders")
                    {
                        foreach (var part in v.Split(','))
                        {
                            var h = part.Trim().ToLowerInvariant();
                            if (IsValidShaderHash(h)) _skipShaders.Add(h);
                        }
                    }
                }
            }
            catch { }
        }

        private static bool IsValidShaderHash(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length != 16) return false;
            for (int i = 0; i < 16; i++)
            {
                char c = s[i];
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!hex) return false;
            }
            return true;
        }

        private void SaveSettings()
        {
            try
            {
                var sortedSkips = _skipShaders.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
                var lines = new[]
                {
                    "exe_path=" + _exeBox.Text.Trim(),
                    "output=" + _resCombo.Text.Trim(),
                    "fps_cap=" + (_fpsCombo.SelectedItem != null ? _fpsCombo.SelectedItem.ToString() : "60 FPS"),
                    "upscaler=" + (_upscalerCombo.SelectedItem != null ? _upscalerCombo.SelectedItem.ToString() : "AMD FSR (FSR 4 / 3.1 + FG)"),
                    "input_mode=" + (_inputCombo.SelectedItem != null ? _inputCombo.SelectedItem.ToString() : "Xbox Controller (Native XInput)"),
                    "skip_intro=" + (_skipIntroBox.Checked ? "1" : "0"),
                    "perf_overlay=" + (_perfOverlayBox.Checked ? "1" : "0"),
                    "auto_isolate=" + (_autoIsolateBox.Checked ? "1" : "0"),
                    "skip_shaders=" + string.Join(",", sortedSkips),
                };
                File.WriteAllLines(_iniPath, lines);
            }
            catch { }
        }

        private static string ComputeSha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(path))
            {
                var hash = sha.ComputeHash(fs);
                return BitConverter.ToString(hash).Replace("-", "");
            }
        }

        private async Task EnsureFidelityFxAsync()
        {
            if (HasFidelityFx()) return;
            Directory.CreateDirectory(_fsrDir);
            _progressBar.Visible = true;
            try
            {
                using (var wc = new WebClient())
                {
                    foreach (var kv in FfxFiles)
                    {
                        var dst = Path.Combine(_fsrDir, kv.Key);
                        if (File.Exists(dst)) continue;
                        _statusLabel.Text = "Downloading " + kv.Key + " (AMD GPUOpen)...";
                        var tmp = dst + ".part";
                        await wc.DownloadFileTaskAsync(new Uri(FfxBaseUrl + "/" + kv.Key), tmp);
                        var actual = ComputeSha256(tmp);
                        if (!string.Equals(actual, kv.Value, StringComparison.OrdinalIgnoreCase))
                        {
                            try { File.Delete(tmp); } catch { }
                            throw new Exception("SHA-256 mismatch for " + kv.Key);
                        }
                        if (File.Exists(dst)) File.Delete(dst);
                        File.Move(tmp, dst);
                    }
                }
            }
            catch (Exception ex)
            {
                _statusLabel.Text = "FSR download skipped (" + ex.Message + "); launching with default upscaler...";
            }
            finally
            {
                _progressBar.Visible = false;
            }
        }

        private async Task LaunchGameAsync()
        {
            var targetExe = _exeBox.Text.Trim();
            if (string.IsNullOrEmpty(targetExe) || !File.Exists(targetExe))
            {
                BrowseExe();
                targetExe = _exeBox.Text.Trim();
                if (string.IsNullOrEmpty(targetExe) || !File.Exists(targetExe))
                {
                    _statusLabel.Text = "Please select a valid Scarlett executable.";
                    return;
                }
            }

            if (!File.Exists(_runtimeExe))
            {
                MessageBox.Show(this, "Missing runtime executable:\n" + _runtimeExe, "Larper AMD", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            SaveSettings();

            _launchBtn.Enabled = false;
            _browseBtn.Enabled = false;
            _launchBtn.BackColor = Color.FromArgb(80, 40, 40);
            _launchBtn.Text = "PREPARING...";

            bool useFsr = _upscalerCombo.SelectedIndex == 0;
            if (useFsr && !HasFidelityFx())
            {
                await EnsureFidelityFxAsync();
            }

            var gameDir = Path.GetDirectoryName(targetExe);
            var cacheDir = Path.Combine(_baseDir, "cache");
            var dataDir = Path.Combine(_baseDir, "data");
            Directory.CreateDirectory(cacheDir);
            Directory.CreateDirectory(dataDir);

            try
            {
                foreach (var p in Process.GetProcessesByName("larper-runtime"))
                {
                    try { p.Kill(); } catch { }
                }
            }
            catch { }

            var args = "run \"" + targetExe + "\" --execute --console series-x";
            if (_skipIntroBox.Checked)
                args += " -- -skipToIIS";

            var diagDir = Path.Combine(cacheDir, "shader-diag");
            bool autoIsolate = _autoIsolateBox.Checked;
            if (autoIsolate) Directory.CreateDirectory(diagDir);

            int maxPasses = autoIsolate ? 6 : 1;
            int totalIsolated = 0;

            try
            {
                for (int pass = 1; pass <= maxPasses; pass++)
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = _runtimeExe,
                        Arguments = args,
                        WorkingDirectory = _baseDir,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardError = true,
                        RedirectStandardOutput = true,
                    };

                    // Clear inherited LARP_* vars
                    var toRemove = new List<string>();
                    foreach (string key in psi.EnvironmentVariables.Keys)
                    {
                        if (key.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase))
                            toRemove.Add(key);
                    }
                    foreach (var key in toRemove) psi.EnvironmentVariables.Remove(key);

                    psi.EnvironmentVariables["LARP_GAME_DIR"] = gameDir;
                    psi.EnvironmentVariables["LARP_CACHE_DIR"] = cacheDir;
                    psi.EnvironmentVariables["LARP_DATA_DIR"] = dataDir;
                    psi.EnvironmentVariables["LARP_FSR_PATH"] = _fsrDir;
                    psi.EnvironmentVariables["LARP_UPSCALER"] = useFsr ? "fsr" : "off";

                    if (Directory.Exists(_shaderReplaceDir))
                        psi.EnvironmentVariables["LARP_SHADER_REPLACE"] = _shaderReplaceDir;

                    int inputIdx = _inputCombo.SelectedIndex;
                    if (inputIdx == 0)
                    {
                        // Xbox Controller (Native XInput): bypass SDL3 & M&K hooks for direct XInput
                        psi.EnvironmentVariables["LARP_SDL_PATH"] = Path.Combine(_baseDir, "_xinput_only");
                    }
                    else if (inputIdx == 2 && File.Exists(_bindingsPath))
                    {
                        // Mouse & Keyboard + Controller (SDL3 + bindings.ini)
                        psi.EnvironmentVariables["LARP_MNK_BINDINGS"] = _bindingsPath;
                    }
                    // inputIdx == 1: PlayStation / SDL3 Controller (uses bin\SDL3.dll without M&K hooks)

                    var fpsSel = _fpsCombo.SelectedItem != null ? _fpsCombo.SelectedItem.ToString() : "60 FPS";
                    psi.EnvironmentVariables["LARP_FRAME_RATE"] = fpsSel.Split(' ')[0];

                    var res = _resCombo.Text.Trim();
                    if (!string.IsNullOrEmpty(res) && !string.Equals(res, "default", StringComparison.OrdinalIgnoreCase))
                        psi.EnvironmentVariables["LARP_RESOLUTION"] = res;

                    if (_perfOverlayBox.Checked)
                        psi.EnvironmentVariables["LARP_PERF_OVERLAY"] = "1";

                    if (_skipShaders.Count > 0)
                        psi.EnvironmentVariables["LARP_SKIP_PIPELINES"] = string.Join(",", _skipShaders);

                    if (autoIsolate)
                        psi.EnvironmentVariables["LARP_SHADER_SAVE"] = diagDir;

                    _launchBtn.Text = autoIsolate && pass > 1 ? "RUNNING (PASS " + pass + ")..." : "RUNNING...";
                    _statusLabel.Text = "Running " + Path.GetFileName(targetExe) + "  (F10: FSR/FG menu, F9: stats)";
                    _logLink.Visible = true;

                    _gameProc = new Process { StartInfo = psi };
                    _gameProc.Start();

                    bool sawAmdCompilerCrash = false;
                    int code = await Task.Run(() =>
                    {
                        using (var log = new StreamWriter(_logPath, false, System.Text.Encoding.UTF8, 65536))
                        {
                            var errTask = Task.Run(() =>
                            {
                                string line;
                                while ((line = _gameProc.StandardError.ReadLine()) != null)
                                {
                                    if (line.IndexOf("amdxc64.dll", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        line.IndexOf("amdxc32.dll", StringComparison.OrdinalIgnoreCase) >= 0)
                                        sawAmdCompilerCrash = true;
                                    lock (log) { log.WriteLine(line); }
                                }
                            });
                            var outTask = Task.Run(() =>
                            {
                                string line;
                                while ((line = _gameProc.StandardOutput.ReadLine()) != null)
                                {
                                    if (line.IndexOf("amdxc64.dll", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        line.IndexOf("amdxc32.dll", StringComparison.OrdinalIgnoreCase) >= 0)
                                        sawAmdCompilerCrash = true;
                                    lock (log) { log.WriteLine(line); }
                                }
                            });
                            _gameProc.WaitForExit();
                            Task.WaitAll(errTask, outTask);
                            log.Flush();
                            return _gameProc.ExitCode;
                        }
                    });

                    if (sawAmdCompilerCrash && autoIsolate)
                    {
                        _launchBtn.Text = "ISOLATING SHADERS...";
                        var found = await IsolateCrashingShadersAsync(diagDir);
                        if (found.Count > 0)
                        {
                            foreach (var h in found) _skipShaders.Add(h);
                            totalIsolated += found.Count;
                            SaveSettings();
                            _statusLabel.Text = "Isolated " + found.Count + " bad AMD shader(s) (total skipped: " + _skipShaders.Count + ") — relaunching...";
                            continue;
                        }
                        _statusLabel.Text = "AMD compiler crash detected, but no single shader reproduced it. Check larper.log.";
                        break;
                    }
                    else if (sawAmdCompilerCrash)
                    {
                        _statusLabel.Text = "AMD shader compiler crash detected! Enable 'Auto-isolate AMD shader crashes' and relaunch.";
                        break;
                    }

                    _statusLabel.Text = totalIsolated > 0
                        ? "Game exited (code " + code + "). Auto-skipped " + totalIsolated + " new AMD shader(s) saved to larper.ini."
                        : "Game exited (code " + code + "). Saves stored in .\\data\\";
                    break;
                }
            }
            catch (Exception ex)
            {
                _statusLabel.Text = "Launch failed: " + ex.Message;
                MessageBox.Show(this, "Failed to launch:\n" + ex.Message, "Larper AMD", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _gameProc = null;
                _progressBar.Visible = false;
                _progressBar.Style = ProgressBarStyle.Marquee;
                _launchBtn.Enabled = true;
                _browseBtn.Enabled = true;
                _launchBtn.BackColor = AmdRed;
                _launchBtn.Text = "LAUNCH GAME";
            }
        }

        private async Task<List<string>> IsolateCrashingShadersAsync(string diagDir)
        {
            var found = new List<string>();
            if (!Directory.Exists(diagDir)) return found;

            // Scan compute shaders first (vast majority of AMD DXIL compiler crashes), then vertex/pixel if needed
            var computeFiles = Directory.GetFiles(diagDir, "*.compute.cdxil")
                .Where(f => !IsAlreadySkippedFile(f))
                .OrderByDescending(f => File.GetLastWriteTimeUtc(f))
                .ToArray();

            found.AddRange(await ScanShaderBatchAsync(computeFiles, "compute"));
            if (found.Count > 0) return found;

            var otherFiles = Directory.GetFiles(diagDir, "*.cdxil")
                .Where(f => !f.EndsWith(".compute.cdxil", StringComparison.OrdinalIgnoreCase) && !IsAlreadySkippedFile(f))
                .OrderByDescending(f => File.GetLastWriteTimeUtc(f))
                .ToArray();

            found.AddRange(await ScanShaderBatchAsync(otherFiles, "graphics"));
            return found;
        }

        private bool IsAlreadySkippedFile(string path)
        {
            var name = Path.GetFileName(path);
            var dot = name.IndexOf('.');
            if (dot != 16) return false;
            return _skipShaders.Contains(name.Substring(0, 16));
        }

        private async Task<List<string>> ScanShaderBatchAsync(string[] files, string label)
        {
            var crashed = new ConcurrentBag<string>();
            if (files.Length == 0) return new List<string>();

            _progressBar.Style = ProgressBarStyle.Continuous;
            _progressBar.Minimum = 0;
            _progressBar.Maximum = files.Length;
            _progressBar.Value = 0;
            _progressBar.Visible = true;

            int done = 0;
            var sem = new SemaphoreSlim(4);
            var tasks = new List<Task>();

            foreach (var file in files)
            {
                var path = file;
                tasks.Add(Task.Run(async () =>
                {
                    await sem.WaitAsync();
                    try
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = _runtimeExe,
                            Arguments = "translate --pipelines --jobs 1 \"" + path + "\"",
                            WorkingDirectory = _binDir,
                            UseShellExecute = false,
                            CreateNoWindow = true,
                        };
                        using (var p = Process.Start(psi))
                        {
                            if (p != null)
                            {
                                p.WaitForExit(15000);
                                if (!p.HasExited)
                                {
                                    try { p.Kill(); } catch { }
                                }
                                else if (p.ExitCode < 0)
                                {
                                    var name = Path.GetFileName(path);
                                    var dot = name.IndexOf('.');
                                    if (dot == 16)
                                    {
                                        var h = name.Substring(0, 16).ToLowerInvariant();
                                        if (IsValidShaderHash(h)) crashed.Add(h);
                                    }
                                }
                            }
                        }
                    }
                    catch { }
                    finally
                    {
                        sem.Release();
                        int cur = Interlocked.Increment(ref done);
                        try
                        {
                            BeginInvoke((Action)(() =>
                            {
                                if (cur <= _progressBar.Maximum) _progressBar.Value = cur;
                                _statusLabel.Text = "Isolating AMD " + label + " shaders: " + cur + " / " + files.Length + " (found " + crashed.Count + ")";
                            }));
                        }
                        catch { }
                    }
                }));
            }

            await Task.WhenAll(tasks);
            sem.Dispose();
            return crashed.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
    }
}
