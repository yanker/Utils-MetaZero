$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$exif = Join-Path $root 'tools\exiftool\exiftool.exe'
if (-not (Test-Path $exif)) { throw 'Falta tools\exiftool\exiftool.exe. Descarga el ejecutable Windows de 64 bits desde https://exiftool.org/ y colócalo junto a su carpeta exiftool_files en tools\exiftool\.' }
$csc = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:SystemRoot 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'No se encuentra el compilador de .NET Framework.' }
$out = Join-Path $root 'dist\MetaZero'
if (Test-Path $out) {
    $resolvedDist = (Resolve-Path (Join-Path $root 'dist')).Path
    $resolvedOut = (Resolve-Path $out).Path
    if ($resolvedOut -ne (Join-Path $resolvedDist 'MetaZero')) { throw "Ruta de salida inesperada: $resolvedOut" }
    Remove-Item -LiteralPath $resolvedOut -Recurse -Force
}
New-Item -ItemType Directory -Force $out | Out-Null
& $csc /nologo /target:winexe /out:"$out\MetaZero.exe" /optimize+ /codepage:65001 /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll (Join-Path $root 'src\Program.cs')
if ($LASTEXITCODE -ne 0) { throw 'Error al compilar MetaZero.' }
Copy-Item (Join-Path $root 'LEEME.txt') $out -Force
Copy-Item (Join-Path $root 'LICENSE') $out -Force
Copy-Item (Join-Path $root 'tools\exiftool') (Join-Path $out 'tools\exiftool') -Recurse -Force
Compress-Archive -Path (Join-Path $out '*') -DestinationPath (Join-Path $root 'dist\MetaZero-portable.zip') -Force
Write-Host "Aplicación portable: $out\MetaZero.exe"
Write-Host "Paquete ZIP: $root\dist\MetaZero-portable.zip"
