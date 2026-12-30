# Compila Isola.exe con il compilatore gia' presente in Windows (non serve installare nulla).
# Uso: powershell -ExecutionPolicy Bypass -File costruisci.ps1 [-Fuori <cartella>]
param([string]$Fuori = (Join-Path $env:TEMP 'Isola-costruita'))
$ErrorActionPreference = 'Stop'
$qui = Split-Path -Parent $MyInvocation.MyCommand.Path
$net = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$meta = Join-Path $env:windir 'System32\WinMetadata'
New-Item -ItemType Directory -Force -Path $Fuori | Out-Null
$rif = @('System.dll','System.Core.dll','System.Drawing.dll','System.Security.dll','System.Windows.Forms.dll') | ForEach-Object { "/r:$_" }
$rif += @('System.Runtime.dll','System.Runtime.InteropServices.WindowsRuntime.dll','System.Runtime.WindowsRuntime.dll') | ForEach-Object { "/r:$(Join-Path $net $_)" }
$rif += Get-ChildItem (Join-Path $qui 'librerie\*.dll') | ForEach-Object { "/r:$($_.FullName)" }
$rif += @('Windows.Foundation','Windows.UI','Windows.ApplicationModel','Windows.Data','Windows.Storage','Windows.Media') | ForEach-Object { "/r:$(Join-Path $meta ($_ + '.winmd'))" }
$sorgenti = Get-ChildItem (Join-Path $qui 'codice\*.cs') | ForEach-Object { $_.FullName }
$opz = @('/nologo','/platform:x64','/optimize+','/target:winexe','/codepage:65001','/utf8output',"/win32manifest:$(Join-Path $qui 'codice\app.manifest')","/out:$(Join-Path $Fuori 'Isola.exe')")
$icona = Join-Path $qui 'codice\isola.ico'; if (Test-Path $icona) { $opz += "/win32icon:$icona" }
[Console]::OutputEncoding = [Text.Encoding]::UTF8
& (Join-Path $net 'csc.exe') @opz @rif @sorgenti
if ($LASTEXITCODE -ne 0) { throw 'Compilazione non riuscita' }
Copy-Item (Join-Path $qui 'librerie\*.dll') $Fuori -Force
# Se il progetto arriva da uno ZIP scaricato, Windows segna le librerie come "da Internet" e .NET puo' rifiutarle.
Get-ChildItem $Fuori -File | Unblock-File
Write-Output "Pronto: $(Join-Path $Fuori 'Isola.exe')"
