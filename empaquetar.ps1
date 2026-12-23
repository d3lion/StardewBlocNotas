# Compila en Release y crea dist\StardewBlocNotas-<versión>.zip con el instalador.
$ErrorActionPreference = 'Stop'
$version = (Get-Content "$PSScriptRoot\manifest.json" -Raw -Encoding UTF8 | ConvertFrom-Json).Version
dotnet build $PSScriptRoot -c Release -nologo -v q -p:EnableModDeploy=false
if ($LASTEXITCODE) { throw 'La compilación ha fallado.' }

$dist = "$PSScriptRoot\dist"
$stage = "$dist\StardewBlocNotas-$version"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory "$stage\archivos\StardewBlocNotas" | Out-Null
Copy-Item "$PSScriptRoot\instalador\Instalar.bat" $stage
Copy-Item "$PSScriptRoot\instalador\instalar.ps1" "$stage\archivos"
Copy-Item "$PSScriptRoot\manifest.json", "$PSScriptRoot\bin\Release\net6.0\StardewBlocNotas.dll" "$stage\archivos\StardewBlocNotas"
# tar y no Compress-Archive: este guarda rutas con "\\" que fallan fuera de Windows.
& "$env:SystemRoot\System32\tar.exe" -a -c -f "$dist\StardewBlocNotas-$version.zip" -C $dist "StardewBlocNotas-$version"
if ($LASTEXITCODE) { throw 'No se ha podido crear el ZIP.' }
Get-Item "$dist\StardewBlocNotas-$version.zip"
