# Vikma's Radio

Vikma's Radio is a Windows desktop radio application for listening to Sri Lankan radio stations.

The first public release is version 1.0.0.

## Run

Run `VikmaRadioSetup.exe` to install Vikma's Radio for your Windows account.
Setup creates Start-menu and optional desktop shortcuts. You can uninstall it
from Windows Settings; the local account is kept unless you choose to remove it.

The app requires 64-bit Windows and .NET Framework 4.8. Derana FM playback also
requires the Microsoft Edge WebView2 Runtime. Other stations use Windows Media
Player, which may need to be enabled on Windows N editions.

The portable `SriLankaRadio.exe` is also available for direct use.
Derana FM plays inside the app using the Microsoft Edge WebView2 Runtime. The
runtime is included with Microsoft Edge on most Windows systems; install the
WebView2 Runtime if it is missing. Microsoft WebView2 license and notice files
are included with the app.

## Build

Open a PowerShell prompt in this folder and run:

```powershell
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" .\SriLankaRadio.csproj /t:Rebuild /p:Configuration=Release /p:Platform=AnyCPU
```

The output executable is written to `bin\Release\SriLankaRadio.exe`.

Build the installer after building the app:

```powershell
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" .\Installer\VikmaRadioSetup.csproj /t:Rebuild /p:Configuration=Release /p:Platform=AnyCPU
```

The setup executable is written to `VikmaRadio-Upload\VikmaRadioSetup.exe`.
