$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms

$installDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$confirm = [System.Windows.Forms.MessageBox]::Show(
    "Uninstall Vikma's Radio?",
    "Uninstall Vikma's Radio",
    [System.Windows.Forms.MessageBoxButtons]::YesNo,
    [System.Windows.Forms.MessageBoxIcon]::Question)

if ($confirm -ne [System.Windows.Forms.DialogResult]::Yes) {
    exit
}

$programs = [Environment]::GetFolderPath([Environment+SpecialFolder]::Programs)
$desktop = [Environment]::GetFolderPath([Environment+SpecialFolder]::DesktopDirectory)
$shortcutFolder = Join-Path $programs "Vikma's Radio"
Remove-Item -LiteralPath $shortcutFolder -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath (Join-Path $desktop "Vikma's Radio.lnk") -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\VikmaRadio' -Recurse -Force -ErrorAction SilentlyContinue

$managedFiles = @(
    'SriLankaRadio.exe',
    'VikmaRadio.ico',
    'Microsoft.Web.WebView2.Core.dll',
    'Microsoft.Web.WebView2.WinForms.dll',
    'WebView2Loader.dll',
    'WebView2-LICENSE.txt',
    'WebView2-NOTICE.txt',
    'uninstall.ps1'
)
foreach ($file in $managedFiles) {
    $path = Join-Path $installDirectory $file
    if (Test-Path -LiteralPath $path -PathType Leaf) {
        Remove-Item -LiteralPath $path -Force
    }
}
if (Test-Path -LiteralPath $installDirectory -PathType Container) {
    if ((Get-ChildItem -LiteralPath $installDirectory -Force | Measure-Object).Count -eq 0) {
        Remove-Item -LiteralPath $installDirectory -Force
    }
}

$removeAccount = [System.Windows.Forms.MessageBox]::Show(
    "Also delete this PC's local account and saved Vikma's Radio account data?",
    "Remove account data?",
    [System.Windows.Forms.MessageBoxButtons]::YesNo,
    [System.Windows.Forms.MessageBoxIcon]::Question)

if ($removeAccount -eq [System.Windows.Forms.DialogResult]::Yes) {
    $accountDirectory = Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)) 'VikmaRadio'
    Remove-Item -LiteralPath $accountDirectory -Recurse -Force -ErrorAction SilentlyContinue
}

[System.Windows.Forms.MessageBox]::Show(
    "Vikma's Radio was uninstalled.",
    "Uninstall complete",
    [System.Windows.Forms.MessageBoxButtons]::OK,
    [System.Windows.Forms.MessageBoxIcon]::Information) | Out-Null
