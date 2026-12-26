using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VikmaRadioSetup
{
    internal static class Setup
    {
        private const string AppName = "Vikma's Radio";
        private const string AppExecutable = "SriLankaRadio.exe";
        private const string AppVersion = "1.0.0";

        [STAThread]
        private static void Main(string[] args)
        {
            string requestedInstallDirectory = GetArgument(args, "--install-dir");
            if (!string.IsNullOrEmpty(requestedInstallDirectory))
            {
                try
                {
                    Install(requestedInstallDirectory, false);
                    return;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex);
                    Environment.ExitCode = 1;
                    return;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm());
        }

        private static string GetArgument(string[] args, string name)
        {
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return null;
        }

        internal static void Install(string installDirectory, bool desktopShortcut)
        {
            if (string.IsNullOrWhiteSpace(installDirectory))
                throw new ArgumentException("Choose an installation folder.", "installDirectory");

            installDirectory = Path.GetFullPath(installDirectory);
            if (Directory.Exists(installDirectory) &&
                Directory.GetFileSystemEntries(installDirectory).Length != 0)
                throw new IOException("Choose an empty installation folder.");

            Directory.CreateDirectory(installDirectory);
            ExtractResource("VikmaRadioSetup.RadioApp", Path.Combine(installDirectory, AppExecutable));
            ExtractResource("VikmaRadioSetup.AppIcon", Path.Combine(installDirectory, "VikmaRadio.ico"));
            ExtractResource("VikmaRadioSetup.WebView2Core",
                Path.Combine(installDirectory, "Microsoft.Web.WebView2.Core.dll"));
            ExtractResource("VikmaRadioSetup.WebView2WinForms",
                Path.Combine(installDirectory, "Microsoft.Web.WebView2.WinForms.dll"));
            ExtractResource("VikmaRadioSetup.WebView2Loader",
                Path.Combine(installDirectory, "WebView2Loader.dll"));
            ExtractResource("VikmaRadioSetup.WebView2License",
                Path.Combine(installDirectory, "WebView2-LICENSE.txt"));
            ExtractResource("VikmaRadioSetup.WebView2Notice",
                Path.Combine(installDirectory, "WebView2-NOTICE.txt"));
            ExtractResource("VikmaRadioSetup.Uninstaller", Path.Combine(installDirectory, "uninstall.ps1"));

            string executablePath = Path.Combine(installDirectory, AppExecutable);
            string iconPath = Path.Combine(installDirectory, "VikmaRadio.ico");
            string programsDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName);
            Directory.CreateDirectory(programsDirectory);
            CreateShortcut(Path.Combine(programsDirectory, AppName + ".lnk"), executablePath, iconPath);

            if (desktopShortcut)
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(Path.Combine(desktop, AppName + ".lnk"), executablePath, iconPath);
            }

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall\VikmaRadio"))
            {
                key.SetValue("DisplayName", AppName);
                key.SetValue("DisplayVersion", AppVersion);
                key.SetValue("Publisher", "Vikma710");
                key.SetValue("InstallLocation", installDirectory);
                key.SetValue("DisplayIcon", iconPath);
                key.SetValue("UninstallString", "powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"" +
                    Path.Combine(installDirectory, "uninstall.ps1") + "\"");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        private static void ExtractResource(string resourceName, string destination)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            using (Stream input = assembly.GetManifestResourceStream(resourceName))
            {
                if (input == null)
                    throw new InvalidOperationException("Installer payload is missing: " + resourceName);

                using (var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None))
                    input.CopyTo(output);
            }
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string iconPath)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
                throw new InvalidOperationException("Windows Script Host is unavailable; shortcuts could not be created.");

            object shell = Activator.CreateInstance(shellType);
            try
            {
                object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod,
                    null, shell, new object[] { shortcutPath });
                Type shortcutType = shortcut.GetType();
                shortcutType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut,
                    new object[] { targetPath });
                shortcutType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut,
                    new object[] { Path.GetDirectoryName(targetPath) });
                shortcutType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut,
                    new object[] { iconPath });
                shortcutType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut,
                    new object[] { AppName });
                shortcutType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
            finally
            {
                if (System.Runtime.InteropServices.Marshal.IsComObject(shell))
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(shell);
            }
        }
    }

    internal sealed class SetupForm : Form
    {
        private readonly TextBox installPath = new TextBox();
        private readonly CheckBox desktopShortcut = new CheckBox();
        private readonly CheckBox launchAfterInstall = new CheckBox();
        private readonly Label status = new Label();
        private readonly Button installButton = new Button();

        public SetupForm()
        {
            Text = "Vikma's Radio Setup 1.0.0";
            ClientSize = new Size(520, 300);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(18, 18, 18);
            ForeColor = Color.White;

            try
            {
                using (Stream iconStream = Assembly.GetExecutingAssembly()
                    .GetManifestResourceStream("VikmaRadioSetup.AppIcon"))
                {
                    if (iconStream != null)
                        Icon = new Icon(iconStream);
                }
            }
            catch
            {
            }

            var title = new Label
            {
                Text = "Install Vikma's Radio",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(24, 20),
                Size = new Size(460, 38)
            };
            var description = new Label
            {
                Text = "Install the radio player for your Windows account. No administrator access is needed.",
                ForeColor = Color.Gainsboro,
                Location = new Point(26, 68),
                Size = new Size(465, 42)
            };
            var pathLabel = new Label
            {
                Text = "Install location",
                ForeColor = Color.White,
                Location = new Point(26, 120),
                Size = new Size(460, 22)
            };
            installPath.Location = new Point(26, 145);
            installPath.Size = new Size(460, 26);
            installPath.Text = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "VikmaRadio");

            desktopShortcut.Text = "Create a desktop shortcut";
            desktopShortcut.Checked = true;
            desktopShortcut.ForeColor = Color.White;
            desktopShortcut.Location = new Point(26, 182);
            desktopShortcut.AutoSize = true;

            launchAfterInstall.Text = "Launch Vikma's Radio after setup";
            launchAfterInstall.Checked = true;
            launchAfterInstall.ForeColor = Color.White;
            launchAfterInstall.Location = new Point(26, 210);
            launchAfterInstall.AutoSize = true;

            installButton.Text = "Install";
            installButton.Location = new Point(366, 248);
            installButton.Size = new Size(120, 34);
            installButton.BackColor = Color.FromArgb(45, 45, 45);
            installButton.ForeColor = Color.White;
            installButton.UseVisualStyleBackColor = false;
            installButton.Click += Install_Click;

            status.Location = new Point(26, 252);
            status.Size = new Size(320, 28);
            status.ForeColor = Color.Gainsboro;

            Controls.Add(title);
            Controls.Add(description);
            Controls.Add(pathLabel);
            Controls.Add(installPath);
            Controls.Add(desktopShortcut);
            Controls.Add(launchAfterInstall);
            Controls.Add(status);
            Controls.Add(installButton);
            AcceptButton = installButton;
        }

        private void Install_Click(object sender, EventArgs e)
        {
            installButton.Enabled = false;
            status.Text = "Installing...";
            try
            {
                Setup.Install(installPath.Text, desktopShortcut.Checked);
                status.Text = "Installation complete.";

                if (launchAfterInstall.Checked)
                {
                    string executable = Path.Combine(Path.GetFullPath(installPath.Text), "SriLankaRadio.exe");
                    Process.Start(executable);
                }

                MessageBox.Show(this, "Vikma's Radio was installed successfully.",
                    "Setup complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                installButton.Enabled = true;
                status.Text = "Setup could not complete.";
                MessageBox.Show(this, "Could not install Vikma's Radio:\r\n" + ex.Message,
                    "Setup error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
