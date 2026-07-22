using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;

class YTLoader : Form
{
    // Импорт функции для закругления углов
    [DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
    private static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nWidthEllipse, int nHeightEllipse);

    // Переменные путей и настроек
    string ytDlpPath = "yt-dlp.exe";
    string ytDlpUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";
    string configPath = "config.txt";
    string downloadFolder;
    string currentLang = "EN"; // По умолчанию английский

    // Словари для языков
    Dictionary<string, string> dictEN;
    Dictionary<string, string> dictRU;

    // UI Элементы
    Panel topBar;
    Label lblTitle;
    Button btnClose, btnMin;
    
    Panel pnlMain, pnlSettings;
    
    // Главный экран
    Label lblLink;
    TextBox txtUrl;
    RadioButton rbMp4, rbAudio;
    Button btnDownload, btnSettings;
    Label lblStatus;

    // Экран настроек
    Label lblLang, lblPathTitle;
    ComboBox cbLang;
    TextBox txtPath;
    Button btnBrowse, btnBack;

    // Для перетаскивания окна
    bool dragging = false;
    Point dragCursorPoint;
    Point dragFormPoint;

    public YTLoader()
    {
        // Инициализация папки загрузок по умолчанию (папка Downloads текущего пользователя)
        downloadFolder = Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE"), "Downloads");
        LoadConfig();
        InitDictionaries();

        // Настройка формы (кастомная, без рамок, закругленная)
        Text = "YTLoader";
        Size = new Size(420, 320);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Color.FromArgb(28, 28, 28);
        ForeColor = Color.White;
        Region = System.Drawing.Region.FromHrgn(CreateRoundRectRgn(0, 0, Width, Height, 20, 20));

        BuildUI();
        ApplyLang();
    }

    void BuildUI()
    {
        // === ВЕРХНЯЯ ПАНЕЛЬ (Title Bar) ===
        topBar = new Panel() { Height = 35, Dock = DockStyle.Top, BackColor = Color.FromArgb(40, 40, 40) };
        topBar.MouseDown += (s, e) => { dragging = true; dragCursorPoint = Cursor.Position; dragFormPoint = Location; };
        topBar.MouseMove += (s, e) => {
            if (dragging) {
                Point dif = Point.Subtract(Cursor.Position, new Size(dragCursorPoint));
                Location = Point.Add(dragFormPoint, new Size(dif));
            }
        };
        topBar.MouseUp += (s, e) => dragging = false;

        lblTitle = new Label() { Text = "YTLoader", Location = new Point(15, 9), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.LightGray };
        topBar.Controls.Add(lblTitle);

        btnClose = new Button() { Text = "X", Location = new Point(Width - 45, 5), Size = new Size(30, 25), FlatStyle = FlatStyle.Flat, BackColor = Color.Tomato, Cursor = Cursors.Hand };
        btnClose.FlatAppearance.BorderSize = 0;
        btnClose.Region = System.Drawing.Region.FromHrgn(CreateRoundRectRgn(0, 0, btnClose.Width, btnClose.Height, 10, 10));
        btnClose.Click += (s, e) => Application.Exit();
        topBar.Controls.Add(btnClose);

        btnMin = new Button() { Text = "-", Location = new Point(Width - 80, 5), Size = new Size(30, 25), FlatStyle = FlatStyle.Flat, BackColor = Color.Gray, Cursor = Cursors.Hand };
        btnMin.FlatAppearance.BorderSize = 0;
        btnMin.Region = System.Drawing.Region.FromHrgn(CreateRoundRectRgn(0, 0, btnMin.Width, btnMin.Height, 10, 10));
        btnMin.Click += (s, e) => WindowState = FormWindowState.Minimized;
        topBar.Controls.Add(btnMin);

        Controls.Add(topBar);

        // === ГЛАВНАЯ ПАНЕЛЬ ===
        pnlMain = new Panel() { Location = new Point(0, 35), Size = new Size(420, 285) };
        
        lblLink = new Label() { Location = new Point(15, 20), AutoSize = true, Font = new Font("Segoe UI", 9) };
        
        txtUrl = new TextBox() { 
            Location = new Point(20, 45), Width = 380, BackColor = Color.FromArgb(50, 50, 50), ForeColor = Color.White, 
            BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 10) 
        };

        rbMp4 = new RadioButton() { Location = new Point(20, 90), Checked = true, AutoSize = true, Font = new Font("Segoe UI", 9) };
        rbAudio = new RadioButton() { Location = new Point(150, 90), AutoSize = true, Font = new Font("Segoe UI", 9) };

