$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root 'Crasher Editor V1.5.exe'
$meta = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($source)
if ($meta.FileVersion -ne '1.5.0.0' -or $meta.CompanyName -ne '3AZYE') { throw 'Incorrect V1.5 executable metadata.' }
Add-Type -AssemblyName System.Drawing
$icon = [System.Drawing.Icon]::ExtractAssociatedIcon($source)
if ($null -eq $icon) { throw 'Missing executable icon.' }
$icon.Dispose()
$iconBytes = [IO.File]::ReadAllBytes((Join-Path $root 'assets/CrasherEditor.ico'))
if ([BitConverter]::ToUInt16($iconBytes, 4) -lt 6) { throw 'Missing multi-frame icon.' }
$dist = Join-Path $root 'dist'
if (Test-Path $dist) { throw 'Expected a clean packaging directory.' }
New-Item -ItemType Directory -Path $dist | Out-Null
$exe = Join-Path $dist 'Crasher.Editor.V1.5.exe'
$zip = Join-Path $dist 'Crasher.Editor.V1.5.zip'
$guide = Join-Path $dist 'README.txt'
Copy-Item -LiteralPath $source -Destination $exe
@(
  'Crasher Editor V1.5 - 3AZYE'
  ''
  'Close Castle Crashers before editing.'
  'Load cc_save.dat, edit, then Apply Changes. A backup is made automatically.'
  'Temporarily disable Steam Cloud before Start New Save or backup restoration.'
  'https://github.com/3AYZE/CrasherEditor'
) | Set-Content -Encoding ascii $guide
Compress-Archive -LiteralPath @($exe,$guide) -DestinationPath $zip
$checksums = foreach ($file in @($exe,$zip)) {
  $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
  "$hash  $([IO.Path]::GetFileName($file))"
}
[IO.File]::WriteAllText((Join-Path $dist 'SHA256SUMS.txt'),(($checksums -join [char]10) + [char]10),[Text.Encoding]::ASCII)
$checkDir = Join-Path ([IO.Path]::GetTempPath()) ('cc-package-check-' + [Guid]::NewGuid().ToString('N'))
try {
  Expand-Archive -LiteralPath $zip -DestinationPath $checkDir
  if ((Get-FileHash -LiteralPath (Join-Path $checkDir 'Crasher.Editor.V1.5.exe')).Hash -ne (Get-FileHash -LiteralPath $exe).Hash) { throw 'ZIP executable verification failed.' }
} finally {
  if (Test-Path $checkDir) { Remove-Item -LiteralPath $checkDir -Recurse -Force }
}
Write-Host 'V1.5 EXE and ZIP verified.'
