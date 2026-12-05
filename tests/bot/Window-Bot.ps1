# Fenster-Bot fuer "Two Behind The Wheel".
# Startet das Spiel im Fenster (nicht headless), gibt echte Tastatur- und Mausereignisse
# auf Betriebssystem-Ebene ab (keybd_event/mouse_event mit Scancodes; das Spiel liest
# die Tasten physisch) und macht nach jedem Schritt einen Screenshot.
# Ergebnis: Screenshots in tests/bot/bericht/screens/, Protokoll in tests/bot/bericht/fenster-lauf.log (beides lokal, .gitignore).
# Headless-Prüfungen laufen über tools\spieltests.ps1; der Bericht vom 05.12.2026 steht in docs/review/BOT-TEST.md.
# Aendert keinen Spielcode. Nicht fuer den Start ohne Fokus gedacht: Waehrend des Laufs
# keine anderen Fenster bedienen, die Eingaben landen im Vordergrundfenster.

param(
    [int]$MonkeySeconds = 120,
    [switch]$Ablauf,
    # Leer: Godot .NET laut .godot-version über tools\godot-finden.ps1 (Fensterfassung)
    [string]$GameExe = "",
    [string]$ProjectPath = "",
    [string[]]$GameArgs = @()
)

$ErrorActionPreference = "Continue"
$root = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
if ($ProjectPath -eq "") { $ProjectPath = Join-Path $root "game" }
if ($GameExe -eq "") { . (Join-Path $root "tools\godot-finden.ps1"); $GameExe = Find-Godot }
$shots = Join-Path $PSScriptRoot "bericht\screens"
$logFile = Join-Path $PSScriptRoot "bericht\fenster-lauf.log"
New-Item -ItemType Directory -Force -Path $shots | Out-Null
Remove-Item (Join-Path $shots "*.png") -ErrorAction SilentlyContinue

Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class Native {
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint x, uint y, uint data, UIntPtr extra);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
"@
Add-Type -AssemblyName System.Drawing

$KEYUP = 0x0002; $SCAN = 0x0008
$MOUSE = @{ LeftDown = 0x0002; LeftUp = 0x0004; RightDown = 0x0008; RightUp = 0x0010 }
$SC = @{ W = 0x11; A = 0x1E; S = 0x1F; D = 0x20; Space = 0x39; Tab = 0x0F; H = 0x23; Q = 0x10; E = 0x12;
         Esc = 0x01; Backspace = 0x0E; Enter = 0x1C; F7 = 0x41 }

$log = New-Object System.Collections.Generic.List[string]
$results = New-Object System.Collections.Generic.List[object]
$lastHash = $null
function Write-Log([string]$s) { $line = "{0:HH:mm:ss} {1}" -f (Get-Date), $s; $log.Add($line); Write-Host $line }

function Get-GameWindow {
    $p = Get-Process | Where-Object { $_.ProcessName -like "Godot_v4.7.2*" -and $_.MainWindowHandle -ne 0 } | Select-Object -First 1
    return $p
}

function Focus-Game($proc) {
    # Alt-Taste kurz druecken, damit Windows den Vordergrundwechsel erlaubt.
    [Native]::keybd_event(0x12, 0x38, 0, [UIntPtr]::Zero); [Native]::keybd_event(0x12, 0x38, $KEYUP, [UIntPtr]::Zero)
    [Native]::SetForegroundWindow($proc.MainWindowHandle) | Out-Null
    Start-Sleep -Milliseconds 300
}

function Get-Rect($proc) {
    $r = New-Object Native+RECT
    [Native]::GetWindowRect($proc.MainWindowHandle, [ref]$r) | Out-Null
    return $r
}

