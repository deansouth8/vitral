param(
    [string]$InstallDir = "",
    [switch]$NoStartup,
    [switch]$NoDesktopShortcut,
    [switch]$SkipSensorService,
    [switch]$NoLaunch,
    [switch]$Silent
)

$ErrorActionPreference = 'Stop'
$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

# Locate payload folder (either right next to this script in Portable zip, or publicar\app in repo)
$sourceDir = $null
if (Test-Path (Join-Path $scriptRoot "Vitral.exe")) {
    $sourceDir = $scriptRoot
} elseif (Test-Path (Join-Path $scriptRoot "app\Vitral.exe")) {
    $sourceDir = Join-Path $scriptRoot "app"
} elseif (Test-Path (Join-Path (Split-Path -Parent $scriptRoot) "publicar\app\Vitral.exe")) {
    $sourceDir = Join-Path (Split-Path -Parent $scriptRoot) "publicar\app"
} else {
    throw "Could not find Vitral.exe next to this script. Extract Vitral-win-Portable.zip first or build with scripts\publicar.ps1."
}

$defaultDir = Join-Path $env:LOCALAPPDATA "Vitral"
$enableStartup = -not $NoStartup
$createDesktop = -not $NoDesktopShortcut
$installService = -not $SkipSensorService

if (-not $Silent -and [string]::IsNullOrWhiteSpace($InstallDir)) {
    Write-Host ""
    Write-Host "=== Vitral Custom-Location Setup ===" -ForegroundColor Cyan
    Write-Host "Default install folder: $defaultDir"
    $inputDir = Read-Host "Enter install path (press Enter for default, or type B to browse)"
    if ($inputDir -eq "B" -or $inputDir -eq "b") {
        Add-Type -AssemblyName System.Windows.Forms
        $dlg = New-Object System.Windows.Forms.FolderBrowserDialog
        $dlg.Description = "Select folder where Vitral should be installed"
        $dlg.SelectedPath = $env:LOCALAPPDATA
        if ($dlg.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) {
            $chosen = $dlg.SelectedPath
            if ((Split-Path $chosen -Leaf) -ne "Vitral") {
                $chosen = Join-Path $chosen "Vitral"
            }
            $InstallDir = $chosen
        } else {
            $InstallDir = $defaultDir
        }
    } elseif ([string]::IsNullOrWhiteSpace($inputDir)) {
        $InstallDir = $defaultDir
    } else {
        $InstallDir = $inputDir.Trim().Trim('"')
    }

    $ansStartup = Read-Host "Start Vitral automatically with Windows? [Y/n]"
    $enableStartup = ($ansStartup -notmatch '^[Nn]')

    $ansService = Read-Host "Install CPU temperature sensor service (asks UAC once)? [Y/n]"
    $installService = ($ansService -notmatch '^[Nn]')

    $ansDesk = Read-Host "Create a Desktop shortcut? [Y/n]"
    $createDesktop = ($ansDesk -notmatch '^[Nn]')

    $ansThemes = Read-Host "Download optional stock 640x480 TRCC themes into Vitral now? [y/N]"
    $downloadThemes = ($ansThemes -match '^[Yy]')
} elseif ([string]::IsNullOrWhiteSpace($InstallDir)) {
    $InstallDir = $defaultDir
    $downloadThemes = $false
} else {
    $downloadThemes = $false
}

$InstallDir = [System.IO.Path]::GetFullPath($InstallDir)
Write-Host ""
Write-Host "Installing Vitral to: $InstallDir" -ForegroundColor Green

# Stop any running Vitral instance
Get-Process -Name "Vitral" -ErrorAction SilentlyContinue | Stop-Process -Force
for ($i = 0; $i -lt 15; $i++) {
    if (-not (Get-Process -Name "Vitral" -ErrorAction SilentlyContinue)) { break }
    Start-Sleep -Milliseconds 300
}