        btnSettings = new Button() { Text = "⚙", Location = new Point(350, 85), Size = new Size(50, 30), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(60, 60, 60), Cursor = Cursors.Hand, Font = new Font("Segoe UI", 10) };
        btnSettings.FlatAppearance.BorderSize = 0;
        btnSettings.Region = System.Drawing.Region.FromHrgn(CreateRoundRectRgn(0, 0, btnSettings.Width, btnSettings.Height, 10, 10));
        btnSettings.Click += (s, e) => { pnlMain.Visible = false; pnlSettings.Visible = true; };

        btnDownload = new Button() { Location = new Point(20, 140), Width = 380, Height = 45, BackColor = Color.FromArgb(52, 152, 219), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
        btnDownload.FlatAppearance.BorderSize = 0;
        btnDownload.Region = System.Drawing.Region.FromHrgn(CreateRoundRectRgn(0, 0, btnDownload.Width, btnDownload.Height, 15, 15));
        btnDownload.Click += BtnDownload_Click;

        lblStatus = new Label() { Location = new Point(20, 200), Width = 380, AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.LightGreen, Font = new Font("Segoe UI", 9) };

        pnlMain.Controls.Add(lblLink);
        pnlMain.Controls.Add(txtUrl);
        pnlMain.Controls.Add(rbMp4);
        pnlMain.Controls.Add(rbAudio);
        pnlMain.Controls.Add(btnSettings);
        pnlMain.Controls.Add(btnDownload);
        pnlMain.Controls.Add(lblStatus);
        Controls.Add(pnlMain);

        // === ПАНЕЛЬ НАСТРОЕК ===
        pnlSettings = new Panel() { Location = new Point(0, 35), Size = new Size(420, 285), Visible = false };

        lblLang = new Label() { Location = new Point(20, 20), AutoSize = true, Font = new Font("Segoe UI", 9) };
        
        cbLang = new ComboBox() { Location = new Point(20, 45), Width = 150, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(50, 50, 50), ForeColor = Color.White };
        cbLang.Items.Add("English");
        cbLang.Items.Add("Русский");
        cbLang.SelectedIndex = currentLang == "RU" ? 1 : 0;
        cbLang.SelectedIndexChanged += (s, e) => {
            currentLang = cbLang.SelectedIndex == 1 ? "RU" : "EN";
            ApplyLang();
            SaveConfig();
        };

        lblPathTitle = new Label() { Location = new Point(20, 90), AutoSize = true, Font = new Font("Segoe UI", 9) };
        
        txtPath = new TextBox() { Location = new Point(20, 115), Width = 290, ReadOnly = true, Text = downloadFolder, BackColor = Color.FromArgb(50, 50, 50), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        
        btnBrowse = new Button() { Location = new Point(320, 114), Width = 80, Height = 25, BackColor = Color.FromArgb(60, 60, 60), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
        btnBrowse.FlatAppearance.BorderSize = 0;
        btnBrowse.Region = System.Drawing.Region.FromHrgn(CreateRoundRectRgn(0, 0, btnBrowse.Width, btnBrowse.Height, 8, 8));
        btnBrowse.Click += BtnBrowse_Click;

        btnBack = new Button() { Location = new Point(20, 210), Width = 380, Height = 45, BackColor = Color.FromArgb(70, 70, 70), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
        btnBack.FlatAppearance.BorderSize = 0;
        btnBack.Region = System.Drawing.Region.FromHrgn(CreateRoundRectRgn(0, 0, btnBack.Width, btnBack.Height, 15, 15));
        btnBack.Click += (s, e) => { pnlSettings.Visible = false; pnlMain.Visible = true; };

        pnlSettings.Controls.Add(lblLang);
        pnlSettings.Controls.Add(cbLang);
        pnlSettings.Controls.Add(lblPathTitle);
        pnlSettings.Controls.Add(txtPath);
        pnlSettings.Controls.Add(btnBrowse);
        pnlSettings.Controls.Add(btnBack);
        Controls.Add(pnlSettings);
    }

    void InitDictionaries()
    {
        dictEN = new Dictionary<string, string> {
            {"link", "Link to Video or Shorts:"}, {"video", "Video (MP4)"}, {"audio", "Audio only (M4A)"},
            {"download", "Download"}, {"ready", "Ready to work"}, {"lang", "Language:"},
            {"path", "Download path:"}, {"browse", "Browse"}, {"back", "Back / Save"},
            {"err_link", "Please enter a valid link!"}, {"err_core", "Core download error! Check internet."},
            {"first_run", "First run: downloading core (yt-dlp)..."}, {"downloading", "Downloading file. Please wait..."},
            {"success", "Successfully downloaded!"}
        };

        dictRU = new Dictionary<string, string> {
            {"link", "Ссылка на видео или Shorts:"}, {"video", "Видео (MP4)"}, {"audio", "Только звук (M4A)"},
            {"download", "Скачать"}, {"ready", "Готов к работе"}, {"lang", "Язык интерфейса:"},
            {"path", "Папка для сохранения:"}, {"browse", "Обзор"}, {"back", "Назад / Сохранить"},
            {"err_link", "Пожалуйста, вставьте корректную ссылку!"}, {"err_core", "Ошибка загрузки ядра! Проверьте интернет."},
            {"first_run", "Первый запуск: скачивание ядра (yt-dlp)..."}, {"downloading", "Идёт загрузка файла. Пожалуйста, подождите..."},
            {"success", "Успешно скачано!"}
        };
    }

    void ApplyLang()
    {
        var d = currentLang == "RU" ? dictRU : dictEN;
        lblLink.Text = d["link"];
        rbMp4.Text = d["video"];
        rbAudio.Text = d["audio"];
        btnDownload.Text = d["download"];
        lblStatus.Text = d["ready"];
        lblLang.Text = d["lang"];
        lblPathTitle.Text = d["path"];
        btnBrowse.Text = d["browse"];
        btnBack.Text = d["back"];
    }

    void LoadConfig()
    {
        if (File.Exists(configPath))
        {
            string[] lines = File.ReadAllLines(configPath);
            if (lines.Length >= 2)
            {
                currentLang = lines[0];
                if (Directory.Exists(lines[1])) downloadFolder = lines[1];
            }
        }
    }

    void SaveConfig()
    {
        File.WriteAllLines(configPath, new string[] { currentLang, downloadFolder });
    }

    void BtnBrowse_Click(object sender, EventArgs e)
    {
        using (FolderBrowserDialog fbd = new FolderBrowserDialog())
        {
            fbd.Description = currentLang == "RU" ? "Выберите папку для загрузок" : "Select download folder";
            if (fbd.ShowDialog() == DialogResult.OK)
            {
                downloadFolder = fbd.SelectedPath;
                txtPath.Text = downloadFolder;
                SaveConfig();
            }
        }
    }

    async void BtnDownload_Click(object sender, EventArgs e)
    {
        var d = currentLang == "RU" ? dictRU : dictEN;
        string url = txtUrl.Text.Trim();
        
        if (string.IsNullOrEmpty(url) || (!url.Contains("youtube.com") && !url.Contains("youtu.be")))
        {
            lblStatus.Text = d["err_link"];
            lblStatus.ForeColor = Color.Tomato;
            return;
        }

        btnDownload.Enabled = false;
        lblStatus.ForeColor = Color.Orange;

        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

        if (!File.Exists(ytDlpPath))
        {
            lblStatus.Text = d["first_run"];
            try
            {
                using (WebClient client = new WebClient())
                {
                    await client.DownloadFileTaskAsync(new Uri(ytDlpUrl), ytDlpPath);
                }
            }
            catch
            {
                lblStatus.Text = d["err_core"];
                lblStatus.ForeColor = Color.Tomato;
                btnDownload.Enabled = true;
                return;
            }
        }

        lblStatus.Text = d["downloading"];

        string formatArgs = rbMp4.Checked ? "-f \"best[ext=mp4]\"" : "-f \"bestaudio[ext=m4a]\"";
        // Важно: заменяем \ на / в пути, чтобы yt-dlp корректно его понял в командной строке
        string safePath = downloadFolder.Replace("\\", "/");
        string args = string.Format("{0} -o \"{1}/%(title)s.%(ext)s\" \"{2}\"", formatArgs, safePath, url);

        await Task.Run(() =>
        {
            ProcessStartInfo psi = new ProcessStartInfo(ytDlpPath)
            {
                Arguments = args,
                CreateNoWindow = true,
                UseShellExecute = false
            };

            using (Process process = Process.Start(psi))
            {
                process.WaitForExit();
            }
        });

        lblStatus.Text = d["success"];
        lblStatus.ForeColor = Color.LightGreen;
        txtUrl.Text = "";
        btnDownload.Enabled = true;
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new YTLoader());
    }
}