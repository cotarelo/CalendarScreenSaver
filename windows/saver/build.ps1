# Compila CalendarScreenSaver.scr con el compilador C# incluido en Windows (.NET Framework 4).
# No requiere Visual Studio.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }

& $csc /nologo /target:winexe /out:CalendarScreenSaver.scr `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll `
    CalendarScreenSaver.cs

if ($LASTEXITCODE -ne 0) { throw "La compilación falló" }
Write-Output "Compilado: $(Join-Path $PSScriptRoot 'CalendarScreenSaver.scr')"
Write-Output "Para instalarlo: clic derecho sobre el .scr -> Instalar."
