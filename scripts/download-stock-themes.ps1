param(
    [string[]]$Categories = @(),
    [string]$TargetTemasDir = "",
    [int]$Fps = 20,
    [int]$MaxFrames = 600,
    [int]$Limit = 0,
    [switch]$Silent
)

$ErrorActionPreference = 'Stop'

$Catalog = [ordered]@{
    Gallery = @{ Prefix = "a"; Count = 82 }
    Tech    = @{ Prefix = "b"; Count = 25 }
    HUD     = @{ Prefix = "c"; Count = 72 }
    Light   = @{ Prefix = "d"; Count = 55 }
    Nature  = @{ Prefix = "e"; Count = 54 }
}

$Servers = @(
    "http://www.czhorde.com/tr/bj640480/",
    "http://www.czhorde.cc/tr/bj640480/"
)

# Check for ffmpeg (offer winget install if missing)
$ffmpeg = Get-Command ffmpeg -ErrorAction SilentlyContinue
if (-not $ffmpeg) {
    Write-Host "ffmpeg is required to convert Thermalright cloud MP4 themes for Vitral." -ForegroundColor Yellow
    if (-not $Silent -and (Get-Command winget -ErrorAction SilentlyContinue)) {
        $ans = Read-Host "Install ffmpeg automatically using winget? [Y/n]"
        if ($ans -notmatch '^[Nn]') {
            winget install --id Gyan.FFmpeg -e --accept-source-agreements --accept-package-agreements
            $env:PATH = [System.Environment]::GetEnvironmentVariable("Path", "Machine") + ";" + [System.Environment]::GetEnvironmentVariable("Path", "User")
            $ffmpeg = Get-Command ffmpeg -ErrorAction SilentlyContinue
        }
    }
    if (-not $ffmpeg) {
        throw "ffmpeg was not found in PATH. Install it via 'winget install Gyan.FFmpeg' and re-run this script."
    }
}

if ([string]::IsNullOrWhiteSpace($TargetTemasDir)) {
    $TargetTemasDir = Join-Path $env:APPDATA "Vitral\Temas"
}
New-Item -ItemType Directory -Force -Path $TargetTemasDir | Out-Null

# Pick categories interactively if not specified
if ($Categories.Count -eq 0) {
    if ($Silent) {
        $Categories = @($Catalog.Keys)
    } else {
        Write-Host ""
        Write-Host "=== Vitral Stock 640x480 Theme Downloader ===" -ForegroundColor Cyan
        Write-Host "Downloads Thermalright's public 640x480 cloud animations directly into Vitral."
        Write-Host ""
        Write-Host "Available categories:"
        Write-Host "  1) Gallery (82 themes)"
        Write-Host "  2) Tech    (25 themes)"
        Write-Host "  3) HUD     (72 themes)"
        Write-Host "  4) Light   (55 themes)"
        Write-Host "  5) Nature  (54 themes)"
        Write-Host "  A) All     (288 themes, ~1.1 GB)"
        $choice = Read-Host "Select categories (e.g. A for all, or comma-separated like 2,3) [A]"
        if ([string]::IsNullOrWhiteSpace($choice) -or $choice -match '^[Aa]') {
            $Categories = @($Catalog.Keys)
        } else {
            $map = @{ "1" = "Gallery"; "2" = "Tech"; "3" = "HUD"; "4" = "Light"; "5" = "Nature" }
            $picked = @()
            foreach ($tok in ($choice -split '[,\s]+' | Where-Object { $_ })) {
                if ($map.ContainsKey($tok)) { $picked += $map[$tok] }
                elseif ($Catalog.Contains($tok)) { $picked += $tok }
            }
            if ($picked.Count -eq 0) { $picked = @($Catalog.Keys) }
            $Categories = $picked | Select-Object -Unique
        }
    }
}

# Reuse active Vitral theme's overlay layers if present, otherwise use a clean CPU+GPU+Clock default
$baseCapas = @(
    [ordered]@{
        tipo = "sensor"; sensorId = "/intelcpu/0/temperature/10"; etiqueta = "CPU"; formato = "Corto"
        tamano = 88; color = "#f4efe6"; fuente = "barlow"; tamanoEtiqueta = 22; colorEtiqueta = "#9aa3b5"
        fuenteEtiqueta = "barlow"; posicionEtiqueta = "Encima"; alineacion = "Derecha"; velo = $false
        id = "cpu00001"; nombre = "CPU"; visible = $true; x = 600; y = 48
    },
    [ordered]@{
        tipo = "sensor"; sensorId = "/gpu-nvidia/0/temperature/0"; etiqueta = "GPU"; formato = "Corto"
        tamano = 88; color = "#7ad3ff"; fuente = "barlow"; tamanoEtiqueta = 22; colorEtiqueta = "#9aa3b5"
        fuenteEtiqueta = "barlow"; posicionEtiqueta = "Encima"; alineacion = "Derecha"; velo = $false
        id = "gpu00001"; nombre = "GPU"; visible = $true; x = 600; y = 250
    }
)
$ajustesPath = Join-Path $env:APPDATA "Vitral\ajustes.json"
if (Test-Path $ajustesPath) {
    try {
        $aj = Get-Content $ajustesPath -Raw | ConvertFrom-Json
        if ($aj.temaActivo) {
            $activeTemaPath = Join-Path $env:APPDATA "Vitral\Temas\$($aj.temaActivo)\tema.json"
            if (Test-Path $activeTemaPath) {
                $activeTema = Get-Content $activeTemaPath -Raw | ConvertFrom-Json
                if ($activeTema.capas -and $activeTema.capas.Count -gt 0) {
                    $baseCapas = $activeTema.capas
                }
            }
        }
    } catch {}
}

