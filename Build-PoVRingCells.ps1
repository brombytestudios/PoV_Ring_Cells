<#
.SYNOPSIS
Baut das Plugin "PoV Ring Cells" nach Tools\PoVRingCells\dist\Senfdeckel-PoVRingCells\.

.DESCRIPTION
- Kompiliert mit dem in Windows enthaltenen csc.exe (.NET Framework 4, C# 5), wie die Ladeanzeige.
- Referenzen: BepInEx.dll und 0Harmony.dll aus dem BepInExPack in downloads\ (Version laut Tools\mods.json),
  UnityEngine-Dateien aus server\valheim_server_Data\Managed (nur fuer die Basisklasse BaseUnityPlugin).
  Path of Valheiman wird nicht referenziert, das Plugin spricht es zur Laufzeit per Reflection an.
- Ergebnis: dist\Senfdeckel-PoVRingCells\PoVRingCells.dll und dist\Senfdeckel-PoVRingCells.sha256.txt.
  Beim Spieler gehoert die DLL nach BepInEx\plugins\Senfdeckel-PoVRingCells\. Der Server braucht sie nicht.

- -Test (2.0.0): baut test\RingCellsTest.cs gegen die neue DLL und fuehrt ihn aus (Lesen des Freischalt-Stands von
  PoV Gem Rows, gesperrte Slots).

.EXAMPLE
.\Tools\PoVRingCells\Build-PoVRingCells.ps1 -Test
#>
[CmdletBinding()]
param([switch]$Test)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$root = Split-Path -Parent (Split-Path -Parent $here)
$src = Join-Path $here 'src'
$out = Join-Path $here 'dist\Senfdeckel-PoVRingCells'

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4) nicht gefunden.' }

$mods = Get-Content (Join-Path $root 'Tools\mods.json') -Raw | ConvertFrom-Json
$bep = $mods.packages | Where-Object { $_.kind -eq 'bepinex' } | Select-Object -First 1
$core = Join-Path $root ("downloads\{0}-{1}-{2}\extracted\BepInExPack_Valheim\BepInEx\core" -f $bep.namespace, $bep.name, $bep.version)
foreach ($n in 'BepInEx.dll', '0Harmony.dll') { if (-not (Test-Path (Join-Path $core $n))) { throw "$n fehlt in $core. Erst Tools\Install-Mods.ps1 -DownloadOnly." } }
$managed = Join-Path $root 'server-pov7\valheim_server_Data\Managed'   # 2.0.0: wie Gem Rows (PoV 7), mit assembly_valheim
$unityRefs = @('assembly_valheim.dll', 'assembly_utils.dll', 'UnityEngine.dll', 'UnityEngine.CoreModule.dll', 'netstandard.dll') | ForEach-Object { Join-Path $managed $_ } | Where-Object { Test-Path $_ }
if (-not ($unityRefs | Where-Object { $_ -like '*UnityEngine.CoreModule.dll' })) { throw "UnityEngine.CoreModule.dll fehlt in $managed." }

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force $out | Out-Null

$dll = Join-Path $out 'PoVRingCells.dll'
$refArgs = @(("/r:" + (Join-Path $core 'BepInEx.dll')), ("/r:" + (Join-Path $core '0Harmony.dll')), '/r:System.dll', '/r:System.Core.dll') +
           ($unityRefs | ForEach-Object { "/r:$_" })
& $csc /nologo /target:library /platform:anycpu /optimize+ /codepage:65001 /warnaserror+ ("/out:" + $dll) @refArgs `
    (Join-Path $src 'PoVRingCells.cs')
if ($LASTEXITCODE -ne 0) { throw 'Kompilieren fehlgeschlagen.' }

$lines = foreach ($f in Get-ChildItem $out -File) { '{0}  {1}  {2} Byte' -f (Get-FileHash $f.FullName -Algorithm SHA256).Hash, $f.Name, $f.Length }
$lines | Set-Content (Join-Path $here 'dist\Senfdeckel-PoVRingCells.sha256.txt') -Encoding ASCII
$lines | ForEach-Object { Write-Host $_ }
Write-Host "Gebaut: $out (gegen BepInEx aus $($bep.name) $($bep.version))"

if ($Test) {
    $bin = Join-Path $here 'test\bin'
    New-Item -ItemType Directory -Force $bin | Out-Null
    $exe = Join-Path $bin 'RingCellsTest.exe'
    & $csc /nologo /target:exe /platform:anycpu /codepage:65001 /warnaserror+ ("/out:" + $exe) ("/r:" + $dll) ("/r:" + (Join-Path $core 'Mono.Cecil.dll')) @refArgs (Join-Path $here 'test\RingCellsTest.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Test kompilieren fehlgeschlagen.' }
    foreach ($n in 'BepInEx.dll', '0Harmony.dll', 'Mono.Cecil.dll') { Copy-Item (Join-Path $core $n) $bin -Force }
    foreach ($r in $unityRefs) { Copy-Item $r $bin -Force }
    Copy-Item $dll $bin -Force
    $pov = Join-Path $root 'server-pov7\BepInEx\plugins\treextr-PathOfValheiman\PathOfValheiman\PathOfValheiman.dll'
    # 2.0.1: Rucksack-API (AdventureBackpacks) aus dem Download-Cache, alle vorhandenen Versionen
    $ab = @(Get-ChildItem (Join-Path $root 'downloads') -Directory -Filter 'Vapok-AdventureBackpacks-*' -ErrorAction SilentlyContinue |
        ForEach-Object { Join-Path $_.FullName 'extracted\plugins\AdventureBackpacks.dll' } | Where-Object { Test-Path $_ })
    & $exe $pov @ab
    if ($LASTEXITCODE -ne 0) { throw "Offline-Test: Fehler (Exit $LASTEXITCODE)" }
}
