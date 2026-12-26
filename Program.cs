using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace SriLankaRadio
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new VikmaRadioForm());
        }
    }

    internal sealed class VikmaRadioForm : Form
    {
        private readonly ListBox stations = new ListBox();
        private readonly TextBox search = new TextBox();
        private readonly Button play = new Button();
        private readonly Button stop = new Button();
        private readonly Button account = new Button();
        private readonly TrackBar volume = new TrackBar();
        private readonly Label status = new Label();
        private readonly LinkLabel github = new LinkLabel();
        private readonly List<RadioStation> stationList = new List<RadioStation>();
        private readonly List<RadioStation> visibleStations = new List<RadioStation>();
        private dynamic player;
        private DeranaPlayerForm deranaPlayer;

        public VikmaRadioForm()
        {
            Text = "Vikma's Radio";
            MinimumSize = new Size(760, 540);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(12, 12, 12);

            try
            {
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VikmaRadio.ico");
                if (File.Exists(iconPath))
                    Icon = new Icon(iconPath);
            }
            catch
            {
            }

            var title = new Label
            {
                Text = "Vikma's Radio",
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(12, 12, 12),
                Dock = DockStyle.Top,
                Height = 58,
                TextAlign = ContentAlignment.MiddleCenter
            };

            stations.Dock = DockStyle.Fill;
            stations.Font = new Font("Segoe UI", 11);
            stations.BorderStyle = BorderStyle.FixedSingle;
            stations.BackColor = Color.FromArgb(25, 25, 25);
            stations.ForeColor = Color.White;

            search.Dock = DockStyle.Fill;
            search.Font = new Font("Segoe UI", 11);
            search.BackColor = Color.FromArgb(35, 35, 35);
            search.ForeColor = Color.White;
            search.BorderStyle = BorderStyle.FixedSingle;

            play.Text = "Play";
            play.Width = 120;
            play.BackColor = Color.FromArgb(40, 40, 40);
            play.ForeColor = Color.White;
            play.UseVisualStyleBackColor = false;
            stop.Text = "Stop";
            stop.Width = 120;
            stop.BackColor = Color.FromArgb(40, 40, 40);
            stop.ForeColor = Color.White;
            stop.UseVisualStyleBackColor = false;
            account.Text = "Login / Create account";
            account.Width = 190;
            account.BackColor = Color.FromArgb(40, 40, 40);
            account.ForeColor = Color.White;
            account.UseVisualStyleBackColor = false;

            volume.Minimum = 0;
            volume.Maximum = 100;
            volume.Value = 60;
            volume.TickFrequency = 10;
            volume.AutoSize = true;
            volume.BackColor = Color.FromArgb(24, 24, 24);
            volume.ValueChanged += (s, e) =>
            {
                if (player != null)
                {
                    try { player.settings.volume = volume.Value; } catch { }
                }
            };

            status.Text = "Loading Sri Lankan radio stations...";
            status.Dock = DockStyle.Fill;
            status.ForeColor = Color.White;
            status.TextAlign = ContentAlignment.MiddleLeft;

            github.Text = "GitHub: Vikma710";
            github.LinkColor = Color.DeepSkyBlue;
            github.ActiveLinkColor = Color.LightBlue;
            github.VisitedLinkColor = Color.MediumPurple;
            github.LinkArea = new LinkArea(8, 7);
            github.Links.Clear();
            github.Links.Add(8, 7, "https://github.com/Vikma710");
            github.AutoSize = true;
            github.LinkClicked += (s, e) =>
            {
                try
                {
                    Process.Start(e.Link.LinkData.ToString());
                }
                catch
                {
                    status.Text = "Could not open GitHub.";
                }
            };

            var controls = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 145,
                Padding = new Padding(12),
                BackColor = Color.FromArgb(24, 24, 24)
            };
            controls.ColumnCount = 3;
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            controls.RowCount = 3;
            controls.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            controls.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            controls.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));

            controls.Controls.Add(play, 0, 0);
            controls.Controls.Add(stop, 1, 0);
            controls.Controls.Add(account, 2, 0);
            controls.Controls.Add(github, 0, 1);
            controls.Controls.Add(volume, 2, 1);
            controls.Controls.Add(status, 0, 2);
            controls.SetColumnSpan(status, 3);

            var center = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                BackColor = Color.FromArgb(12, 12, 12)
            };
            var stationArea = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Color.FromArgb(12, 12, 12)
            };
            stationArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            stationArea.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            stationArea.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            stationArea.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            stationArea.Controls.Add(new Label
            {
                Text = "Search stations",
                Dock = DockStyle.Fill,
                ForeColor = Color.Gainsboro,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);
            stationArea.Controls.Add(search, 0, 1);
            stationArea.Controls.Add(stations, 0, 2);
            center.Controls.Add(stationArea);

            Controls.Add(center);
            Controls.Add(controls);
            Controls.Add(title);

            play.Click += Play_Click;
            stop.Click += (s, e) => StopPlayback();
            account.Click += Account_Click;
            stations.DoubleClick += (s, e) => Play_Click(s, e);
            search.TextChanged += (s, e) => FilterStations();

            FormClosing += (s, e) => StopPlayback();
            Shown += (s, e) => AuthenticateAndLoad();
        }

        private void AuthenticateAndLoad()
        {
            try
            {
                LocalAccount savedAccount = LocalAccountStore.Load();
                using (var choice = new AccountChoiceDialog(savedAccount))
                {
                    if (choice.ShowDialog(this) != DialogResult.OK)
                    {
                        Close();
                        return;
                    }

                    LocalAccount accountToUse = choice.CreateAccount
                        ? null
                        : LocalAccountStore.Load();

                    using (var dialog = new AccountDialog(accountToUse))
                    {
                        if (dialog.ShowDialog(this) != DialogResult.OK)
                        {
                            Close();
                            return;
                        }

                        account.Text = "Account: " + dialog.AccountName;
                        status.Text = "Signed in as " + dialog.AccountName + ".";
                    }
                }
                LoadStations();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not authenticate the local account: " + ex.Message,
                    "Account error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }

        private void Account_Click(object sender, EventArgs e)
        {
            try
            {
                LocalAccount savedAccount = LocalAccountStore.Load();
                account.Text = savedAccount == null ? "Create account" : "Sign in";
                using (var dialog = new AccountDialog(savedAccount))
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        account.Text = "Account: " + dialog.AccountName;
                        status.Text = "Signed in as " + dialog.AccountName + ".";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not open the local account: " + ex.Message,
                    "Account error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadStations()
        {
            var worker = new BackgroundWorker();
            worker.DoWork += (s, e) =>
            {
                ServicePointManager.SecurityProtocol =
                    (SecurityProtocolType)3072 | (SecurityProtocolType)768 |
                    SecurityProtocolType.Tls;

                string[] urls =
                {
                    "https://de1.api.radio-browser.info/json/stations/bycountrycodeexact/LK?hidebroken=true&order=name&limit=500",
                    "https://fi1.api.radio-browser.info/json/stations/bycountrycodeexact/LK?hidebroken=true&order=name&limit=500"
                };

                foreach (string url in urls)
                {
                    try
                    {
                        var request = (HttpWebRequest)WebRequest.Create(url);
                        request.UserAgent = "VikmaRadio/1.0.0";
                        request.Accept = "application/json";
                        request.Timeout = 15000;

                        using (var response = request.GetResponse())
                        using (var stream = response.GetResponseStream())
                        {
                            var serializer = new DataContractJsonSerializer(typeof(RadioStation[]));
                            var data = (RadioStation[])serializer.ReadObject(stream);
                            if (data != null)
                            {
                                e.Result = data;
                                return;
                            }
                        }
                    }
                    catch
                    {
                    }
                }
                e.Result = null;
            };

            worker.RunWorkerCompleted += (s, e) =>
            {
                if (e.Error != null || e.Result == null)
                {
                    status.Text = "Could not load station list.";
                    return;
                }

                var data = (RadioStation[])e.Result;
                stationList.Clear();
                foreach (var station in data)
                {
                    if (!string.IsNullOrWhiteSpace(station.Name) &&
                        !string.IsNullOrWhiteSpace(station.UrlResolved))
                        stationList.Add(station);
                }
                stationList.Insert(0, new RadioStation
                {
                    Name = "94.2 Derana FM",
                    UrlResolved = "https://www.fmderana.lk/includes/fmplayer.php"
                });
                FilterStations();
            };
            worker.RunWorkerAsync();
        }

        private void FilterStations()
        {
            string query = search.Text.Trim();
            visibleStations.Clear();
            stations.BeginUpdate();
            stations.Items.Clear();
            foreach (var station in stationList)
            {
                if (query.Length == 0 ||
                    station.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    visibleStations.Add(station);
                    stations.Items.Add(station.Name);
                }
            }
            stations.EndUpdate();

            if (visibleStations.Count == 0)
                status.Text = query.Length == 0 ? "No stations available." : "No stations match your search.";
            else
            {
                status.Text = query.Length == 0
                    ? visibleStations.Count + " Sri Lankan stations available."
                    : visibleStations.Count + " station(s) found.";
                stations.SelectedIndex = 0;
            }
        }

        private void Play_Click(object sender, EventArgs e)
        {
            if (visibleStations.Count == 0)
            {
                status.Text = "No station selected.";
                return;
            }

            int index = stations.SelectedIndex;
            if (index < 0 || index >= visibleStations.Count)
            {
                status.Text = "Select a station first.";
                return;
            }

            try
            {
                string selectedUrl = visibleStations[index].UrlResolved;
                if (selectedUrl.IndexOf("fmderana.lk/includes/fmplayer.php",
                    StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (deranaPlayer == null || deranaPlayer.IsDisposed)
                    {
                        deranaPlayer = new DeranaPlayerForm(selectedUrl);
                        deranaPlayer.FormClosed += (s, args) => deranaPlayer = null;
                    }
                    deranaPlayer.Show(this);
                    deranaPlayer.BringToFront();
                    status.Text = "Playing Derana FM in Vikma's Radio.";
                    return;
                }

                if (player == null)
                    player = Activator.CreateInstance(Type.GetTypeFromProgID("WMPlayer.OCX"));

                player.settings.volume = volume.Value;
                player.URL = selectedUrl;
                player.controls.play();
                status.Text = "Playing: " + visibleStations[index].Name;
            }
            catch (Exception ex)
            {
                status.Text = "Playback unavailable: " + ex.Message;
            }
        }

        private void StopPlayback()
        {
            if (player == null)
                return;
            try { player.controls.stop(); } catch { }
            status.Text = "Stopped.";
        }
    }

    internal sealed class DeranaPlayerForm : Form
    {
        private readonly WebView2 webView = new WebView2();
        private readonly string playerUrl;

        public DeranaPlayerForm(string url)
        {
            playerUrl = url;
            Text = "Derana FM - Vikma's Radio";
            ClientSize = new Size(800, 600);
            MinimumSize = new Size(480, 360);
            StartPosition = FormStartPosition.CenterParent;
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);

            webView.Dock = DockStyle.Fill;
            Controls.Add(webView);
            Shown += InitializePlayer;
        }

        private async void InitializePlayer(object sender, EventArgs e)
        {
            try
            {
                string userDataFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "VikmaRadio", "WebView2");
                Directory.CreateDirectory(userDataFolder);
                CoreWebView2Environment environment =
                    await CoreWebView2Environment.CreateAsync(null, userDataFolder);
                await webView.EnsureCoreWebView2Async(environment);
                webView.CoreWebView2.Navigate(playerUrl);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Could not start the embedded Derana FM player. Make sure Microsoft Edge WebView2 Runtime is installed.\r\n\r\n" +
                    ex.Message,
                    "Derana FM playback error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }
    }

    [DataContract]
    internal sealed class RadioStation
    {
        [DataMember(Name = "name")]
        public string Name { get; set; }

        [DataMember(Name = "url_resolved")]
        public string UrlResolved { get; set; }
    }

    [DataContract]
    internal sealed class LocalAccount
    {
        [DataMember]
        public string Username { get; set; }

        [DataMember]
        public string Salt { get; set; }

        [DataMember]
        public string PasswordHash { get; set; }
    }

    internal static class LocalAccountStore
    {
        private const int Iterations = 150000;

        private static string AccountPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "VikmaRadio", "account.json");
            }
        }

        public static LocalAccount Load()
        {
            string path = AccountPath;
            if (!File.Exists(path))
                return null;

            using (var stream = File.OpenRead(path))
            {
                var serializer = new DataContractJsonSerializer(typeof(LocalAccount));
                var account = (LocalAccount)serializer.ReadObject(stream);
                if (account == null || string.IsNullOrWhiteSpace(account.Username) ||
                    string.IsNullOrWhiteSpace(account.Salt) ||
                    string.IsNullOrWhiteSpace(account.PasswordHash))
                    throw new InvalidDataException("The saved account data is invalid.");
                return account;
            }
        }

        public static LocalAccount Create(string username, string password)
        {
            if (File.Exists(AccountPath))
                throw new InvalidOperationException("An account already exists on this PC.");

            byte[] salt = new byte[16];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(salt);

            var account = new LocalAccount
            {
                Username = username,
                Salt = Convert.ToBase64String(salt),
                PasswordHash = Convert.ToBase64String(HashPassword(password, salt))
            };

            string directory = Path.GetDirectoryName(AccountPath);
            Directory.CreateDirectory(directory);
            using (var stream = new FileStream(AccountPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var serializer = new DataContractJsonSerializer(typeof(LocalAccount));
                serializer.WriteObject(stream, account);
            }
            return account;
        }

        public static bool Verify(LocalAccount account, string password)
        {
            byte[] salt = Convert.FromBase64String(account.Salt);
            byte[] expected = Convert.FromBase64String(account.PasswordHash);
            byte[] actual = HashPassword(password, salt);
            if (actual.Length != expected.Length)
                return false;

            int difference = 0;
            for (int i = 0; i < actual.Length; i++)
                difference |= actual[i] ^ expected[i];
            return difference == 0;
        }

        private static byte[] HashPassword(string password, byte[] salt)
        {
            using (var derive = new Rfc2898DeriveBytes(password, salt, Iterations))
                return derive.GetBytes(32);
        }
    }

    internal sealed class AccountChoiceDialog : Form
    {
        private readonly LocalAccount savedAccount;

        public bool CreateAccount { get; private set; }

        public AccountChoiceDialog(LocalAccount account)
        {
            savedAccount = account;
            Text = "Vikma's Radio - Account";
            ClientSize = new Size(390, 180);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(18, 18, 18);
            ForeColor = Color.White;

            try
            {
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VikmaRadio.ico");
                if (File.Exists(iconPath))
                    Icon = new Icon(iconPath);
            }
            catch
            {
            }

            var heading = new Label
            {
                Text = "Login or Create Account",
                Dock = DockStyle.Top,
                Height = 58,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White
            };

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18),
                BackColor = Color.FromArgb(18, 18, 18),
                FlowDirection = FlowDirection.LeftToRight
            };

            var login = MakeChoiceButton("Login");
            login.Click += (sender, e) =>
            {
                if (savedAccount == null)
                {
                    MessageBox.Show(this,
                        "No account exists on this PC. Please create an account.",
                        "Login", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                CreateAccount = false;
                DialogResult = DialogResult.OK;
                Close();
            };

            var create = MakeChoiceButton("Create Account");
            create.Click += (sender, e) =>
            {
                if (savedAccount != null)
                {
                    MessageBox.Show(this,
                        "An account already exists on this PC. Please login.",
                        "Create Account", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                CreateAccount = true;
                DialogResult = DialogResult.OK;
                Close();
            };

            buttons.Controls.Add(login);
            buttons.Controls.Add(create);
            Controls.Add(buttons);
            Controls.Add(heading);
            CancelButton = null;
        }

        private static Button MakeChoiceButton(string text)
        {
            return new Button
            {
                Text = text,
                Width = 155,
                Height = 44,
                Margin = new Padding(8),
                BackColor = Color.FromArgb(45, 45, 45),
                ForeColor = Color.White,
                UseVisualStyleBackColor = false,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
        }
    }

    internal sealed class AccountDialog : Form
    {
        private readonly LocalAccount savedAccount;
        private readonly TextBox username = new TextBox();
        private readonly TextBox password = new TextBox();
        private readonly TextBox confirmPassword = new TextBox();
        private readonly Label confirmLabel = new Label();
        private readonly Button submit = new Button();

        public string AccountName { get; private set; }

        public AccountDialog(LocalAccount account)
        {
            savedAccount = account;
            Text = account == null ? "Create local account" : "Sign in";
            ClientSize = new Size(390, account == null ? 280 : 230);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(18, 18, 18);
            ForeColor = Color.White;

            var heading = new Label
            {
                Text = account == null ? "Create an account on this PC" : "Sign in to your local account",
                Dock = DockStyle.Top,
                Height = 48,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Color.White
            };

            username.Text = account == null ? "" : account.Username;
            username.Enabled = account == null;
            password.UseSystemPasswordChar = true;
            confirmPassword.UseSystemPasswordChar = true;
            confirmLabel.Text = "Confirm password";
            confirmLabel.ForeColor = Color.White;

            var fields = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18, 8, 18, 8),
                ColumnCount = 2,
                RowCount = account == null ? 3 : 2,
                BackColor = Color.FromArgb(18, 18, 18)
            };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            fields.Controls.Add(MakeLabel("Username"), 0, 0);
            fields.Controls.Add(username, 1, 0);
            fields.Controls.Add(MakeLabel("Password"), 0, 1);
            fields.Controls.Add(password, 1, 1);
            if (account == null)
            {
                fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
                fields.Controls.Add(confirmLabel, 0, 2);
                fields.Controls.Add(confirmPassword, 1, 2);
            }

            submit.Text = account == null ? "Create account" : "Sign in";
            submit.Width = 130;
            submit.Height = 32;
            submit.BackColor = Color.FromArgb(45, 45, 45);
            submit.ForeColor = Color.White;
            submit.UseVisualStyleBackColor = false;
            submit.Click += Submit_Click;

            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(10),
                BackColor = Color.FromArgb(18, 18, 18)
            };
            footer.Controls.Add(submit);

            Controls.Add(fields);
            Controls.Add(footer);
            Controls.Add(heading);
            AcceptButton = submit;
        }

        private static Label MakeLabel(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.White
            };
        }

        private void Submit_Click(object sender, EventArgs e)
        {
            string name = username.Text.Trim();
            string secret = password.Text;
            if (savedAccount == null)
            {
                if (name.Length < 3 || name.Length > 32)
                {
                    ShowValidation("Username must be between 3 and 32 characters.");
                    return;
                }
                foreach (char character in name)
                {
                    if (!(char.IsLetterOrDigit(character) || character == '_' ||
                          character == '-' || character == '.'))
                    {
                        ShowValidation("Username can use letters, numbers, dot, dash, and underscore.");
                        return;
                    }
                }
                if (secret.Length < 8)
                {
                    ShowValidation("Password must be at least 8 characters.");
                    return;
                }
                if (secret != confirmPassword.Text)
                {
                    ShowValidation("The passwords do not match.");
                    return;
                }

                try
                {
                    LocalAccountStore.Create(name, secret);
                    AccountName = name;
                    DialogResult = DialogResult.OK;
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Could not create the account: " + ex.Message,
                        "Account error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            try
            {
                if (!LocalAccountStore.Verify(savedAccount, secret))
                {
                    ShowValidation("The password is incorrect.");
                    return;
                }
                AccountName = savedAccount.Username;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not verify the account: " + ex.Message,
                    "Account error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowValidation(string message)
        {
            MessageBox.Show(this, message, "Account", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
