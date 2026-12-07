#!/usr/bin/env bash
# Headless-Spieltests (Review-Paket C-06): die Testskripte aus game/src/Testing/ der Reihe nach, jeweils mit
# Zeitlimit und Prüfung der OK-Zeile. Läuft gegen den Editor (godot --path game) oder gegen einen exportierten Build.
# Gegenstück für Windows: tools/spieltests.ps1. Die CI ruft dieses Skript für beide Fälle auf.
#
#   bash tools/spieltests.sh                                        # alle Tests mit Godot und game/
#   bash tools/spieltests.sh smoke menue                            # nur einzelne Tests
#   bash tools/spieltests.sh --exe build/linux/ZweiAmSteuer.x86_64  # gegen den exportierten Build
#   bash tools/spieltests.sh --exe build/linux/ZweiAmSteuer.x86_64 smoke
#
# Tests: smoke, hof, hof-ramme, ende, ende-wrack, ende-kunde, menue, musik, camping, muell, gamepad, renn, netz, netz-abbruch.
# Godot findet tools/godot-finden.sh (GODOT_BIN, GODOT wie in der CI, sonst "godot" im PATH). Logs landen in $SPIELTEST_LOGS (Standard spieltest-logs/).
# Voraussetzung mit Editor: einmal "godot --headless --path game --import" und "dotnet build game/ZweiAmSteuer.sln".
# Ein Build mit Testskripte=false enthält die Skripte nicht; dort schlägt jeder Test fehl.
set -uo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

exe=""
tests=()
while [ $# -gt 0 ]; do
  case "$1" in
    --exe) exe="$2"; shift 2 ;;
    --exe=*) exe="${1#--exe=}"; shift ;;
    -h|--help) sed -n '2,15p' "${BASH_SOURCE[0]}"; exit 0 ;;
    *) tests+=("$1"); shift ;;
  esac
done
[ ${#tests[@]} -eq 0 ] && tests=(smoke hof hof-ramme ende ende-wrack ende-kunde menue musik camping muell gamepad renn netz netz-abbruch)

if [ -n "$exe" ]; then
  [ -x "$exe" ] || { echo "Build nicht gefunden oder nicht ausführbar: $exe" >&2; exit 1; }
  run=("$exe" --headless)
else
  source "$root/tools/godot-finden.sh"
  GODOT_BIN="$(godot_finden)" || exit 1
  run=("$GODOT_BIN" --headless --path "$root/game")
fi

logs="${SPIELTEST_LOGS:-spieltest-logs}"
mkdir -p "$logs"
fehler=()

# einzeln <name> <sekunden> <muster> <argumente…>: ein Prozess, OK-Zeile muss im Log stehen.
einzeln() {
  local name="$1" limit="$2" muster="$3"; shift 3
  local log="$logs/$name.log"
  echo ">> $name"
  # Zeitlimit: Ohne gebaute C#-Assembly läuft kein Skript und Godot beendet sich nie.
  timeout "$limit" "${run[@]}" -- "$@" > "$log" 2>&1
  if grep -aq "$muster" "$log"; then
    grep -a "$muster" "$log" | tail -1
    # Das godot-ai-Addon streicht seinen Autoload beim Export selbst (Codex-Prüfung T1). Fehlt das, steht es hier.
    if [ -n "$exe" ] && grep -aq "Failed to instantiate an autoload" "$log"; then
      echo "   Autoload im Export kaputt"; fehler+=("$name")
    fi
  else
    tail -20 "$log"; fehler+=("$name")
  fi
}

# netz <name> <port> <extra…>: Host und Gast als zwei Prozesse über ENet mit 100 ms simulierter Latenz.
netz() {
  local name="$1" port="$2"; shift 2
  local host="$logs/$name-host.log" gast="$logs/$name-gast.log" muster_host="NET-SMOKE OK \[Host\]" muster_gast="NET-SMOKE OK \[Gast\]"
  echo ">> $name"
  timeout 150 "${run[@]}" -- --net-smoke-host --host --port="$port" --net-latency=100 "$@" > "$host" 2>&1 &
  local pid=$!
  sleep 2
  timeout 150 "${run[@]}" -- --net-smoke-guest --join=127.0.0.1 --port="$port" --net-latency=100 "$@" > "$gast" 2>&1
  wait "$pid"
  if [[ " $* " == *" --net-drop="* ]]; then muster_host+=".*wiederverbunden=1"; muster_gast+=".*wiederverbunden=1"; fi
  grep -a "NET-SMOKE" "$host" "$gast"
  grep -aq "$muster_host" "$host" && grep -aq "$muster_gast" "$gast" || fehler+=("$name")
}

for t in "${tests[@]}"; do
  case "$t" in
    smoke)        einzeln smoke 300 "SMOKE-TEST OK" --smoke-test ;;
    hof)          einzeln hof 120 "HOF-TEST OK" --hof-test ;;
    hof-ramme)    einzeln hof-ramme 120 "HOF-TEST OK" --hof-test --hof-ramme ;;
    ende)         einzeln ende 120 "ENDE-TEST OK" --ende-test --testtasten ;;
    ende-wrack)   einzeln ende-wrack 120 "ENDE-TEST OK" --ende-test --ende-wrack --testtasten ;;
    ende-kunde)   einzeln ende-kunde 120 "ENDE-TEST OK" --ende-test --ende-kunde --testtasten ;;
    menue)        einzeln menue 120 "MENUE-TEST OK" --menue-test ;;
    musik)        einzeln musik 120 "MUSIK-TEST OK" --musik-test ;;
    camping)      einzeln camping 120 "CAMPING-TEST OK" --camping-test --biom=camping ;;
    muell)        einzeln muell 120 "MUELL-TEST OK" --muell-test --wagen=muell ;;
    gamepad)      einzeln gamepad 120 "GAMEPAD-TEST OK" --gamepad-test ;;
    renn)         einzeln renn 180 "RENN-TEST OK" --renn-test ;;
    netz)         netz netz 24690 ;;
    netz-abbruch) netz netz-abbruch 24691 --net-drop=300 ;;
    *) echo "Unbekannter Test: $t" >&2; fehler+=("$t") ;;
  esac
done

if [ ${#fehler[@]} -gt 0 ]; then
  echo "SPIELTESTS FEHLER: ${fehler[*]} (Logs in $logs/)" >&2
  exit 1
fi
echo "SPIELTESTS OK: ${tests[*]}"
