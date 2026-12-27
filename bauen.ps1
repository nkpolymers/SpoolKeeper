# Baut SpoolKeeper.exe mit dem in Windows enthaltenen C#-Compiler.
# Aufruf:  powershell -ExecutionPolicy Bypass -File bauen.ps1 [-Test] [-Ziel Datei.exe]
param([switch]$Test, [string]$Ziel = "$PSScriptRoot\SpoolKeeper.exe")
$ErrorActionPreference = 'Stop'
$hier = $PSScriptRoot
$net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"

if ($Test) {
    $exe = Join-Path $env:TEMP "filament-logiktests-$PID.exe"
    & "$net\csc.exe" /nologo /codepage:65001 /warn:4 /out:$exe /r:System.Runtime.Serialization.dll /r:System.Xml.dll "$hier\src\Modell.cs" "$hier\src\Sprache.cs" "$hier\tests\LogikTests.cs"
    if ($LASTEXITCODE) { exit 1 }
    & $exe $env:TEMP
    $code = $LASTEXITCODE
    Remove-Item $exe
    exit $code
}

$ref = 'PresentationFramework', 'PresentationCore', 'WindowsBase' | ForEach-Object { "/r:$net\WPF\$_.dll" }
$ref += 'System.Xaml', 'System.Xml', 'System.Runtime.Serialization', 'System.Windows.Forms', 'System.Drawing' | ForEach-Object { "/r:$net\$_.dll" }
$res = Get-ChildItem "$hier\src\*.xaml" | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
$res += "/resource:$hier\src\app.ico,app.ico" # für das Symbol neben der Uhr
$res += "/resource:$hier\src\paypal-qr.png,paypal-qr.png"
$src = Get-ChildItem "$hier\src\*.cs" | ForEach-Object { $_.FullName }
& "$net\csc.exe" /nologo /codepage:65001 /target:winexe /platform:anycpu /optimize+ /warn:4 `
    "/out:$Ziel" "/win32icon:$hier\src\app.ico" "/win32manifest:$hier\src\app.manifest" $ref $res $src
if ($LASTEXITCODE) { exit 1 }
Write-Output "Fertig: $Ziel"
