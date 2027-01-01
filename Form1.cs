using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;
using Vortice.D3DCompiler;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using static Vortice.Direct3D11.D3D11;

namespace FakeHDRTool2
{
    // 0. PERSISTENT USER SETTINGS MODEL
    public class AppSettings
    {
        public string ActiveProfile { get; set; } = "Real Life";
        public float PeakBoost { get; set; } = 0.35f;
        public float Contrast { get; set; } = 0.25f;
        public float BloomAmount { get; set; } = 0.12f;
        public float Vibrance { get; set; } = 0.14f;
        public float Temperature { get; set; } = 0.01f;
    }

    // 1. CUSTOM ANTI-ALIASED MODERN SLIDER
    public class ModernSlider : Control
    {
        public string Title { get; set; } = "";
        public float MinValue { get; set; } = 0f;
        public float MaxValue { get; set; } = 1f;
        public Color AccentStart { get; set; } = Color.FromArgb(14, 165, 233);
        public Color AccentEnd { get; set; } = Color.FromArgb(99, 102, 241);
        public Func<float, string> Formatter { get; set; } = v => $"{v:0.00}";
        public event EventHandler? ValueChanged;

        private float _value;
        public float Value
        {
            get => _value;
            set
            {
                float clamped = Math.Clamp(value, MinValue, MaxValue);
                if (Math.Abs(_value - clamped) > 0.0001f)
                {
                    _value = clamped;
                    Invalidate();
                    ValueChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        private bool _dragging;
        private bool _hovering;

        public ModernSlider()
        {
            this.DoubleBuffered = true;
            this.Height = 36;
            this.Cursor = Cursors.Hand;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                UpdateFromMouse(e.X);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging) UpdateFromMouse(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _dragging = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnMouseEnter(EventArgs e) { _hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovering = false; Invalidate(); base.OnMouseLeave(e); }

        private void UpdateFromMouse(int mouseX)
        {
            int pad = 6;
            float ratio = Math.Clamp((mouseX - pad) / (float)(this.Width - pad * 2), 0f, 1f);
            Value = MinValue + ratio * (MaxValue - MinValue);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using var titleBrush = new SolidBrush(Color.FromArgb(208, 214, 226));
            using var valBrush = new SolidBrush(Color.FromArgb(56, 189, 248));
            using var titleFont = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            using var valFont = new Font("Segoe UI", 8.25f, FontStyle.Bold);

            g.DrawString(Title, titleFont, titleBrush, 2, 0);
            string valText = Formatter(Value);
            var valSize = g.MeasureString(valText, valFont);
            g.DrawString(valText, valFont, valBrush, this.Width - valSize.Width - 2, 0);

            int pad = 6;
            int trackY = 23;
            int trackH = 4;
            int trackW = this.Width - pad * 2;
            float pct = (Value - MinValue) / (MaxValue - MinValue);
            int fillW = (int)(trackW * pct);

            using var bgPath = UIHelper.GetRoundedRect(new Rectangle(pad, trackY, trackW, trackH), 2);
            using var bgBrush = new SolidBrush(Color.FromArgb(38, 42, 53));
            g.FillPath(bgBrush, bgPath);

            if (fillW > 2)
            {
                using var fillPath = UIHelper.GetRoundedRect(new Rectangle(pad, trackY, fillW, trackH), 2);
                using var gradBrush = new LinearGradientBrush(
                    new Point(pad, trackY), new Point(pad + trackW, trackY),
                    AccentStart, AccentEnd);
                g.FillPath(gradBrush, fillPath);
            }

            int thumbSize = _dragging || _hovering ? 12 : 10;
            int thumbX = pad + fillW - thumbSize / 2;
            int thumbY = trackY + trackH / 2 - thumbSize / 2;

            if (_dragging || _hovering)
            {
                using var glowBrush = new SolidBrush(Color.FromArgb(65, 56, 189, 248));
                g.FillEllipse(glowBrush, thumbX - 3, thumbY - 3, thumbSize + 6, thumbSize + 6);
            }

            using var thumbBrush = new SolidBrush(Color.White);
            g.FillEllipse(thumbBrush, thumbX, thumbY, thumbSize, thumbSize);
        }
    }

    // 2. CUSTOM ROUNDED PILL BUTTON
    public class PillButton : Control
    {
        public bool IsSelected { get; set; }
        public bool IsPrimary { get; set; }
        private bool _hovering;

        public PillButton()
        {
            this.DoubleBuffered = true;
            this.Cursor = Cursors.Hand;
            this.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
        }

        protected override void OnMouseEnter(EventArgs e) { _hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovering = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var rect = new Rectangle(0, 0, this.Width - 1, this.Height - 1);
            using var path = UIHelper.GetRoundedRect(rect, IsPrimary ? 8 : 6);

            Color fillColor;
            Color borderColor;
            Color textColor;

            if (IsPrimary)
            {
                fillColor = IsSelected ? Color.FromArgb(14, 165, 233) : (_hovering ? Color.FromArgb(52, 58, 72) : Color.FromArgb(40, 45, 57));
                borderColor = IsSelected ? Color.FromArgb(56, 189, 248) : Color.FromArgb(62, 69, 86);
                textColor = Color.White;
            }
            else if (IsSelected)
            {
                fillColor = Color.FromArgb(22, 54, 78);
                borderColor = Color.FromArgb(56, 189, 248);
                textColor = Color.FromArgb(125, 211, 252);
            }
            else
            {
                fillColor = _hovering ? Color.FromArgb(36, 41, 53) : Color.FromArgb(26, 30, 39);
                borderColor = Color.FromArgb(44, 50, 64);
                textColor = Color.FromArgb(205, 212, 226);
            }

            using var fillBrush = new SolidBrush(fillColor);
            using var borderPen = new Pen(borderColor, 1f);
            using var textBrush = new SolidBrush(textColor);

            g.FillPath(fillBrush, path);
            g.DrawPath(borderPen, path);

            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(this.Text, this.Font, textBrush, new RectangleF(0, 0, this.Width, this.Height), sf);
        }
    }

    public static class UIHelper
    {
        public static GraphicsPath GetRoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // 3. GITHUB RELEASE CONTROL PANEL UI
    public partial class Form1 : Form
    {
        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        private const int HOTKEY_TOGGLE = 1; // F10
        private const int HOTKEY_MENU = 2;   // Insert

        private static readonly string ConfigDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AutoHDRPro");
        private static readonly string ConfigPath = Path.Combine(ConfigDir, "settings.json");

        private AppSettings _settings = new();
        private HdrOverlayForm _overlay = null!;
        private NotifyIcon _trayIcon = null!;

        private ModernSlider _sldPeakBoost = null!;
        private ModernSlider _sldContrast = null!;
        private ModernSlider _sldBloom = null!;
        private ModernSlider _sldVibrance = null!;
        private ModernSlider _sldTemp = null!;
        private ModernSlider _sldSplit = null!;
        private PillButton _btnToggle = null!;
        private PillButton[] _profileButtons = Array.Empty<PillButton>();
        private bool _isActive = true;
        private bool _suppressSave = false;

        public Form1()
        {
            LoadSettings();
            BuildReleaseUI();
            SetupSystemTray();
        }

        private void LoadSettings()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    _settings = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                }
            }
            catch { _settings = new AppSettings(); }
        }

        private void SaveSettings()
        {
            if (_suppressSave) return;
            try
            {
                Directory.CreateDirectory(ConfigDir);
                _settings.PeakBoost = _sldPeakBoost.Value;
                _settings.Contrast = _sldContrast.Value;
                _settings.BloomAmount = _sldBloom.Value;
                _settings.Vibrance = _sldVibrance.Value;
                _settings.Temperature = _sldTemp.Value;
                File.WriteAllText(ConfigPath, JsonSerializer.Serialize(_settings, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        private void BuildReleaseUI()
        {
            this.Text = "Auto HDR Pro";
            this.Size = new Size(324, 488);
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(14, 16, 21);
            this.ForeColor = Color.White;
            this.DoubleBuffered = true;

            // Apply smooth rounded window corners
            this.Region = new Region(UIHelper.GetRoundedRect(new Rectangle(0, 0, this.Width, this.Height), 12));

            // Draggable Header
            var headerPanel = new Panel
            {
                Location = new Point(1, 1),
                Size = new Size(this.Width - 2, 48),
                BackColor = Color.FromArgb(20, 23, 31)
            };
            headerPanel.MouseDown += DragWindow;

            var lblTitle = new Label
            {
                Text = "AUTO HDR PRO",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 189, 248),
                Location = new Point(16, 8),
                AutoSize = true
            };
            lblTitle.MouseDown += DragWindow;

            var lblBadge = new Label
            {
                Text = "v1.0",
                Font = new Font("Segoe UI", 7f, FontStyle.Bold),
                ForeColor = Color.FromArgb(125, 211, 252),
                BackColor = Color.FromArgb(24, 58, 84),
                Location = new Point(128, 11),
                Padding = new Padding(4, 1, 4, 1),
                AutoSize = true
            };

            var lblSub = new Label
            {
                Text = "DX11 Real-Time Luminance Engine",
                Font = new Font("Segoe UI", 7.5f),
                ForeColor = Color.FromArgb(125, 133, 150),
                Location = new Point(17, 27),
                AutoSize = true
            };
            lblSub.MouseDown += DragWindow;

            var btnMinimize = CreateHeaderBtn("—", 258, (s, e) => MinimizeToTray());
            var btnClose = CreateHeaderBtn("✕", 288, (s, e) => this.Close(), isClose: true);
            headerPanel.Controls.AddRange(new Control[] { lblTitle, lblBadge, lblSub, btnMinimize, btnClose });

            int leftX = 16;
            int sliderW = 292;

            // Tone Sliders
            _sldPeakBoost = CreateSlider("Specular Highlight Peak", 0f, 1.0f, _settings.PeakBoost, leftX, 58, sliderW, v => $"{(int)(400 + v * 600)} Nits");
            _sldContrast = CreateSlider("Dynamic Contrast & Blacks", 0f, 1.0f, _settings.Contrast, leftX, 98, sliderW, v => $"{(int)(v * 100)}%");
            _sldBloom = CreateSlider("Soft Optical Bloom", 0f, 1.0f, _settings.BloomAmount, leftX, 138, sliderW, v => $"{(int)(v * 100)}%");
            _sldVibrance = CreateSlider("Natural Color Depth", 0f, 0.6f, _settings.Vibrance, leftX, 178, sliderW, v => $"{(int)(v * 166)}%");
            _sldTemp = CreateSlider("White Balance", -0.20f, 0.20f, _settings.Temperature, leftX, 218, sliderW, v =>
                Math.Abs(v) < 0.008f ? "6500K D65" : (v > 0 ? $"{(int)(6500 - v * 4000)}K Warm" : $"{(int)(6500 - v * 6000)}K Cool"));

            // Split-Screen Comparison Slider
            _sldSplit = new ModernSlider
            {
                Title = "Before / After Split Line",
                MinValue = 0f,
                MaxValue = 1f,
                Value = 0f,
                Location = new Point(leftX, 258),
                Width = sliderW,
                AccentStart = Color.FromArgb(16, 185, 129),
                AccentEnd = Color.FromArgb(56, 189, 248),
                Formatter = v => v <= 0.01f ? "Full HDR" : $"{(int)(v * 100)}% SDR | HDR"
            };
            _sldSplit.ValueChanged += (s, e) =>
            {
                if (_overlay != null)
                {
                    _overlay.SplitPosition = _sldSplit.Value;
                    _overlay.MarkDirty();
                }
            };

            // Calibrated Profiles Grid
            var lblPresets = new Label
            {
                Text = "CALIBRATED PROFILES",
                Font = new Font("Segoe UI", 7f, FontStyle.Bold),
                ForeColor = Color.FromArgb(115, 123, 140),
                Location = new Point(17, 304),
                AutoSize = true
            };

            int btnW = 93;
            int btnH = 26;
            int gap = 6;

            var btnRealLife = CreatePresetBtn("Real Life", leftX, 322, btnW, btnH, () => ApplyPreset("Real Life", 0.35f, 0.25f, 0.12f, 0.14f, 0.01f));
            var btnAutoHdr = CreatePresetBtn("Auto HDR", leftX + btnW + gap, 322, btnW, btnH, () => ApplyPreset("Auto HDR", 0.50f, 0.30f, 0.15f, 0.18f, 0.0f));
            var btnOled = CreatePresetBtn("OLED Contrast", leftX + (btnW + gap) * 2, 322, btnW, btnH, () => ApplyPreset("OLED Contrast", 0.60f, 0.45f, 0.18f, 0.22f, -0.01f));

            var btnCinematic = CreatePresetBtn("Cinematic", leftX, 322 + btnH + gap, btnW, btnH, () => ApplyPreset("Cinematic", 0.42f, 0.35f, 0.22f, 0.12f, 0.02f));
            var btnVivid = CreatePresetBtn("Vivid Pop", leftX + btnW + gap, 322 + btnH + gap, btnW, btnH, () => ApplyPreset("Vivid Pop", 0.72f, 0.38f, 0.25f, 0.32f, 0.01f));
            var btnNeutral = CreatePresetBtn("Off / SDR", leftX + (btnW + gap) * 2, 322 + btnH + gap, btnW, btnH, () => ApplyPreset("Off / SDR", 0f, 0f, 0f, 0f, 0f));

            _profileButtons = new[] { btnRealLife, btnAutoHdr, btnOled, btnCinematic, btnVivid, btnNeutral };
            UpdateProfileSelection(_settings.ActiveProfile);

            // Master Toggle Pill Button
            _btnToggle = new PillButton
            {
                Text = "●  HDR ACTIVE   [F10]",
                Location = new Point(leftX, 392),
                Size = new Size(sliderW, 36),
                IsPrimary = true,
                IsSelected = true,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            _btnToggle.Click += (s, e) => ToggleHdr();

            // Footer Status Strip
            var lblFooter = new Label
            {
                Text = "[Insert] Hide/Show   •   [F10] Toggle   •   Auto-Saves Config",
                Font = new Font("Segoe UI", 7.25f),
                ForeColor = Color.FromArgb(105, 113, 130),
                Location = new Point(leftX, 438),
                Size = new Size(sliderW, 18),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var lblCredits = new Label
            {
                Text = "Borderless Windowed Recommended • Zero Game Injection",
                Font = new Font("Segoe UI", 7f),
                ForeColor = Color.FromArgb(80, 88, 104),
                Location = new Point(leftX, 456),
                Size = new Size(sliderW, 16),
                TextAlign = ContentAlignment.MiddleCenter
            };

            this.Controls.AddRange(new Control[]
            {
                headerPanel, _sldPeakBoost, _sldContrast, _sldBloom, _sldVibrance, _sldTemp, _sldSplit,
                lblPresets, btnRealLife, btnAutoHdr, btnOled, btnCinematic, btnVivid, btnNeutral,
                _btnToggle, lblFooter, lblCredits
            });
        }

        private void SetupSystemTray()
        {
            var trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("Show Control Panel [Insert]", null, (s, e) => RestoreFromTray());
            trayMenu.Items.Add("Toggle HDR [F10]", null, (s, e) => ToggleHdr());
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Exit Auto HDR Pro", null, (s, e) => this.Close());

            _trayIcon = new NotifyIcon
            {
                Text = "Auto HDR Pro (Running)",
                Icon = SystemIcons.Application,
                ContextMenuStrip = trayMenu,
                Visible = true
            };
            _trayIcon.DoubleClick += (s, e) => RestoreFromTray();
        }

        private void MinimizeToTray()
        {
            this.Hide();
            _trayIcon.ShowBalloonTip(1500, "Auto HDR Pro", "Minimized to tray. Press [Insert] to reopen or [F10] to toggle HDR.", ToolTipIcon.Info);
        }

        private void RestoreFromTray()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.Activate();
        }

        private void DragWindow(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, 0xA1, 0x2, 0);
            }
        }

        private ModernSlider CreateSlider(string title, float min, float max, float def, int x, int y, int w, Func<float, string> fmt)
        {
            var sld = new ModernSlider
            {
                Title = title,
                MinValue = min,
                MaxValue = max,
                Value = def,
                Location = new Point(x, y),
                Width = w,
                Formatter = fmt
            };
            sld.ValueChanged += (s, e) =>
            {
                if (!_suppressSave)
                {
                    _settings.ActiveProfile = "Custom";
                    UpdateProfileSelection("");
                    SaveSettings();
                }
                SyncShaderParams();
            };
            return sld;
        }

        private Button CreateHeaderBtn(string text, int x, EventHandler onClick, bool isClose = false)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, 10),
                Size = new Size(26, 26),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(165, 172, 188),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = isClose ? Color.FromArgb(220, 38, 38) : Color.FromArgb(42, 47, 59);
            btn.Click += onClick;
            return btn;
        }

        private PillButton CreatePresetBtn(string text, int x, int y, int w, int h, Action onClick)
        {
            var btn = new PillButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h)
            };
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void UpdateProfileSelection(string profileName)
        {
            foreach (var btn in _profileButtons)
            {
                btn.IsSelected = btn.Text == profileName;
                btn.Invalidate();
            }
        }

        private void ApplyPreset(string name, float peakBoost, float contrast, float bloom, float vibrance, float temp)
        {
            _suppressSave = true;
            _sldPeakBoost.Value = peakBoost;
            _sldContrast.Value = contrast;
            _sldBloom.Value = bloom;
            _sldVibrance.Value = vibrance;
            _sldTemp.Value = temp;
            _suppressSave = false;

            _settings.ActiveProfile = name;
            UpdateProfileSelection(name);
            SaveSettings();
            SyncShaderParams();
        }

        private void SyncShaderParams()
        {
            if (_overlay == null) return;
            _overlay.PeakBoost = _sldPeakBoost.Value;
            _overlay.Contrast = _sldContrast.Value;
            _overlay.BloomAmount = _sldBloom.Value;
            _overlay.Vibrance = _sldVibrance.Value;
            _overlay.Temperature = _sldTemp.Value;
            _overlay.MarkDirty();
        }

        private void ToggleHdr()
        {
            _isActive = !_isActive;
            _overlay.SetEnabled(_isActive);
            _btnToggle.IsSelected = _isActive;
            _btnToggle.Text = _isActive ? "●  HDR ACTIVE   [F10]" : "○  HDR BYPASSED   [F10]";
            _btnToggle.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.FromArgb(46, 52, 68), 1.5f);
            e.Graphics.DrawPath(pen, UIHelper.GetRoundedRect(new Rectangle(0, 0, this.Width - 1, this.Height - 1), 12));
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            RegisterHotKey(this.Handle, HOTKEY_TOGGLE, 0x0000, 0x79); // F10
            RegisterHotKey(this.Handle, HOTKEY_MENU, 0x0000, 0x2D);   // Insert

            _overlay = new HdrOverlayForm();
            SyncShaderParams();
            _overlay.Show();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312)
            {
                int id = m.WParam.ToInt32();
                if (id == HOTKEY_TOGGLE) ToggleHdr();
                else if (id == HOTKEY_MENU)
                {
                    if (this.Visible) this.Hide();
                    else RestoreFromTray();
                }
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            UnregisterHotKey(this.Handle, HOTKEY_TOGGLE);
            UnregisterHotKey(this.Handle, HOTKEY_MENU);
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            _overlay?.ShutdownSafely();
            base.OnFormClosing(e);
        }
    }

