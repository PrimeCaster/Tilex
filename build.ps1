$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $fw 'WPF'
$csc = Join-Path $fw 'csc.exe'

if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

$outDir = Join-Path $root 'bin'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$outExe = Join-Path $outDir 'Tilex.exe'

$sources = Get-ChildItem (Join-Path $root 'src') -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName }
if (-not $sources) {
    throw "No .cs source files found in $root\src"
}

$refs = @(
    "$fw\System.dll",
    "$fw\System.Core.dll",
    "$fw\System.Drawing.dll",
    "$fw\System.Windows.Forms.dll",
    "$fw\System.Web.Extensions.dll",
    "$fw\System.Xaml.dll",
    "$wpf\WindowsBase.dll",
    "$wpf\PresentationCore.dll",
    "$wpf\PresentationFramework.dll"
)

$argsList = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    "/out:$outExe",
    "/win32manifest:$(Join-Path $root 'app.manifest')"
)

$ico = Join-Path $root 'assets\tilex.ico'
if (Test-Path $ico) {
    $argsList += "/win32icon:$ico"
}

foreach ($r in $refs) {
    $argsList += "/reference:$r"
}
foreach ($s in $sources) {
    $argsList += $s
}

Write-Host "Building Tilex.exe with $($sources.Count) source files..."
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$info = Get-Item $outExe
Write-Host "SUCCESS: $($info.FullName) ($([math]::Round($info.Length/1KB, 1)) KB)"
