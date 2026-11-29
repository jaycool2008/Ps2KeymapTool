$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $root "src"
$bin = Join-Path $root "bin"
New-Item -ItemType Directory -Force $bin | Out-Null

$csc = "C:\WINDOWS\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$files = Get-ChildItem $src -Filter "*.cs" | ForEach-Object { $_.FullName }
& $csc /nologo /target:winexe /platform:x86 /out:"$bin\Ps2KeymapTool.exe" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll $files
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

New-Item -ItemType Directory -Force (Join-Path $bin "tools") | Out-Null
New-Item -ItemType Directory -Force (Join-Path $bin "data") | Out-Null
Copy-Item (Join-Path $root "tools\*") (Join-Path $bin "tools\") -Recurse -Force
Copy-Item (Join-Path $root "data\*") (Join-Path $bin "data\") -Recurse -Force

& "$bin\Ps2KeymapTool.exe" --selftest
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "BUILD OK"
