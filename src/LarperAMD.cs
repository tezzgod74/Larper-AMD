using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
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
        private readonly ComboBox _consoleCombo;
        private readonly CheckBox _skipIntroBox;
        private readonly CheckBox _perfOverlayBox;
        private readonly CheckBox _mapMarkersBox;
        private readonly CheckBox _modsBox;
        private readonly ComboBox _hudCombo;
        private readonly TextBox _addonsBox;
        private readonly ComboBox _mipBiasCombo;
        private readonly Button _launchBtn;
        private readonly ProgressBar _progressBar;
        private readonly Label _statusLabel;
        private readonly LinkLabel _logLink;

        private Process _gameProc;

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
            ClientSize = new Size(620, 602);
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
                Size = new Size(572, 412),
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
            var resPresets = new[] { "3840x1080", "2560x1440", nativeRes, "3440x1440", "2560x1080", "3840x1600", "3840x1200", "5120x1440", "5120x2160", "1920x1080", "3840x2160", "1664x936", "default" };
            var seenRes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in resPresets)
            {
                if (seenRes.Add(r)) _resCombo.Items.Add(r);
            }
            _resCombo.Text = "3840x1080";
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

            // Row 2: Input Mode + Console Profile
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
                Size = new Size(350, 28),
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

            var consoleLabel = new Label
            {
                Text = "CONSOLE PROFILE",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(384, 136),
                AutoSize = true
            };
            card.Controls.Add(consoleLabel);

            _consoleCombo = new ComboBox
            {
                Location = new Point(384, 156),
                Size = new Size(172, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _consoleCombo.Items.AddRange(new object[] { "Xbox Series X", "Xbox Series S" });
            _consoleCombo.SelectedIndex = 0;
            card.Controls.Add(_consoleCombo);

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
            // Mods: every .dll and .asi in .\mods beside the launcher is loaded by the
            // runtime at start. Unchecked sets LARP_NO_MODS=1, which loads none.
            _modsBox = new CheckBox
            {
                Text = "Load Mods (.\\mods)",
                Checked = true,
                Location = new Point(410, 194),
                AutoSize = true,
                ForeColor = TextPrimary
            };
            new ToolTip().SetToolTip(_modsBox,
                "Loads the .dll and .asi mods in the mods folder beside LarperAMD.exe. Uncheck to start the game without any mods.");
            card.Controls.Add(_skipIntroBox);
            card.Controls.Add(_perfOverlayBox);
            card.Controls.Add(_modsBox);

            // Row 4: Owned add-ons (LARP_OWNED_ADDONS)
            var addonsLabel = new Label
            {
                Text = "OWNED ADD-ONS  (store IDs separated by commas, or \"all\"; empty = none)",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(16, 224),
                AutoSize = true
            };
            card.Controls.Add(addonsLabel);

            _addonsBox = new TextBox
            {
                Location = new Point(16, 244),
                Size = new Size(540, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5f)
            };
            card.Controls.Add(_addonsBox);

            // Row 5: Texture sharpness under the upscaler (LARP_MIP_BIAS)
            var mipBiasLabel = new Label
            {
                Text = "TEXTURE SHARPNESS  (with the upscaler on)",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(16, 282),
                AutoSize = true
            };
            card.Controls.Add(mipBiasLabel);

            _mipBiasCombo = new ComboBox
            {
                Location = new Point(16, 302),
                Size = new Size(350, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _mipBiasCombo.Items.AddRange(new object[]
            {
                "Off (game default)",
                "Sharper (auto-soft, AMD FSR formula)",
                "Sharpest (auto, may shimmer)"
            });
            _mipBiasCombo.SelectedIndex = 0;
            card.Controls.Add(_mipBiasCombo);

            // HUD layout on ultrawide output (LARP_HUD_LAYOUT)
            var hudLabel = new Label
            {
                Text = "ULTRAWIDE HUD",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(384, 282),
                AutoSize = true
            };
            card.Controls.Add(hudLabel);

            _hudCombo = new ComboBox
            {
                Location = new Point(384, 302),
                Size = new Size(172, 28),
                BackColor = InputBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _hudCombo.Items.AddRange(new object[] { "Centered (16:9 area)", "In between", "Screen edges" });
            _hudCombo.SelectedIndex = 0;
            new ToolTip().SetToolTip(_hudCombo,
                "Where the HUD sits on a screen wider than 16:9: in the middle 16:9 area, partway out, or at the screen's edges. The pause map is held to the same width. Takes effect at the next launch.");
            card.Controls.Add(_hudCombo);

            // The player's own pause map markers (LARP_MAP_MARKERS)
            _mapMarkersBox = new CheckBox
            {
                Text = "Map Markers: SCOOP, Vehicle, Loot  (on the pause map, hold View + D-pad)",
                Checked = true,
                Location = new Point(16, 336),
                AutoSize = true,
                ForeColor = TextPrimary
            };
            new ToolTip().SetToolTip(_mapMarkersBox,
                "On the pause map, hold View and press D-pad left for SCOOP, up for Vehicle or right for Loot. Do the same on a marker to remove it. With mouse and keyboard: 1, 2 and 3. Markers are kept in map_markers.txt in the data folder, not in your saves.");
            card.Controls.Add(_mapMarkersBox);

            var tipLabel = new Label
            {
                Text = "In-game: press F10 for live FSR quality, sharpening & FSR Frame Generation settings, and F9 for live FPS/VRAM stats. Key bindings: .\\bindings.ini",
                Font = new Font("Segoe UI", 8f),
                ForeColor = TextMuted,
                Location = new Point(16, 364),
                Size = new Size(540, 36)
            };
            card.Controls.Add(tipLabel);

            // Launch button
            _launchBtn = new Button
            {
                Text = "LAUNCH GAME",
                Location = new Point(24, 506),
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

            // Progress bar (visible while fetching AMD FidelityFX DLLs if missing)
            _progressBar = new ProgressBar
            {
                Location = new Point(24, 558),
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
                Location = new Point(24, 571),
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
                Location = new Point(536, 571),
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
                    else if (k == "console_profile" && _consoleCombo.Items.Contains(v)) _consoleCombo.SelectedItem = v;
                    else if (k == "skip_intro") _skipIntroBox.Checked = (v != "0");
                    else if (k == "perf_overlay") _perfOverlayBox.Checked = (v == "1");
                    else if (k == "map_markers") _mapMarkersBox.Checked = (v != "0");
                    else if (k == "load_mods") _modsBox.Checked = (v != "0");
                    else if (k == "owned_addons") _addonsBox.Text = v;
                    else if (k == "hud_layout") _hudCombo.SelectedIndex = (v == "ultrawide") ? 2 : (v == "between") ? 1 : 0;
                    else if (k == "mip_bias")
                    {
                        if (v == "auto-soft") _mipBiasCombo.SelectedIndex = 1;
                        else if (v == "auto") _mipBiasCombo.SelectedIndex = 2;
                        else _mipBiasCombo.SelectedIndex = 0;
                    }
                }
            }
            catch { }
        }

        private string HudLayoutValue()
        {
            return _hudCombo.SelectedIndex == 2 ? "ultrawide" : _hudCombo.SelectedIndex == 1 ? "between" : "centered";
        }

        private void SaveSettings()
        {
            try
            {
                var lines = new[]
                {
                    "exe_path=" + _exeBox.Text.Trim(),
                    "output=" + _resCombo.Text.Trim(),
                    "fps_cap=" + (_fpsCombo.SelectedItem != null ? _fpsCombo.SelectedItem.ToString() : "60 FPS"),
                    "upscaler=" + (_upscalerCombo.SelectedItem != null ? _upscalerCombo.SelectedItem.ToString() : "AMD FSR (FSR 4 / 3.1 + FG)"),
                    "input_mode=" + (_inputCombo.SelectedItem != null ? _inputCombo.SelectedItem.ToString() : "Xbox Controller (Native XInput)"),
                    "console_profile=" + (_consoleCombo.SelectedItem != null ? _consoleCombo.SelectedItem.ToString() : "Xbox Series X"),
                    "skip_intro=" + (_skipIntroBox.Checked ? "1" : "0"),
                    "perf_overlay=" + (_perfOverlayBox.Checked ? "1" : "0"),
                    "map_markers=" + (_mapMarkersBox.Checked ? "1" : "0"),
                    "load_mods=" + (_modsBox.Checked ? "1" : "0"),
                    "owned_addons=" + _addonsBox.Text.Trim(),
                    "mip_bias=" + MipBiasValue(),
                    "hud_layout=" + HudLayoutValue(),
                };
                File.WriteAllLines(_iniPath, lines);
            }
            catch { }
        }

        // The LARP_MIP_BIAS value the Texture Sharpness choice stands for; empty is off.
        // Reads larper.env: LARP_NAME=value lines, blank lines and # comments skipped.
        // Only LARP_* names are taken; an empty value removes the variable.
        private static void ApplyUserEnv(ProcessStartInfo psi, string path)
        {
            if (!File.Exists(path)) return;
            try
            {
                foreach (var raw in File.ReadAllLines(path))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    var name = line.Substring(0, eq).Trim();
                    var value = line.Substring(eq + 1).Trim();
                    if (!name.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase)) continue;
                    if (value.Length == 0)
                        psi.EnvironmentVariables.Remove(name);
                    else
                        psi.EnvironmentVariables[name] = value;
                }
            }
            catch { }
        }

        private string MipBiasValue()
        {
            if (_mipBiasCombo.SelectedIndex == 1) return "auto-soft";
            if (_mipBiasCombo.SelectedIndex == 2) return "auto";
            return "";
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

            var consoleArg = (_consoleCombo.SelectedIndex == 1) ? "series-s" : "series-x";
            var args = "run \"" + targetExe + "\" --execute --console " + consoleArg;
            if (_skipIntroBox.Checked)
                args += " -- -skipToIIS";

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
            psi.EnvironmentVariables["LARP_D3D12_DRED"] = "1";

            if (Directory.Exists(_shaderReplaceDir))
                psi.EnvironmentVariables["LARP_SHADER_REPLACE"] = _shaderReplaceDir;

            psi.EnvironmentVariables["LARP_HUD_LAYOUT"] = HudLayoutValue();

            int inputIdx = _inputCombo.SelectedIndex;
            if (inputIdx == 0)
            {
                // Xbox Controller (Native XInput): disable KB+M completely and bypass SDL3
                psi.EnvironmentVariables["LARP_CONTROLS"] = "pad";
                psi.EnvironmentVariables["LARP_MAP_MOUSE"] = "0";
                psi.EnvironmentVariables["LARP_MOUSE_CAMERA"] = "0";
                psi.EnvironmentVariables["LARP_SDL_PATH"] = Path.Combine(_baseDir, "_xinput_only");
            }
            else if (inputIdx == 1)
            {
                // PlayStation / SDL3 Controller: disable KB+M completely, use bin\SDL3.dll
                psi.EnvironmentVariables["LARP_CONTROLS"] = "pad";
                psi.EnvironmentVariables["LARP_MAP_MOUSE"] = "0";
                psi.EnvironmentVariables["LARP_MOUSE_CAMERA"] = "0";
            }
            else if (inputIdx == 2)
            {
                // Mouse & Keyboard + Controller
                psi.EnvironmentVariables["LARP_CONTROLS"] = "auto";
                if (File.Exists(_bindingsPath))
                    psi.EnvironmentVariables["LARP_MNK_BINDINGS"] = _bindingsPath;
            }

            var fpsSel = _fpsCombo.SelectedItem != null ? _fpsCombo.SelectedItem.ToString() : "60 FPS";
            psi.EnvironmentVariables["LARP_FRAME_RATE"] = fpsSel.Split(' ')[0];

            var res = _resCombo.Text.Trim();
            if (!string.IsNullOrEmpty(res) && !string.Equals(res, "default", StringComparison.OrdinalIgnoreCase))
                psi.EnvironmentVariables["LARP_RESOLUTION"] = res;

            if (_perfOverlayBox.Checked)
                psi.EnvironmentVariables["LARP_PERF_OVERLAY"] = "1";

            psi.EnvironmentVariables["LARP_MAP_MARKERS"] = _mapMarkersBox.Checked ? "1" : "0";

            // Mods in .\mods load unless the box is unchecked.
            if (!_modsBox.Checked)
                psi.EnvironmentVariables["LARP_NO_MODS"] = "1";

            // Add-ons owned on the console account; unset means none.
            var addons = _addonsBox.Text.Trim();
            if (!string.IsNullOrEmpty(addons))
            {
                psi.EnvironmentVariables["LARP_OWNED_ADDONS"] = addons;
                // The VODKA-based runtime (1.9 on) reads LARP_OWNED, ids separated by commas.
                psi.EnvironmentVariables["LARP_OWNED"] =
                    string.Join(",", addons.Split(new[] { ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));
            }

            // Texture LOD bias while the upscaler is active; unset leaves the game's own.
            var mipBias = MipBiasValue();
            if (!string.IsNullOrEmpty(mipBias))
                psi.EnvironmentVariables["LARP_MIP_BIAS"] = mipBias;

            // Advanced: larper.env beside the launcher, one LARP_NAME=value per line
            // (# comments). Applied last, so it overrides the settings above.
            ApplyUserEnv(psi, Path.Combine(_baseDir, "larper.env"));

            _launchBtn.Text = "RUNNING...";
            _statusLabel.Text = "Running " + Path.GetFileName(targetExe) + "  (F10: FSR/FG menu, F9: stats)";
            _logLink.Visible = true;

            // Keep the last run's log as larper.prev.log, so two test runs can be compared.
            try
            {
                if (File.Exists(_logPath))
                    File.Copy(_logPath, Path.Combine(_baseDir, "larper.prev.log"), true);
            }
            catch { }

            try
            {
                _gameProc = new Process { StartInfo = psi };
                _gameProc.Start();

                int code = await Task.Run(() =>
                {
                    using (var log = new StreamWriter(_logPath, false, System.Text.Encoding.UTF8, 65536) { AutoFlush = true })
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
                _launchBtn.BackColor = AmdRed;
                _launchBtn.Text = "LAUNCH GAME";
            }
        }
    }
}