# Copy files if target differs from source
$srcFull = [System.IO.Path]::GetFullPath($sourceDir).TrimEnd('\')
$dstFull = $InstallDir.TrimEnd('\')
New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
if (-not [string]::Equals($srcFull, $dstFull, [System.StringComparison]::OrdinalIgnoreCase)) {
    Copy-Item -Path (Join-Path $sourceDir "*") -Destination $InstallDir -Recurse -Force
}

# Ensure uninstall & theme-downloader helpers are present inside install folder
foreach ($helper in @("uninstall.ps1", "Uninstall-Vitral.bat", "download-stock-themes.ps1", "Download-Themes.bat")) {
    $helperSrc = Join-Path $scriptRoot $helper
    if (Test-Path $helperSrc) {
        $helperDst = Join-Path $InstallDir $helper
        if (-not [string]::Equals([System.IO.Path]::GetFullPath($helperSrc), [System.IO.Path]::GetFullPath($helperDst), [System.StringComparison]::OrdinalIgnoreCase)) {
            Copy-Item $helperSrc $helperDst -Force
        }
    }
}

$exePath = Join-Path $InstallDir "Vitral.exe"
if (-not (Test-Path $exePath)) {
    throw "Installation failed: $exePath was not found."
}

# Register Start with Windows
$runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
if ($enableStartup) {
    Set-ItemProperty -Path $runKey -Name "Vitral" -Value "`"$exePath`" --bandeja"
    Write-Host "Enabled Start with Windows: `"$exePath`" --bandeja" -ForegroundColor Green
} else {
    Remove-ItemProperty -Path $runKey -Name "Vitral" -ErrorAction SilentlyContinue
}

# Create Start Menu & optional Desktop shortcuts
$wsh = New-Object -ComObject WScript.Shell
$startMenu = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\Vitral.lnk"
$sc = $wsh.CreateShortcut($startMenu)
$sc.TargetPath = $exePath
$sc.WorkingDirectory = $InstallDir
$sc.Description = "Vitral — Thermalright AIO LCD Screen Manager"
$sc.Save()

if ($createDesktop) {
    $desk = Join-Path ([Environment]::GetFolderPath("Desktop")) "Vitral.lnk"
    $dsc = $wsh.CreateShortcut($desk)
    $dsc.TargetPath = $exePath
    $dsc.WorkingDirectory = $InstallDir
    $dsc.Description = "Vitral — Thermalright AIO LCD Screen Manager"
    $dsc.Save()
}

# Optionally install CPU temperature sensor service (uses Vitral's built-in UAC elevation)
$serviceHostExe = if (Test-Path (Join-Path $InstallDir "current\Vitral.exe")) { Join-Path $InstallDir "current\Vitral.exe" } else { $exePath }
$serviceBin = if (Test-Path (Join-Path $InstallDir "current\servicio\VitralSensores.exe")) { Join-Path $InstallDir "current\servicio\VitralSensores.exe" } else { Join-Path $InstallDir "servicio\VitralSensores.exe" }
if ($installService -and (Test-Path $serviceBin)) {
    Write-Host "Installing Vitral CPU sensor service (please approve UAC if prompted)..." -ForegroundColor Cyan
    try {
        $p = Start-Process -FilePath $serviceHostExe -ArgumentList "--servicio", "instalar" -Verb RunAs -Wait -PassThru
        if ($p.ExitCode -eq 0) {
            Write-Host "CPU sensor service installed and running." -ForegroundColor Green
        } else {
            Write-Warning "CPU sensor service setup returned exit code $($p.ExitCode). You can enable it later inside Vitral."
        }
    } catch {
        Write-Warning "Skipped CPU sensor service setup: $($_.Exception.Message). You can enable it later inside Vitral."
    }
}

if ($downloadThemes) {
    $dlScript = Join-Path $InstallDir "download-stock-themes.ps1"
    if (Test-Path $dlScript) {
        try {
            & $dlScript
        } catch {
            Write-Warning "Theme download skipped: $($_.Exception.Message). You can run Download-Themes.bat later."
        }
    }
}

if (-not $NoLaunch) {
    Start-Process -FilePath $exePath
    Write-Host "Vitral launched!" -ForegroundColor Green
}

Write-Host ""
Write-Host "Installation complete!" -ForegroundColor Green
