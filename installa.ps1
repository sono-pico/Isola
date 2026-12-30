# Installa (o aggiorna) Isola su questo PC e la fa partire. Non serve essere amministratori.
#   powershell -ExecutionPolicy Bypass -File installa.ps1          installa e avvia
#   powershell -ExecutionPolicy Bypass -File installa.ps1 -Togli   disinstalla e rimette tutto com'era
param([switch]$Togli, [switch]$SenzaClaude)
$ErrorActionPreference = 'Stop'
$qui = Split-Path -Parent $MyInvocation.MyCommand.Path
$casa = Join-Path $env:LOCALAPPDATA 'Isola'; $exe = Join-Path $casa 'Isola.exe'
$avvio = Join-Path ([Environment]::GetFolderPath('Startup')) 'Isola.lnk'
$menu = Join-Path ([Environment]::GetFolderPath('Programs')) 'Isola.lnk'
$impostazioni = Join-Path $env:USERPROFILE '.claude\settings.json'

function Get-Accese { @(Get-Process Isola -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }) }
function Stop-Isola {
  if (-not (Test-Path $exe) -or -not (Get-Accese).Count) { return }
  Start-Process $exe -ArgumentList '--chiudi' -Wait
  for ($i = 0; $i -lt 40 -and (Get-Accese).Count; $i++) { Start-Sleep -Milliseconds 200 }
  Get-Accese | Stop-Process -Force
}

# ---- avvisi di Claude Code: si aggiungono in fondo a settings.json, il resto del file non cambia di una virgola ----
$quando = [ordered]@{ UserPromptSubmit = ''; PreToolUse = 'AskUserQuestion|ExitPlanMode'; PostToolUse = 'AskUserQuestion|ExitPlanMode'; PermissionRequest = ''; Notification = 'permission_prompt|elicitation_dialog|elicitation_url_dialog|agent_needs_input'; Stop = ''; StopFailure = ''; Interrupt = ''; SessionEnd = '' }
function Get-Blocco {
  $via = $exe.Replace('\', '\\'); $righe = foreach ($e in $quando.Keys) {
    $m = if ($quando[$e]) { '"matcher": "' + $quando[$e] + '", ' } else { '' }; $a = if ($e -in 'Interrupt', 'SessionEnd') { '' } else { ', "async": true' }
    '    "' + $e + '": [{ ' + $m + '"hooks": [{ "type": "command", "command": "' + $via + '", "args": ["--claude"], "timeout": 10' + $a + ' }] }]'
  }
  '  "hooks": {' + "`n" + ($righe -join ",`n") + "`n  }"
}
function Get-Resto($j) { ($j.PSObject.Properties | Where-Object { $_.Name -ne 'hooks' } | ForEach-Object { $_.Name + '=' + ($_.Value | ConvertTo-Json -Depth 32 -Compress) }) -join "`n" }
function Set-Avvisi([bool]$metti) {
  if (-not (Test-Path (Split-Path $impostazioni))) { return 'Claude Code non trovato: avvisi non aggiunti' }
  $testo = if (Test-Path $impostazioni) { [IO.File]::ReadAllText($impostazioni) } else { "{`n}`n" }
  $j = $testo | ConvertFrom-Json; $blocco = Get-Blocco; $unix = $testo.Replace("`r`n", "`n"); $ce = $null -ne $j.PSObject.Properties['hooks']
  if ($metti -and $unix.Contains($blocco)) { return "Avvisi di Claude Code gia' presenti" }
  if (-not $metti -and -not $testo.Contains('\\Isola\\Isola.exe')) { return 'Nessun avviso da togliere' }
  if ($metti -and -not $ce) {
    $fine = $testo.LastIndexOf('}'); $prima = $testo.Substring(0, $fine).TrimEnd(); $virgola = if ($prima.EndsWith('{')) { '' } else { ',' }
    $nuovo = $prima + $virgola + "`n" + $blocco + "`n" + $testo.Substring($fine)
  }
  elseif (-not $metti -and $unix.Contains($blocco)) { $nuovo = $unix.Replace(",`n" + $blocco, '').Replace($blocco + ",`n", '').Replace($blocco, '') }
  else {
    # Ci sono gia' altri avvisi: si tengono tutti e si cambiano solo quelli dell'isola.
    $h = [ordered]@{}; if ($ce) { foreach ($p in $j.hooks.PSObject.Properties) { $r = @($p.Value | Where-Object { -not ($_.hooks | Where-Object { $_.command -like '*\Isola\Isola.exe' }) }); if ($r.Count) { $h[$p.Name] = $r } } }
    if ($metti) { $miei = ('{' + $blocco + '}' | ConvertFrom-Json).hooks; foreach ($p in $miei.PSObject.Properties) { $h[$p.Name] = @(@($h[$p.Name]) + @($p.Value) | Where-Object { $_ }) } }
    $k = $testo | ConvertFrom-Json; $k.PSObject.Properties.Remove('hooks'); if ($h.Count) { $k | Add-Member -NotePropertyName hooks -NotePropertyValue ([pscustomobject]$h) }; $nuovo = $k | ConvertTo-Json -Depth 32
  }
  $dopo = $nuovo | ConvertFrom-Json; if ((Get-Resto $dopo) -ne (Get-Resto $j)) { throw 'Le impostazioni di Claude sarebbero cambiate: non ho scritto nulla' }
  if (Test-Path $impostazioni) { Copy-Item $impostazioni (Join-Path $casa ('settings-prima-{0:yyyyMMdd-HHmmss}.json' -f (Get-Date))) }
  [IO.File]::WriteAllText($impostazioni, $nuovo, (New-Object Text.UTF8Encoding $false)); if ($metti) { 'Avvisi di Claude Code aggiunti' } else { 'Avvisi di Claude Code tolti' }
}
# Parte con un'attivita' pianificata, appena si entra in Windows. I collegamenti in "Esecuzione automatica" Windows li apre
# per ultimi, anche dopo due minuti: quello resta solo come riserva, se l'attivita' non si puo' creare.
$compito = 'Isola'
function Set-Partenza {
  try {
    $io = [Security.Principal.WindowsIdentity]::GetCurrent().Name
    $o = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero) -Priority 4 -MultipleInstances IgnoreNew
    Register-ScheduledTask -TaskName $compito -Description "Fa partire l'isola appena si entra in Windows" -Force -Action (New-ScheduledTaskAction -Execute $exe -WorkingDirectory $casa) -Trigger (New-ScheduledTaskTrigger -AtLogOn -User $io) -Principal (New-ScheduledTaskPrincipal -UserId $io -LogonType Interactive -RunLevel Limited) -Settings $o -ErrorAction Stop | Out-Null
    if (Test-Path $avvio) { Remove-Item $avvio }; $true
  } catch { New-Collegamento $avvio; $false }
}
function New-Collegamento([string]$dove) { $s = (New-Object -ComObject WScript.Shell).CreateShortcut($dove); $s.TargetPath = $exe; $s.WorkingDirectory = $casa; $s.Description = 'Isola dinamica'; $s.IconLocation = "$exe,0"; $s.Save() }

