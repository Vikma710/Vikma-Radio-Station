# Vikma's Radio

Vikma's Radio is a Windows desktop radio application for listening to Sri Lankan radio stations.

## Run

Download `SriLankaRadio.exe`, then run it on Windows.

## Build

Open a PowerShell prompt in this folder and run:

```powershell
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" .\SriLankaRadio.csproj /t:Rebuild /p:Configuration=Release /p:Platform=AnyCPU
```

The output executable is written to `bin\Release\SriLankaRadio.exe`.
