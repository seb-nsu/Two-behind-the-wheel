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
# Tests: smoke, hof, hof-ramme, ende, ende-wrack, ende-kunde, ende-finalboss, menue, texte, musik, replay, camping, garten, hafen, vulkan, boss, schicht, tipps, einstieg, foto, demo, friendspass, vollversion, muell, traktor, limo, pizza, feuerwehr, fahrschule, gamepad, renn, zombiemeister, duell, duell-2v2, netz, netz-abbruch, netz-einstieg, netz-neustart, netz-neustart-host, netz-zm, netz-duell, netz-duell-2v2.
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
[ ${#tests[@]} -eq 0 ] && tests=(smoke hof hof-ramme ende ende-wrack ende-kunde ende-finalboss menue texte musik replay camping garten hafen vulkan boss schicht tipps einstieg foto demo friendspass vollversion muell traktor limo pizza feuerwehr fahrschule gamepad renn zombiemeister duell duell-2v2 netz netz-abbruch netz-einstieg netz-neustart netz-neustart-host netz-zm netz-duell netz-duell-2v2)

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
abstuerze=()

# Seit 06.12.2026 stürzt der Linux-Export in der CI gelegentlich gleich nach dem Start ab
# ("malloc_consolidate(): unaligned fastbin chunk detected", Core-Dump), bei wechselnden Tests (hof, netz-abbruch-Host).
# Lokal und im nächsten Lauf nicht nachzustellen. Ein Absturz ohne OK-Zeile bekommt deshalb genau einen zweiten Versuch;
# er bleibt als Warnung sichtbar (GitHub-Annotation und Zeile am Ende), damit er nicht untergeht.
abgestuerzt() {  # abgestuerzt <log…>: true, wenn einer der Logs einen Absturz zeigt
  grep -aqE "dumped core|malloc_consolidate|malloc\(\)|free\(\): |double free|corrupted|Segmentation fault|Aborted" "$@" 2>/dev/null
}
absturz_melden() {
  abstuerze+=("$1")
  echo "   Absturz beim Start, zweiter Versuch (Log des ersten: $2.absturz)"
  [ -n "${GITHUB_ACTIONS:-}" ] && echo "::warning title=Spieltest-Absturz::$1 ist abgestürzt und wurde wiederholt (Log $2.absturz)"
  return 0
}

# einzeln <name> <sekunden> <muster> <argumente…>: ein Prozess, OK-Zeile muss im Log stehen.
einzeln() {
  local name="$1" limit="$2" muster="$3"; shift 3
  local log="$logs/$name.log"
  echo ">> $name"
  # Zeitlimit: Ohne gebaute C#-Assembly läuft kein Skript und Godot beendet sich nie.
  timeout "$limit" "${run[@]}" -- "$@" > "$log" 2>&1
  if ! grep -aq "$muster" "$log" && abgestuerzt "$log"; then
    mv "$log" "$log.absturz"; absturz_melden "$name" "$log"
    timeout "$limit" "${run[@]}" -- "$@" > "$log" 2>&1
  fi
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

# netz_zm <name> <port>: Zombiemeister online, Host fährt Runde 1, Gast Runde 2 (Seitentausch über Neustart).
netz_zm() {
  local name="$1" port="$2"
  local host="$logs/$name-host.log" gast="$logs/$name-gast.log"
  echo ">> $name"
  timeout 150 "${run[@]}" -- --zm-netz-host --zombiemeister --host --port="$port" --net-latency=80 > "$host" 2>&1 &
  local pid=$!
  sleep 2
  timeout 150 "${run[@]}" -- --zm-netz-gast --join=127.0.0.1 --port="$port" --net-latency=80 > "$gast" 2>&1
  wait "$pid"
  grep -a "NET-ZM" "$host" "$gast"
  grep -aq "NET-ZM OK \[Host\]" "$host" && grep -aq "NET-ZM OK \[Gast\]" "$gast" || fehler+=("$name")
}

# netz_duell <name> <port> <extra…>: Duell online, Host Team Rosa, Gast Team Blau, je ein Bot am Steuer.
# Zusätze gehen an beide (--zwei-gegen-zwei): Der Host wählt das Format, der Gast prüft, ob es im Welcome ankommt.
netz_duell() {
  local name="$1" port="$2"; shift 2
  local host="$logs/$name-host.log" gast="$logs/$name-gast.log"
  echo ">> $name"
  timeout 120 "${run[@]}" -- --duell-netz-host --port="$port" --net-latency=80 "$@" > "$host" 2>&1 &
  local pid=$!
  sleep 2
  timeout 120 "${run[@]}" -- --duell-netz-gast --join=127.0.0.1 --port="$port" --net-latency=80 "$@" > "$gast" 2>&1
  wait "$pid"
  grep -a "DUELL-NETZ" "$host" "$gast"
  grep -aq "DUELL-NETZ OK \[Host\]" "$host" && grep -aq "DUELL-NETZ OK \[Gast\]" "$gast" || fehler+=("$name")
}

# netz <name> <port> <extra…>: Host und Gast als zwei Prozesse über ENet mit 100 ms simulierter Latenz.
netz() {
  local name="$1" port="$2"; shift 2
  local host="$logs/$name-host.log" gast="$logs/$name-gast.log" muster_host="NET-SMOKE OK \[Host\]" muster_gast="NET-SMOKE OK \[Gast\]"
  echo ">> $name"
  if [[ " $* " == *" --net-drop="* ]]; then muster_host+=".*wiederverbunden=1"; muster_gast+=".*wiederverbunden=1"; fi
  local versuch
  for versuch in 1 2; do
    timeout 150 "${run[@]}" -- --net-smoke-host --host --port="$port" --net-latency=100 "$@" > "$host" 2>&1 &
    local pid=$!
    sleep 2
    timeout 150 "${run[@]}" -- --net-smoke-guest --join=127.0.0.1 --port="$port" --net-latency=100 "$@" > "$gast" 2>&1
    wait "$pid"
    if [ "$versuch" = 1 ] && ! { grep -aq "$muster_host" "$host" && grep -aq "$muster_gast" "$gast"; } && abgestuerzt "$host" "$gast"; then
      mv "$host" "$host.absturz"; mv "$gast" "$gast.absturz"; absturz_melden "$name" "$host"
      continue
    fi
    break
  done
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
    ende-finalboss) einzeln ende-finalboss 120 "ENDE-TEST OK" --ende-test --ende-kunde --testtasten --biom=vulkan ;;
    menue)        einzeln menue 120 "MENUE-TEST OK" --menue-test ;;
    texte)        einzeln texte 120 "TEXTE-TEST OK" --texte-test ;;
    musik)        einzeln musik 120 "MUSIK-TEST OK" --musik-test ;;
    replay)       einzeln replay 180 "REPLAY-TEST OK" --replay-test ;;
    camping)      einzeln camping 120 "CAMPING-TEST OK" --camping-test --biom=camping ;;
    garten)       einzeln garten 120 "GARTEN-TEST OK" --garten-test --biom=garten ;;
    hafen)        einzeln hafen 120 "HAFEN-TEST OK" --hafen-test --biom=hafen ;;
    vulkan)       einzeln vulkan 120 "VULKAN-TEST OK" --vulkan-test --biom=vulkan ;;
    boss)         einzeln boss 120 "BOSS-TEST OK" --boss-test ;;
    # Nicht in der Standardliste: gibt eine Liste zum Ansehen aus, kein Urteil (docs/KOOP-TESTS.md).
    bewegung)     einzeln bewegung 150 "BEWEGUNG-TEST OK" --bewegung-test; grep -aE "^BEWEGUNG \[|^  .* · " "$logs/bewegung.log" ;;
    schicht)      einzeln schicht 120 "SCHICHT-TEST OK" --schicht-test --schicht=5 ;;
    tipps)        einzeln tipps 150 "TIPPS-TEST OK" --tipps-test ;;
    einstieg)     einzeln einstieg 120 "EINSTIEG-TEST OK" --einstieg-test --einstieg=1 ;;
    foto)         einzeln foto 120 "FOTO-TEST OK" --foto-test ;;
    demo)         einzeln demo 120 "VARIANTEN-TEST OK" --varianten-test --variante=demo --biom=vulkan --wagen=muell ;;
    friendspass)  einzeln friendspass 120 "VARIANTEN-TEST OK" --varianten-test --variante=friendspass ;;
    vollversion)  einzeln vollversion 120 "VARIANTEN-TEST OK" --varianten-test ;;
    muell)        einzeln muell 120 "MUELL-TEST OK" --muell-test --wagen=muell ;;
    traktor)      einzeln traktor 120 "TRAKTOR-TEST OK" --traktor-test --wagen=traktor ;;
    limo)         einzeln limo 120 "LIMO-TEST OK" --limo-test --wagen=limo ;;
    pizza)        einzeln pizza 120 "PIZZA-TEST OK" --pizza-test --wagen=pizza ;;
    feuerwehr)    einzeln feuerwehr 120 "FEUERWEHR-TEST OK" --feuerwehr-test --wagen=feuerwehr ;;
    fahrschule)   einzeln fahrschule 120 "FAHRSCHULE-TEST OK" --fahrschule-test --wagen=fahrschule ;;
    gamepad)      einzeln gamepad 120 "GAMEPAD-TEST OK" --gamepad-test ;;
    renn)         einzeln renn 240 "RENN-TEST OK" --renn-test --texte ;;
    zombiemeister) einzeln zombiemeister 120 "ZOMBIEMEISTER-TEST OK" --zombiemeister-test ;;
    duell)        einzeln duell 240 "DUELL-TEST OK" --duell-test --texte ;;
    duell-2v2)    einzeln duell-2v2 180 "DUELL-TEST OK" --duell-test --zwei-gegen-zwei --wagen=limo --wagen-b=fahrschule ;;
    netz)         netz netz 24690 ;;
    netz-abbruch) netz netz-abbruch 24691 --net-drop=300 ;;
    netz-einstieg) netz netz-einstieg 24695 --einstieg=1 ;;
    # Neustart in den ersten 10 s, einmal durch den Gast, einmal durch den Host (docs/KOOP-TESTS.md, Fehler 1).
    netz-neustart) netz netz-neustart 24696 --net-neustart=300 ;;
    netz-neustart-host) netz netz-neustart-host 24697 --net-neustart=300 --net-neustart-host ;;
    netz-zm)      netz_zm netz-zm 24692 ;;
    netz-duell)   netz_duell netz-duell 24693 ;;
    netz-duell-2v2) netz_duell netz-duell-2v2 24694 --zwei-gegen-zwei ;;
    *) echo "Unbekannter Test: $t" >&2; fehler+=("$t") ;;
  esac
done

[ ${#abstuerze[@]} -gt 0 ] && echo "SPIELTESTS ABSTURZ (wiederholt): ${abstuerze[*]}" >&2
if [ ${#fehler[@]} -gt 0 ]; then
  echo "SPIELTESTS FEHLER: ${fehler[*]} (Logs in $logs/)" >&2
  exit 1
fi
echo "SPIELTESTS OK: ${tests[*]}"