New-Item -ItemType Directory -Force -Path $casa | Out-Null
if ($Togli) {
  Set-Avvisi $false; Stop-Isola; if (Test-Path $exe) { Start-Process $exe -ArgumentList '--ripristina' -Wait }; $avvio, $menu | Where-Object { Test-Path $_ } | Remove-Item; Get-ScheduledTask -TaskName $compito -TaskPath '\' -ErrorAction SilentlyContinue | Unregister-ScheduledTask -Confirm:$false
  Get-ChildItem $casa -File | Where-Object { $_.Name -in 'Isola.exe', 'calendari.txt' -or $_.Name -like 'SharpDX*.dll' } | Remove-Item; Write-Output "Isola tolta, compresi i link dei calendari. In $casa restano solo le tue scelte."; return
}
$fatto = Join-Path $env:TEMP 'Isola-costruita'; & (Join-Path $qui 'costruisci.ps1') -Fuori $fatto | Out-Null
Stop-Isola; for ($i = 0; ; $i++) { try { Copy-Item (Join-Path $fatto '*') $casa -Force; break } catch { if ($i -ge 15) { throw }; Start-Sleep -Milliseconds 300 } }
New-Collegamento $menu; $subito = Set-Partenza; if (-not $SenzaClaude) { Set-Avvisi $true }
# La avvia Windows (o Esplora file, come con un doppio clic): cosi' non dipende dalla finestra da cui e' partito questo script.
if ($subito) { Start-ScheduledTask -TaskName $compito } else { Start-Process explorer.exe -ArgumentList ('"' + $menu + '"') }; for ($i = 0; $i -lt 40 -and -not (Get-Accese).Count; $i++) { Start-Sleep -Milliseconds 200 }
if ((Get-Accese).Count) { Write-Output "Isola installata in $casa e accesa." } else { Write-Output "Isola installata in $casa. Aprila dal menu Start." }
