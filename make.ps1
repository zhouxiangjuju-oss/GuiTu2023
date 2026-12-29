param(
    [string]$Acad = 'C:\Program Files\Autodesk\AutoCAD 2023',
    [switch]$Tests
)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $framework 'csc.exe'
    $options = @('/nologo','/optimize+','/platform:x64','/codepage:65001','/warn:4','/warnaserror+')
    foreach ($file in 'System','System.Core','System.Xml','System.Xaml','System.Drawing') {
        $options += "/reference:$file.dll"
    }
    foreach ($file in 'PresentationFramework','PresentationCore','WindowsBase') {
        $options += "/reference:$framework\WPF\$file.dll"
    }
    $api = foreach ($lib in 'AcCoreMgd','AcDbMgd','AcMgd','AcWindows','AdWindows') {
        $location = Join-Path $Acad "$lib.dll"
        if (!(Test-Path -LiteralPath $location)) {throw "Missing AutoCAD reference $lib"}
        "/reference:$location"
    }
    [void][IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot 'output'))
    $files=(Get-ChildItem -LiteralPath .\code -Filter '*.cs').FullName
    & $compiler @options @api /target:library /out:output\GuiTu2023.dll @files
    if ($LASTEXITCODE -ne 0) {throw 'Library compilation failed'}
    Write-Output 'Built GuiTu2023.dll (AutoCAD 2023, x64)'
    if ($Tests) {
        & $compiler @options "/reference:$Acad\AdWindows.dll" /reference:output\GuiTu2023.dll /target:exe /out:tests\RunChecks.exe tests\RunChecks.cs
        if ($LASTEXITCODE -ne 0) {throw 'Test compilation failed'}
        & .\tests\RunChecks.exe $Acad
        if ($LASTEXITCODE -ne 0) {throw 'Validation failed'}
    }
} finally { Pop-Location }
