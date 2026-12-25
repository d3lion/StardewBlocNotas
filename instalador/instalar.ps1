# Instala Bloc de Notas y todo lo que falte: SMAPI, el propio mod y el acceso directo.
# Las descargas salen de los GitHub oficiales y se comprueban con su SHA-256.
param(
    [string]$GamePath,
    [switch]$SinAcceso    # no crea el acceso directo
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$MinSmapi = [version]'4.1.0'

function Test-Game([string]$Path) { $Path -and (Test-Path -LiteralPath (Join-Path $Path 'Stardew Valley.dll')) }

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

# Descarga y extrae en $Destination un ZIP de la última versión publicada en GitHub.
function Get-ReleaseZip([string]$Repo, [string]$Pattern, [string]$Name, [string]$Destination) {
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    try { $release = Invoke-RestMethod "https://api.github.com/repos/$Repo/releases/latest" -Headers @{ 'User-Agent' = 'instalador-mod' } }
    catch { throw "No puedo conectar con GitHub para descargar $Name. Revisa tu conexión y repite. ($($_.Exception.Message))" }
    $asset = $release.assets | Where-Object { $_.name -match $Pattern } | Select-Object -First 1
    if (-not $asset -or -not $asset.digest) { throw "No encuentro la descarga de $Name en https://github.com/$Repo/releases" }

    Write-Host "Descargando $Name $($release.tag_name)..."
    New-Item -ItemType Directory -Force $Destination | Out-Null
    $zip = "$Destination.zip"
    Invoke-WebRequest $asset.browser_download_url -OutFile $zip -UseBasicParsing
    if ('sha256:' + (Get-FileHash -LiteralPath $zip).Hash -ne $asset.digest) { throw "La descarga de $Name está dañada. Vuelve a intentarlo." }
    Expand-Archive -LiteralPath $zip -DestinationPath $Destination
}

function Install-Smapi([string]$Game, [string]$Temp) {
    Get-ReleaseZip 'Pathoschild/SMAPI' '^SMAPI-[\d.]+-installer\.zip$' 'SMAPI' "$Temp\smapi"
    $exe = Get-ChildItem "$Temp\smapi" -Recurse -Filter 'SMAPI.Installer.exe' | Select-Object -First 1
    if (-not $exe) { throw 'La descarga no contiene el instalador de SMAPI. Instálalo desde https://smapi.io y repite.' }
    Write-Host 'Instalando SMAPI...'
    Start-Process $exe.FullName -ArgumentList "--install --game-path `"$Game`" --no-prompt" -Wait
    if (-not (Test-Path -LiteralPath "$Game\StardewModdingAPI.exe")) { throw 'SMAPI no se ha instalado. Hazlo desde https://smapi.io y repite.' }
}

# Carpeta con el mod compilado: la del ZIP publicado o, si solo está el código fuente, la descarga.
function Get-ModFolder([string]$Temp) {
    $local = "$PSScriptRoot\StardewBlocNotas"
    if (Test-Path -LiteralPath "$local\StardewBlocNotas.dll") { return $local }
    Get-ReleaseZip 'd3lion/StardewBlocNotas' '^StardewBlocNotas-[\d.]+\.zip$' 'Bloc de Notas' "$Temp\mod"
    $dll = Get-ChildItem "$Temp\mod" -Recurse -Filter 'StardewBlocNotas.dll' | Select-Object -First 1
    if (-not $dll) { throw 'La descarga no contiene el mod compilado.' }
    return $dll.DirectoryName
}

$temp = Join-Path ([IO.Path]::GetTempPath()) ('blocnotas-' + [guid]::NewGuid().ToString('N'))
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
        Write-Host "Falta SMAPI $MinSmapi o posterior, el cargador de mods. Lo instalo." -ForegroundColor Yellow
        Install-Smapi $game $temp
    }
    else { Write-Host "SMAPI: ya instalado ($installed)" }

    # Solo sustituye los archivos del mod: conserva config.json. Las notas están en otra carpeta.
    $source = Get-ModFolder $temp
    $target = "$game\Mods\StardewBlocNotas"
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item "$source\*" $target -Force
    Write-Host "Mod: $target"

    if (-not $SinAcceso) {
        $link = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Stardew Valley (con mods).lnk'
        $shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($link)
        $shortcut.TargetPath = "$game\StardewModdingAPI.exe"
        $shortcut.WorkingDirectory = $game
        $shortcut.IconLocation = "$game\Stardew Valley.exe,0"
        $shortcut.Save()
        Write-Host "Acceso directo: $link"
    }

    # Con Control inteligente de aplicaciones activado (1), Windows puede bloquear la DLL por no estar firmada.
    $sac = (Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\CI\Policy' -ErrorAction SilentlyContinue).VerifiedAndReputablePolicyState
    if ($sac -eq 1 -and (Get-AuthenticodeSignature -LiteralPath "$target\StardewBlocNotas.dll").Status -ne 'Valid') {
        Write-Host "`nArchivos instalados, pero Windows puede impedir que el mod se cargue." -ForegroundColor Yellow
        Write-Host 'Tienes activado Control inteligente de aplicaciones y el mod no está firmado.'
        Write-Host 'Si no aparece en el juego, míralo en Seguridad de Windows > Control de aplicaciones y navegador.'
        exit 0
    }

    Write-Host "`n¡Listo! Abre «Stardew Valley (con mods)» o StardewModdingAPI.exe, entra en tu partida y pulsa N." -ForegroundColor Green
    exit 0
}
catch {
    Write-Host "`n$($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
finally { Remove-Item -LiteralPath $temp -Recurse -Force -ErrorAction SilentlyContinue }