function Convert-Mp4ToVitralTheme {
    param([string]$Mp4Path, [string]$ThemeDir, [string]$DisplayName, $Capas, [int]$Fps, [int]$MaxFrames)
    $frameDir = Join-Path ([System.IO.Path]::GetTempPath()) ("vitral_frames_" + [guid]::NewGuid().ToString("N"))
    New-Item -ItemType Directory -Force -Path $frameDir | Out-Null
    try {
        $vf = "fps=$Fps,scale=640:480:force_original_aspect_ratio=increase,crop=640:480"
        $outPattern = Join-Path $frameDir "%05d.jpg"
        & ffmpeg -y -loglevel error -i $Mp4Path -vf $vf -vframes $MaxFrames -q:v 5 $outPattern
        if ($LASTEXITCODE -ne 0) { throw "ffmpeg exited with $LASTEXITCODE" }

        $frames = Get-ChildItem $frameDir -Filter "*.jpg" | Sort-Object Name
        if ($frames.Count -eq 0) { throw "No frames decoded" }

        New-Item -ItemType Directory -Force -Path $ThemeDir | Out-Null
        $cuadrosPath = Join-Path $ThemeDir "fondo.cuadros"
        $deltaMs = [int][math]::Max(20, [math]::Round(1000.0 / $Fps))

        $fs = [System.IO.File]::Create($cuadrosPath)
        $bw = New-Object System.IO.BinaryWriter($fs)
        try {
            $bw.Write([System.Text.Encoding]::ASCII.GetBytes("VTRC"))
            $bw.Write([int]1)
            $bw.Write([int]$frames.Count)
            for ($i = 0; $i -lt $frames.Count; $i++) {
                $bw.Write([int]$deltaMs)
            }
            foreach ($fr in $frames) {
                $bytes = [System.IO.File]::ReadAllBytes($fr.FullName)
                $bw.Write([int]$bytes.Length)
                $bw.Write($bytes)
            }
        } finally {
            $bw.Dispose()
            $fs.Dispose()
        }

        Copy-Item $frames[0].FullName (Join-Path $ThemeDir "miniatura.jpg") -Force

        $temaObj = [ordered]@{
            version = 1
            nombre  = $DisplayName
            ancho   = 640
            alto    = 480
            fondo   = [ordered]@{
                tipo       = "Animacion"
                color      = "#0d0f14"
                archivo    = "fondo.cuadros"
                ajuste     = "Cubrir"
                marco      = $null
                radioMarco = 0
            }
            capas   = $Capas
        }
        $json = $temaObj | ConvertTo-Json -Depth 10
        [System.IO.File]::WriteAllText((Join-Path $ThemeDir "tema.json"), $json, (New-Object System.Text.UTF8Encoding($false)))
        return $frames.Count
    } finally {
        Remove-Item $frameDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

$jobs = @()
foreach ($cat in $Categories) {
    if (-not $Catalog.Contains($cat)) { continue }
    $info = $Catalog[$cat]
    for ($i = 1; $i -le $info.Count; $i++) {
        $tid = "{0}{1:D3}" -f $info.Prefix, $i
        $jobs += [pscustomobject]@{ Category = $cat; Id = $tid; FolderId = "trcc-$tid"; Name = "$cat $tid" }
    }
}
if ($Limit -gt 0 -and $jobs.Count -gt $Limit) {
    $jobs = $jobs | Select-Object -First $Limit
}

Write-Host ""
Write-Host "Downloading & importing $($jobs.Count) themes into $TargetTemasDir ..." -ForegroundColor Cyan

$ok = 0; $skipped = 0; $failed = 0; $idx = 0
foreach ($job in $jobs) {
    $idx++
    $dstDir = Join-Path $TargetTemasDir $job.FolderId
    if ((Test-Path (Join-Path $dstDir "fondo.cuadros")) -and (Test-Path (Join-Path $dstDir "tema.json"))) {
        $skipped++
        continue
    }

    $tmpMp4 = Join-Path ([System.IO.Path]::GetTempPath()) ("vitral_" + $job.Id + "_" + [guid]::NewGuid().ToString("N") + ".mp4")
    $downloaded = $false
    foreach ($base in $Servers) {
        try {
            Invoke-WebRequest -Uri ($base + $job.Id + ".mp4") -OutFile $tmpMp4 -TimeoutSec 20 -UseBasicParsing
            if ((Get-Item $tmpMp4).Length -gt 4096) {
                $downloaded = $true
                break
            }
        } catch {}
    }

    if (-not $downloaded) {
        $failed++
        Remove-Item $tmpMp4 -Force -ErrorAction SilentlyContinue
        continue
    }

    try {
        $n = Convert-Mp4ToVitralTheme -Mp4Path $tmpMp4 -ThemeDir $dstDir -DisplayName $job.Name -Capas $baseCapas -Fps $Fps -MaxFrames $MaxFrames
        $ok++
        if ($idx % 10 -eq 0 -or $idx -eq $jobs.Count) {
            Write-Host ("[{0}/{1}] Imported {2} ({3} frames) | ok={4}, skipped={5}, failed={6}" -f $idx, $jobs.Count, $job.Name, $n, $ok, $skipped, $failed)
        }
    } catch {
        $failed++
        Write-Warning "Failed $($job.Name): $($_.Exception.Message)"
    } finally {
        Remove-Item $tmpMp4 -Force -ErrorAction SilentlyContinue
    }
}

Write-Host ""
Write-Host "Done! Imported: $ok | Already present: $skipped | Failed: $failed" -ForegroundColor Green
Write-Host "Reopen the Vitral editor from the tray icon to browse them in the Theme Gallery."
