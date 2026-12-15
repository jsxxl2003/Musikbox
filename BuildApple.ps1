param([Parameter(Mandatory)][string]$Target)
$ErrorActionPreference='Stop'
$tool=Join-Path $Target 'Apple-Favoriten'
dotnet publish "$PSScriptRoot/Diagnostics/AppleFavorites/AppleFavorites.csproj" -c Release -r win-x64 --self-contained true -p:NuGetAudit=false -o $tool -clp:ErrorsOnly
if($LASTEXITCODE){throw 'Apple-Werkzeug konnte nicht gebaut werden'}
$base=(Resolve-Path -LiteralPath $tool).Path
if((Split-Path $base -Leaf) -ne 'Apple-Favoriten' -or (Get-Item -LiteralPath $base).LinkType){throw 'Unerwartetes Ziel'}
Get-ChildItem -LiteralPath $base -File -Filter *.exe | Where-Object { $_.Name -ne 'Apple-Favoriten-Test.exe' -and $_.Name -match '^(createdump|idevice.*|iproxy|irecovery|ios_webkit_debug_proxy|plist_cmp|plist_test|plistutil|usbmuxd)\.exe$PSScriptRoot/Diagnostics/AppleFavorites/*LICENSE.txt","$PSScriptRoot/Diagnostics/AppleFavorites/LGPL-2.1.txt","$PSScriptRoot/Diagnostics/AppleFavorites/DRITTKOMPONENTEN.txt" $tool
$test=Join-Path ([IO.Path]::GetTempPath()) ("MW-Apple-"+[guid]::NewGuid())
New-Item -ItemType Directory -Path $test|Out-Null
$exe=Join-Path $tool 'Apple-Favoriten-Test.exe'
function Invoke-AppleCheck([string[]]$Arguments,[int]$Expected) {
 $process=Start-Process -FilePath $exe -ArgumentList $Arguments -WorkingDirectory $test -WindowStyle Hidden -PassThru
 if(!$process.WaitForExit(60000)){throw 'Zeitlimit im Apple-Selbsttest'}
 if($process.ExitCode -ne $Expected){throw "Apple-Test fehlgeschlagen in $test"}
}
Invoke-AppleCheck @('--selftest','Test.txt') 0
Get-Content "$test/Test.txt" | Select-String 'Testtitel|Albumcover-Test'
# Missing input fails before any USB connection. Verify real CLI dispatch.
Invoke-AppleCheck @('--album-cover-test','Missing.json','CoverCheck') 1
$result=Get-Content "$test/CoverCheck/Ergebnis.json" -Raw|ConvertFrom-Json
if($result.Success -or $result.Message -notlike '*Missing.json*'){throw 'Albumcover-Befehl nicht erkannt'}
"Apple-Tests bestanden: $(@(Get-Content "$test/Test.txt" | Where-Object {$_ -like 'PASS *'}).Count) + Befehlspruefung"
 } | ForEach-Object { Remove-Item -LiteralPath $_.FullName }
Copy-Item "$PSScriptRoot/Diagnostics/AppleFavorites/*LICENSE.txt","$PSScriptRoot/Diagnostics/AppleFavorites/LGPL-2.1.txt","$PSScriptRoot/Diagnostics/AppleFavorites/DRITTKOMPONENTEN.txt" $tool
$test=Join-Path ([IO.Path]::GetTempPath()) ("MW-Apple-"+[guid]::NewGuid())
New-Item -ItemType Directory -Path $test|Out-Null
$exe=Join-Path $tool 'Apple-Favoriten-Test.exe'
function Invoke-AppleCheck([string[]]$Arguments,[int]$Expected) {
 $process=Start-Process -FilePath $exe -ArgumentList $Arguments -WorkingDirectory $test -WindowStyle Hidden -PassThru
 if(!$process.WaitForExit(60000)){throw 'Zeitlimit im Apple-Selbsttest'}
 if($process.ExitCode -ne $Expected){throw "Apple-Test fehlgeschlagen in $test"}
}
Invoke-AppleCheck @('--selftest','Test.txt') 0
Get-Content "$test/Test.txt" | Select-String 'Testtitel|Albumcover-Test'
# Missing input fails before any USB connection. Verify real CLI dispatch.
Invoke-AppleCheck @('--album-cover-test','Missing.json','CoverCheck') 1
$result=Get-Content "$test/CoverCheck/Ergebnis.json" -Raw|ConvertFrom-Json
if($result.Success -or $result.Message -notlike '*Missing.json*'){throw 'Albumcover-Befehl nicht erkannt'}
"Apple-Tests bestanden: $(@(Get-Content "$test/Test.txt" | Where-Object {$_ -like 'PASS *'}).Count) + Befehlspruefung"
