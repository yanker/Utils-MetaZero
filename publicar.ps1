# Compila MetaZero y publica la página y el ZIP portable en la rama gh-pages.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
Set-Location $root

function Invoke-Git { & git @args; if ($LASTEXITCODE -ne 0) { throw "git fallo (codigo $LASTEXITCODE)" } }

& (Join-Path $root 'build.ps1')
if ($LASTEXITCODE -ne 0) { throw 'Fallo la compilacion; no se publica.' }
$zip = Join-Path $root 'dist\MetaZero-portable.zip'
if (-not (Test-Path $zip)) { throw "No existe el paquete portable: $zip" }
$sha = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
$size = '{0:N1} MB' -f ((Get-Item $zip).Length / 1MB)
$date = Get-Date -Format 'dd/MM/yyyy'
$html = (Get-Content (Join-Path $root 'site\index.html') -Raw -Encoding UTF8).Replace('{{FECHA}}',$date).Replace('{{TAMANO}}',$size).Replace('{{SHA256}}',$sha)

$tmp = Join-Path ([IO.Path]::GetTempPath()) ('metazero_pages_' + [guid]::NewGuid().ToString('N'))
$hasPages = ((& git ls-remote --heads origin gh-pages) | Measure-Object).Count -gt 0
try {
    if ($hasPages) { Invoke-Git fetch origin gh-pages; Invoke-Git worktree add -B gh-pages $tmp origin/gh-pages }
    else { Invoke-Git worktree add --orphan -b gh-pages $tmp }
    Get-ChildItem $tmp -Force | Where-Object { $_.Name -ne '.git' } | Remove-Item -Recurse -Force
    Get-ChildItem (Join-Path $root 'site') -Force | ForEach-Object { Copy-Item $_.FullName $tmp -Recurse -Force }
    [IO.File]::WriteAllText((Join-Path $tmp 'index.html'),$html,(New-Object Text.UTF8Encoding($false)))
    Copy-Item $zip (Join-Path $tmp 'MetaZero-portable.zip') -Force
    New-Item -ItemType File (Join-Path $tmp '.nojekyll') -Force | Out-Null
    Push-Location $tmp
    try {
        Invoke-Git add -A
        if (& git status --porcelain) { Invoke-Git commit -m "Publicar MetaZero $date"; Invoke-Git push origin gh-pages }
        else { Write-Host 'GitHub Pages ya está actualizada.' }
    } finally { Pop-Location }
} finally {
    $ErrorActionPreference = 'Continue'
    if (Test-Path $tmp) { & git worktree remove --force $tmp 2>&1 | Out-Null }
    & git worktree prune 2>&1 | Out-Null
}
Write-Host "Publicado: https://yanker.github.io/Utils-MetaZero/"
Write-Host "SHA-256: $sha"