    // 4. FLICKER-FREE NATURAL AUTO-HDR OVERLAY ENGINE (WITH SPLIT-SCREEN COMPARE)
    public class HdrOverlayForm : Form
    {
        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);
        [DllImport("user32.dll")] private static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint dwAffinity);

        public float PeakBoost { get; set; } = 0.35f;
        public float Contrast { get; set; } = 0.25f;
        public float BloomAmount { get; set; } = 0.12f;
        public float Vibrance { get; set; } = 0.14f;
        public float Temperature { get; set; } = 0.01f;
        public float SplitPosition { get; set; } = 0.0f;

        private bool _enabled = true;
        private bool _paramsDirty = true;
        private bool _hasValidFrame = false;

        private ID3D11Device _device = null!;
        private ID3D11DeviceContext _context = null!;
        private IDXGISwapChain1 _swapChain = null!;
        private ID3D11RenderTargetView _rtv = null!;
        private IDXGIOutputDuplication _duplication = null!;
        private ID3D11Texture2D _cachedScreenTex = null!;
        private ID3D11ShaderResourceView _cachedSrv = null!;
        private ID3D11VertexShader _vs = null!;
        private ID3D11PixelShader _ps = null!;
        private ID3D11Buffer _paramBuffer = null!;
        private ID3D11SamplerState _sampler = null!;
        private System.Windows.Forms.Timer _renderTimer = null!;

        public HdrOverlayForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Maximized;
            this.TopMost = true;
            this.ShowInTaskbar = false;
        }

        public void MarkDirty() => _paramsDirty = true;

        public void SetEnabled(bool enabled)
        {
            _enabled = enabled;
            this.Visible = enabled;
            if (enabled) _paramsDirty = true;
        }

        public void ShutdownSafely()
        {
            _enabled = false;
            _renderTimer?.Stop();
            this.Hide();
            CleanupDirectX();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            int exStyle = GetWindowLong(this.Handle, -20);
            SetWindowLong(this.Handle, -20, exStyle | 0x80000 | 0x20);
            SetWindowDisplayAffinity(this.Handle, 0x00000011);

            InitDirectX();

            _renderTimer = new System.Windows.Forms.Timer { Interval = 13 };
            _renderTimer.Tick += (s, args) => RenderFrame();
            _renderTimer.Start();
        }

        private void InitDirectX()
        {
            D3D11CreateDevice(null!, DriverType.Hardware, DeviceCreationFlags.BgraSupport, null!, out _device, out _context);

            using var dxgiDevice = _device.QueryInterface<IDXGIDevice>();
            using var adapter = dxgiDevice.GetAdapter();
            using var factory = adapter.GetParent<IDXGIFactory2>();

            var swapDesc = new SwapChainDescription1
            {
                Width = (uint)this.Width,
                Height = (uint)this.Height,
                Format = Format.B8G8R8A8_UNorm,
                SampleDescription = new SampleDescription(1, 0),
                BufferUsage = Usage.RenderTargetOutput,
                BufferCount = 2,
                SwapEffect = SwapEffect.FlipDiscard
            };

            _swapChain = factory.CreateSwapChainForHwnd(_device, this.Handle, swapDesc);
            using var backBuffer = _swapChain.GetBuffer<ID3D11Texture2D>(0);
            _rtv = _device.CreateRenderTargetView(backBuffer);

            var texDesc = new Texture2DDescription
            {
                Width = (uint)this.Width,
                Height = (uint)this.Height,
                MipLevels = 1,
                ArraySize = 1,
                Format = Format.B8G8R8A8_UNorm,
                SampleDescription = new SampleDescription(1, 0),
                Usage = ResourceUsage.Default,
                BindFlags = BindFlags.ShaderResource
            };
            _cachedScreenTex = _device.CreateTexture2D(texDesc);
            _cachedSrv = _device.CreateShaderResourceView(_cachedScreenTex);

            adapter.EnumOutputs(0, out IDXGIOutput output);
            using var output1 = output.QueryInterface<IDXGIOutput1>();
            _duplication = output1.DuplicateOutput(_device);
            output.Dispose();

            string hlslCode = @"
            Texture2D screenTex : register(t0);
            SamplerState samLinear : register(s0);

            cbuffer HDRParams : register(b0)
            {
                float peakBoost;
                float contrast;
                float bloomAmount;
                float vibrance;
                float temperature;
                float texelX;
                float texelY;
                float splitPos;
            };

            struct VS_OUTPUT
            {
                float4 Pos : SV_POSITION;
                float2 Tex : TEXCOORD;
            };

            VS_OUTPUT VSMain(uint id : SV_VertexID)
            {
                VS_OUTPUT output;
                output.Tex = float2((id << 1) & 2, id & 2);
                output.Pos = float4(output.Tex * float2(2.0f, -2.0f) + float2(-1.0f, 1.0f), 0.0f, 1.0f);
                return output;
            }

            float3 ToLinear(float3 c) { return pow(max(c, 0.00001), 2.2); }
            float3 ToGamma(float3 c)  { return pow(max(c, 0.00001), 1.0 / 2.2); }

            float4 PSMain(VS_OUTPUT input) : SV_TARGET
            {
                float3 srgb = screenTex.Sample(samLinear, input.Tex).rgb;

                // Split-screen comparison divider line & SDR left side
                if (splitPos > 0.01)
                {
                    if (abs(input.Tex.x - splitPos) < texelX * 1.5)
                        return float4(0.22, 0.74, 0.97, 1.0);
                    if (input.Tex.x < splitPos)
                        return float4(srgb, 1.0);
                }

                float3 lin = ToLinear(srgb);

                float lum = dot(lin, float3(0.2126, 0.7152, 0.0722));
                float newLum = lum;

                float shadowCurve = smoothstep(0.0, 0.25, lum);
                newLum *= lerp(1.0 - contrast * 0.35, 1.0, shadowCurve);

                float highlightWeight = smoothstep(0.32, 1.0, lum);
                newLum += lum * peakBoost * 1.15 * (highlightWeight * highlightWeight);

                float shoulder = 1.0 + peakBoost * 0.35;
                newLum = (newLum * shoulder) / (1.0 + newLum * (shoulder - 1.0) * 0.75);

                float lumRatio = newLum / max(lum, 0.00001);
                lin *= lumRatio;

                if (bloomAmount > 0.001)
                {
                    float2 d = float2(texelX * 4.0, texelY * 4.0);
                    float3 blur = (
                        ToLinear(screenTex.Sample(samLinear, input.Tex + float2( d.x,  d.y)).rgb) +
                        ToLinear(screenTex.Sample(samLinear, input.Tex + float2(-d.x,  d.y)).rgb) +
                        ToLinear(screenTex.Sample(samLinear, input.Tex + float2( d.x, -d.y)).rgb) +
                        ToLinear(screenTex.Sample(samLinear, input.Tex + float2(-d.x, -d.y)).rgb)
                    ) * 0.25;

                    float3 brightOnly = max(blur - 0.55, 0.0) * 1.4;
                    lin += brightOnly * bloomAmount;
                }

                float3 hdr = ToGamma(lin);

                hdr.r *= 1.0 + temperature * 0.25;
                hdr.b *= 1.0 - temperature * 0.25;

                float outLuma = dot(hdr, float3(0.2126, 0.7152, 0.0722));
                float sat = max(hdr.r, max(hdr.g, hdr.b)) - min(hdr.r, min(hdr.g, hdr.b));
                hdr = lerp(outLuma.xxx, hdr, 1.0 + (vibrance * (1.0 - sat)));

                return float4(saturate(hdr), 1.0);
            }";

            var vsBlob = Compiler.Compile(hlslCode, "VSMain", "FakeHDR", "vs_5_0");
            var psBlob = Compiler.Compile(hlslCode, "PSMain", "FakeHDR", "ps_5_0");
            _vs = _device.CreateVertexShader(vsBlob.Span);
            _ps = _device.CreatePixelShader(psBlob.Span);

            _paramBuffer = _device.CreateBuffer(32, BindFlags.ConstantBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write);
            _sampler = _device.CreateSamplerState(SamplerDescription.LinearClamp);

            _context.RSSetViewport(0, 0, this.Width, this.Height);
            _context.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
            _context.VSSetShader(_vs);
            _context.PSSetShader(_ps);
            _context.PSSetConstantBuffer(0, _paramBuffer);
            _context.PSSetSampler(0, _sampler);
            _context.PSSetShaderResource(0, _cachedSrv);
        }

        private void RenderFrame()
        {
            if (!_enabled) return;

            IDXGIResource? desktopResource = null;
            bool gotNewDesktopImage = false;

            try
            {
                var result = _duplication.AcquireNextFrame(0, out var frameInfo, out desktopResource);
                if (result.Success && desktopResource != null)
                {
                    if (frameInfo.LastPresentTime > 0)
                    {
                        using var screenTex = desktopResource.QueryInterface<ID3D11Texture2D>();
                        _context.CopyResource(_cachedScreenTex, screenTex);
                        _hasValidFrame = true;
                        gotNewDesktopImage = true;
                    }
                }
            }
            catch { }
            finally
            {
                if (desktopResource != null)
                {
                    desktopResource.Dispose();
                    try { _duplication.ReleaseFrame(); } catch { }
                }
            }

            if (!_hasValidFrame) return;
            if (!gotNewDesktopImage && !_paramsDirty) return;

            if (_paramsDirty)
            {
                var mapped = _context.Map(_paramBuffer, 0, MapMode.WriteDiscard);
                var span = mapped.AsSpan<float>(8);
                span[0] = this.PeakBoost;
                span[1] = this.Contrast;
                span[2] = this.BloomAmount;
                span[3] = this.Vibrance;
                span[4] = this.Temperature;
                span[5] = 1.0f / Math.Max(1, this.Width);
                span[6] = 1.0f / Math.Max(1, this.Height);
                span[7] = this.SplitPosition;
                _context.Unmap(_paramBuffer, 0);
                _paramsDirty = false;
            }

            _context.OMSetRenderTargets(_rtv);
            _context.Draw(3, 0);
            _swapChain.Present(0, PresentFlags.None);
        }

        private void CleanupDirectX()
        {
            _sampler?.Dispose();
            _paramBuffer?.Dispose();
            _ps?.Dispose();
            _vs?.Dispose();
            _cachedSrv?.Dispose();
            _cachedScreenTex?.Dispose();
            _duplication?.Dispose();
            _rtv?.Dispose();
            _swapChain?.Dispose();
            _context?.Dispose();
            _device?.Dispose();
        }
    }
}
