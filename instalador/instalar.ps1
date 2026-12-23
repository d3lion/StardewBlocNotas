# Instala Bloc de Notas y, si falta y el usuario acepta, SMAPI desde su GitHub oficial.
param(
    [string]$GamePath,
    [switch]$Si,          # responde "sí" a todo
    [switch]$SinAcceso    # no crea el acceso directo
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$MinSmapi = [version]'4.1.0'

function Test-Game([string]$Path) { $Path -and (Test-Path -LiteralPath (Join-Path $Path 'Stardew Valley.dll')) }

function Confirm-Step([string]$Question) {
    if ($Si) { return $true }
    return (Read-Host "$Question [S/N]") -match '^\s*[sSyY]'
}

function Find-Game {
    $candidates = @()
    $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    if ($steam) {
        $candidates += Join-Path $steam 'steamapps\common\Stardew Valley'
        $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
        if (Test-Path -LiteralPath $vdf) {
            foreach ($m in Select-String -LiteralPath $vdf -Pattern '"path"\s+"(.+?)"') {
                $candidates += ($m.Matches[0].Groups[1].Value -replace '\\\\', '\') + '\steamapps\common\Stardew Valley'
            }
        }
    }
    foreach ($key in 'HKLM:\SOFTWARE\WOW6432Node\GOG.com\Games\1453375253', 'HKLM:\SOFTWARE\GOG.com\Games\1453375253') {
        $gog = (Get-ItemProperty $key -ErrorAction SilentlyContinue).PATH
        if ($gog) { $candidates += $gog }
    }
    foreach ($drive in [IO.DriveInfo]::GetDrives() | Where-Object { $_.DriveType -eq 'Fixed' -and $_.IsReady }) {
        foreach ($sub in 'Program Files (x86)\Steam\steamapps\common', 'SteamLibrary\steamapps\common', 'GOG Games',
                         'Program Files (x86)\GOG Galaxy\Games', 'Games', 'Juegos') {
            $candidates += "$($drive.Name)$sub\Stardew Valley"
        }
        $candidates += "$($drive.Name)XboxGames\Stardew Valley\Content"
    }
    return $candidates | Where-Object { Test-Game $_ } | Select-Object -First 1
}

function Select-Game {
    Write-Host 'No encuentro el juego. Elige su carpeta en la ventana que se abre.' -ForegroundColor Yellow
    Add-Type -AssemblyName System.Windows.Forms
    $dialog = New-Object System.Windows.Forms.FolderBrowserDialog
    $dialog.Description = 'Elige la carpeta donde está instalado Stardew Valley'
    if ($dialog.ShowDialog() -ne 'OK') { throw 'Instalación cancelada.' }
    if (-not (Test-Game $dialog.SelectedPath)) { throw "En esa carpeta no está el juego: $($dialog.SelectedPath)" }
    return $dialog.SelectedPath
}

function Install-Smapi([string]$Game) {
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $release = Invoke-RestMethod 'https://api.github.com/repos/Pathoschild/SMAPI/releases/latest' -Headers @{ 'User-Agent' = 'instalador-mod' }
    $asset = $release.assets | Where-Object { $_.name -match '^SMAPI-[\d.]+-installer\.zip$' } | Select-Object -First 1
    if (-not $asset -or -not $asset.digest) { throw 'No encuentro el instalador de SMAPI. Instálalo desde https://smapi.io y repite.' }

    $temp = Join-Path ([IO.Path]::GetTempPath()) ('smapi-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory $temp | Out-Null
    try {
        Write-Host "Descargando SMAPI $($release.tag_name)..."
        $zip = Join-Path $temp 'smapi.zip'
        Invoke-WebRequest $asset.browser_download_url -OutFile $zip -UseBasicParsing
        if ('sha256:' + (Get-FileHash -LiteralPath $zip).Hash -ne $asset.digest) { throw 'La descarga de SMAPI está dañada. Vuelve a intentarlo.' }
        Expand-Archive -LiteralPath $zip -DestinationPath "$temp\x"
        $exe = Get-ChildItem "$temp\x" -Recurse -Filter 'SMAPI.Installer.exe' | Select-Object -First 1
        Write-Host 'Instalando SMAPI...'
        Start-Process $exe.FullName -ArgumentList "--install --game-path `"$Game`" --no-prompt" -Wait
    }
    finally { Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue }
    if (-not (Test-Path -LiteralPath "$Game\StardewModdingAPI.exe")) { throw 'SMAPI no se ha instalado. Hazlo desde https://smapi.io y repite.' }
}

try {
    Write-Host "`n  Bloc de Notas para Stardew Valley`n" -ForegroundColor Cyan

    if ($GamePath) {
        if (-not (Test-Game $GamePath)) { throw "En esa carpeta no está el juego: $GamePath" }
        $game = $GamePath
    }
    else {
        $game = Find-Game
        if (-not $game) { $game = Select-Game }
    }
    $game = $game.TrimEnd('\')
    Write-Host "Juego: $game"

    $running = Get-Process 'Stardew Valley', 'StardewModdingAPI' -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -and (Split-Path $_.Path) -eq $game }
    if ($running) { throw 'El juego está abierto. Guarda, ciérralo y vuelve a abrir el instalador.' }

    $smapi = "$game\StardewModdingAPI.dll"
    $installed = $null
    if (Test-Path -LiteralPath $smapi) { $installed = [version](Get-Item -LiteralPath $smapi).VersionInfo.FileVersion }
    if (-not $installed -or $installed -lt $MinSmapi) {
        Write-Host "`nEl mod necesita SMAPI $MinSmapi o posterior, el cargador de mods gratuito de Stardew Valley." -ForegroundColor Yellow
        if (-not (Confirm-Step '¿Lo descargo de su GitHub oficial (unos 40 MB) y lo instalo?')) { throw 'Sin SMAPI el mod no funciona. Instalación cancelada.' }
        Install-Smapi $game
    }

    # Solo sustituye los archivos del mod: conserva config.json. Las notas están en otra carpeta.
    $target = "$game\Mods\StardewBlocNotas"
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item "$PSScriptRoot\StardewBlocNotas\*" $target -Force

    if (-not $SinAcceso) {
        $link = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Stardew Valley (con mods).lnk'
        if (-not (Test-Path -LiteralPath $link) -and (Confirm-Step '¿Creo un acceso directo en el escritorio para jugar con mods?')) {
            $shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($link)
            $shortcut.TargetPath = "$game\StardewModdingAPI.exe"
            $shortcut.WorkingDirectory = $game
            $shortcut.Save()
        }
    }

    Write-Host "`n¡Listo! Abre el juego con StardewModdingAPI.exe, entra en tu partida y pulsa N." -ForegroundColor Green
    exit 0
}
catch {
    Write-Host "`n$($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
