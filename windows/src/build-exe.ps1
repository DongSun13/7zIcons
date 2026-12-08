# Build app\7zIcons.exe from src\Program.cs + src\AssemblyInfo.cs
# Uses the C# compiler bundled with .NET Framework (no Visual Studio needed).
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
if (-not $here) { $here = Split-Path -Parent $MyInvocation.MyCommand.Path }
$kitRoot = Split-Path -Parent $here
$assets = Join-Path $kitRoot 'assets'
$outDir = Join-Path $kitRoot 'release'
if (-not (Test-Path -LiteralPath $outDir)) { New-Item -ItemType Directory -Force -Path $outDir | Out-Null }
$out = Join-Path $outDir '7zIcons.exe'

$candidates = @(
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'),
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe')
)
$csc = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) { throw 'C# compiler (csc.exe) not found. Install .NET Framework 4.x.' }

if (Test-Path -LiteralPath $out) {
    foreach ($p in Get-Process -Name '7zIcons' -ErrorAction SilentlyContinue) { try { $p.Kill(); $p.WaitForExit(3000) } catch { } }
    Start-Sleep -Milliseconds 400
}

$list = New-Object System.Collections.Generic.List[string]
$list.Add('/nologo'); $list.Add('/target:winexe'); $list.Add('/codepage:65001')
$list.Add('/optimize+'); $list.Add('/platform:anycpu'); $list.Add('/out:' + $out)
$list.Add('/win32icon:' + (Join-Path $assets 'FileIcons\7z.ico'))
foreach ($r in @('System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll')) { $list.Add('/r:' + $r) }
foreach ($f in Get-ChildItem -LiteralPath (Join-Path $assets 'FileIcons') -Filter *.ico) { $list.Add('/resource:' + $f.FullName + ',FI.' + $f.Name) }
foreach ($f in Get-ChildItem -LiteralPath (Join-Path $assets 'ToolBar\48x36') -Filter *.bmp) { $list.Add('/resource:' + $f.FullName + ',TB48.' + $f.Name) }
foreach ($f in Get-ChildItem -LiteralPath (Join-Path $assets 'ToolBar\24x24') -Filter *.bmp) { $list.Add('/resource:' + $f.FullName + ',TB24.' + $f.Name) }
foreach ($f in Get-ChildItem -LiteralPath (Join-Path $assets 'ProgramIcons') -Filter *.ico) { $list.Add('/resource:' + $f.FullName + ',PI.' + $f.Name) }
foreach ($f in Get-ChildItem -LiteralPath (Join-Path $assets 'Restore\ProgramIcons') -Filter *.ico) { $list.Add('/resource:' + $f.FullName + ',RPI.' + $f.Name) }
foreach ($f in Get-ChildItem -LiteralPath (Join-Path $assets 'Restore\ToolBar\48x36') -Filter *.bmp) { $list.Add('/resource:' + $f.FullName + ',RTB48.' + $f.Name) }
foreach ($f in Get-ChildItem -LiteralPath (Join-Path $assets 'Restore\ToolBar\24x24') -Filter *.bmp) { $list.Add('/resource:' + $f.FullName + ',RTB24.' + $f.Name) }
$list.Add((Join-Path $here 'AssemblyInfo.cs'))
$list.Add((Join-Path $here 'Program.cs'))

& $csc $list.ToArray()
if ($LASTEXITCODE -ne 0) { throw ('csc failed with exit code ' + $LASTEXITCODE) }
$fi = Get-Item $out
Write-Host ('built: ' + $out + '  (' + [math]::Round($fi.Length/1MB,2) + ' MB, v' + $fi.VersionInfo.FileVersion + ')')