function Take-Shot($proc, [string]$name) {
    $r = Get-Rect $proc
    $w = $r.Right - $r.Left; $h = $r.Bottom - $r.Top
    if ($w -le 0 -or $h -le 0) { return $null }
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($r.Left, $r.Top, 0, 0, (New-Object System.Drawing.Size $w, $h))
    $file = Join-Path $shots "$name.png"
    $bmp.Save($file, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    return $file
}

function Step($proc, [string]$name, [string]$erwartet, [scriptblock]$aktion) {
    Focus-Game $proc
    & $aktion
    Start-Sleep -Milliseconds 350
    $file = Take-Shot $proc $name
    $hash = if ($file) { (Get-FileHash $file -Algorithm SHA256).Hash } else { "" }
    $geaendert = if ($lastHash -and $hash) { $hash -ne $lastHash } else { $null }
    $lastHash = $hash
    $alive = -not $proc.HasExited -and $proc.Responding
    $results.Add([pscustomobject]@{ Schritt = $name; Erwartet = $erwartet; BildGeaendert = $geaendert; Lebt = $alive; Screenshot = $file })
    Write-Log ("{0}: Bild geaendert={1}, lebt={2}" -f $name, $geaendert, $alive)
}

function Key-Hold($name, [int]$ms) {
    [Native]::keybd_event(0, [byte]$SC[$name], $SCAN, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds $ms
    [Native]::keybd_event(0, [byte]$SC[$name], $SCAN -bor $KEYUP, [UIntPtr]::Zero)
}

function Mouse-Click([string]$button, [int]$ms) {
    $r = Get-Rect $script:proc
    [Native]::SetCursorPos([int](($r.Left + $r.Right) / 2), [int](($r.Top + $r.Bottom) / 2)) | Out-Null
    if ($button -eq "Left") { [Native]::mouse_event($MOUSE.LeftDown, 0, 0, 0, [UIntPtr]::Zero) }
    else { [Native]::mouse_event($MOUSE.RightDown, 0, 0, 0, [UIntPtr]::Zero) }
    Start-Sleep -Milliseconds $ms
    if ($button -eq "Left") { [Native]::mouse_event($MOUSE.LeftUp, 0, 0, 0, [UIntPtr]::Zero) }
    else { [Native]::mouse_event($MOUSE.RightUp, 0, 0, 0, [UIntPtr]::Zero) }
}

# ---- Start ----
$logDir = Join-Path $env:APPDATA "Godot\app_userdata\Zwei am Steuer\logs"
$godotLog = Join-Path $logDir "godot.log"
$logBefore = if (Test-Path $godotLog) { (Get-Item $godotLog).Length } else { 0 }

$startedAt = Get-Date
$argList = @("--path", "`"$ProjectPath`"") + $GameArgs
Write-Log "Starte Spiel: $GameExe $($argList -join ' ')"
$started = Start-Process -FilePath $GameExe -ArgumentList $argList -PassThru
$script:proc = $null
for ($i = 0; $i -lt 60 -and -not $script:proc; $i++) {
    Start-Sleep -Milliseconds 500
    $script:proc = Get-GameWindow
}
if (-not $script:proc) {
    Write-Log "FEHLER: Spielfenster nicht gefunden."
    $log | Set-Content -Encoding utf8 $logFile
    exit 1
}
Start-Sleep -Seconds 6
$proc = $script:proc

# ---- Schritte mit echten Eingaben ----
Step $proc "00-start" "Spiel laeuft, Hof mit Anzeige" { }
Step $proc "01-gas-W" "Wagen faehrt nach vorn" { Key-Hold "W" 1500 }
Step $proc "02-lenken-A-D" "Wagen lenkt nach links und rechts" { Key-Hold "A" 700; Key-Hold "D" 700 }
Step $proc "03-drift-Space" "Drift, Wagen wird seitlich" { Key-Hold "W" 600; Key-Hold "Space" 400 }
Step $proc "04-hupe-H" "Hupe, Ton und evtl. Anzeige" { Key-Hold "H" 300 }
Step $proc "05-tausch-Tab" "Rollentausch oder Anzeige" { Key-Hold "Tab" 300 }
Step $proc "06-schuss-Linksklick" "Schuss im Hof (PR #12: Softeis-Werfer)" { Mouse-Click "Left" 300 }
Step $proc "07-zielen-Rechts-halten" "Haken/Zielen, Anzeige reagiert" { Mouse-Click "Right" 1200 }
Step $proc "08-sondergerat-Q" "Sonderwaffe" { Key-Hold "Q" 300 }
Step $proc "09-sorte-E" "Eissorte wechseln" { Key-Hold "E" 300 }
Step $proc "10-pause-Esc" "Pause-Anzeige" { Key-Hold "Esc" 300 }
Step $proc "11-weiter-Esc" "Pause endet, Spiel laeuft" { Key-Hold "Esc" 300 }
Step $proc "12-neustart-Backspace" "Neustart der Runde" { Key-Hold "Backspace" 300 }
Step $proc "13-enter-ueberspringt" "Enter ueberspringt den Hof (PR #12)" { Key-Hold "Enter" 300 }

# ---- Spielablauf bis Rundenende (F7 spult je 1 Minute vor, Debug-Build) ----
if ($Ablauf) {
    Write-Log "Ablauf: 15 Minuten per F7 vorspulen, Screenshot alle 3 Minuten"
    for ($m = 1; $m -le 16; $m++) {
        Focus-Game $proc
        Key-Hold "F7" 250
        Start-Sleep -Milliseconds 600
        if ($m % 3 -eq 0 -or $m -eq 16) { Take-Shot $proc ("ablauf-min{0:D2}" -f $m) | Out-Null }
        if ($proc.HasExited -or -not $proc.Responding) { Write-Log "Spiel nicht mehr ansprechbar nach $m Minuten"; break }
    }
    # Nach dem Timer folgt der Final-Sprint (ca. 30 s mit Chefin-Auftrag), danach kommt der Endbildschirm.
    Write-Log "Warte 40 s auf Final-Sprint und Endbildschirm"
    Start-Sleep -Seconds 40
    Take-Shot $proc "ablauf-ende" | Out-Null
    Write-Log ("Ende-Screenshot: lebt={0}" -f (-not $proc.HasExited))
    Focus-Game $proc
    Key-Hold "Backspace" 300
    Start-Sleep -Seconds 2
    Take-Shot $proc "ablauf-neue-runde" | Out-Null
    Write-Log "Ablauf fertig: lebt=$(-not $proc.HasExited)"
}

# ---- Monkey-Test ----
$keys = @("W", "A", "S", "D", "Space", "Tab", "H", "Q", "E", "Enter", "Backspace")
$rnd = New-Object System.Random 4242
$end = (Get-Date).AddSeconds($(if ($Ablauf) { 0 } else { $MonkeySeconds }))
$n = 0; $nextShot = (Get-Date).AddSeconds(30); $hangs = 0
if (-not $Ablauf) { Write-Log "Monkey-Test $MonkeySeconds s, Seed 4242" }
while ((Get-Date) -lt $end) {
    Focus-Game $proc
    $k = $rnd.Next(0, $keys.Count + 2)
    if ($k -lt $keys.Count) { Key-Hold $keys[$k] ($rnd.Next(80, 400)) }
    elseif ($k -eq $keys.Count) { Mouse-Click "Left" ($rnd.Next(80, 300)) }
    else { Mouse-Click "Right" ($rnd.Next(80, 300)) }
    $n++
    Start-Sleep -Milliseconds $rnd.Next(50, 250)
    if (-not $proc.Responding) { $hangs++; Write-Log "Keine Antwort des Fensters (Eintrag $n)"; Start-Sleep -Seconds 3 }
    if ($proc.HasExited) { Write-Log "Spiel beendet waehrend Monkey-Test nach $n Eingaben"; break }
    if ((Get-Date) -gt $nextShot) { Take-Shot $proc ("monkey-{0:D4}" -f $n) | Out-Null; $nextShot = (Get-Date).AddSeconds(30) }
}
Write-Log "Monkey-Test fertig: $n Eingaben, Hänger=$hangs, lebt=$(-not $proc.HasExited)"
Take-Shot $proc "99-nach-monkey" | Out-Null

# ---- Beenden ----
if (-not $proc.HasExited) {
    Focus-Game $proc
    $proc.CloseMainWindow() | Out-Null
    $exited = $proc.WaitForExit(15000)
    Write-Log "Beenden per Fenster-Schliessen: beendet=$exited"
}

# ---- Log des Spiels ----
# Godot rotiert seine Logs: der Lauf steht in der zuletzt geschriebenen godot<Zeitstempel>.log nach Start.
$newLog = ""
$runLog = Get-ChildItem -Path $logDir -Filter "godot*.log" -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -ne "godot.log" -and $_.LastWriteTime -ge $startedAt.AddSeconds(-5) } |
    Sort-Object LastWriteTime | Select-Object -Last 1
if ($runLog) { $newLog = Get-Content $runLog.FullName -Raw -Encoding utf8 }
$logBefore = 0
$errLines = ($newLog -split "`n") | Where-Object { $_ -match "ERROR|SCRIPT ERROR|Exception|WARNING" }
Write-Log ("Spiel-Log: {0} Fehler- oder Warnzeilen" -f @($errLines).Count)
$errLines | Select-Object -First 30 | ForEach-Object { Write-Log ("  " + $_) }

$results | Format-Table Schritt, BildGeaendert, Lebt, Erwartet -AutoSize | Out-String | Write-Log
$log | Set-Content -Encoding utf8 $logFile
