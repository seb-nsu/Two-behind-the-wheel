#!/usr/bin/env bash
# Taugen die Core-Tests etwas? Baut je Zeile aus tools/gegenprobe.txt einen absichtlichen Fehler ein und prüft, ob
# mindestens ein Test anschlägt. Gearbeitet wird nur in Kopien in einem Temp-Ordner, das Repo bleibt unberührt.
#
#   bash tools/gegenprobe.sh [name…]        # ohne Namen alle; GEGENPROBE_PARALLEL=4, GEGENPROBE_FILTER=<dotnet-Filter>
#
# Ausgabe je Fehler „gefunden: <Test>“ oder „NICHT gefunden“. Exit 1, wenn einer durchrutscht.
# Idee (Fehler einzeln einschalten, jeder muss einen Test umwerfen, der Lauf ohne Fehler muss grün sein) aus
# cranebeaker/coop-anything, tools/mutants, Commit 0d47b39 (MIT). Neu geschrieben: ohne Schalter im Spielcode.
set -uo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
filter=()
[ -n "${GEGENPROBE_FILTER:-}" ] && filter=(--filter "$GEGENPROBE_FILTER")

kopie() {  # kopie <ziel>: nur was die Core-Tests brauchen
  mkdir -p "$1/game/audio" "$1/tests" "$1/tools/funk"
  cp "$root/tools/funk/chefin_skript.csv" "$1/tools/funk/"
  cp -r "$root/core" "$1/core"
  cp -r "$root/tests/ZweiAmSteuer.Core.Tests" "$1/tests/"
  cp -r "$root/game/data" "$root/game/locale" "$1/game/"
  [ -d "$root/game/audio/voice" ] && cp -r "$root/game/audio/voice" "$1/game/audio/"
  rm -rf "$1/core/bin" "$1/core/obj" "$1"/tests/*/bin "$1"/tests/*/obj
}

eine() {  # eine <name> <datei> <richtig> <falsch>
  local name="$1" datei="$2" richtig="${3//@@/$'\n'}" falsch="${4//@@/$'\n'}" ziel="$work/$1" log="$work/$1.log" text
  kopie "$ziel"
  if [ -n "$datei" ]; then
    text="$(cat "$ziel/$datei"; printf x)"; text="${text%x}"
    local ohne="${text//"$richtig"/}"
    if [ $(( (${#text} - ${#ohne}) / ${#richtig} )) -ne 1 ]; then echo "ABBRUCH  $name: Stelle nicht genau einmal in $datei" ; return; fi
    printf '%s' "${text/"$richtig"/"$falsch"}" > "$ziel/$datei"
  fi
  dotnet test "$ziel/tests/ZweiAmSteuer.Core.Tests" -v q ${filter[@]+"${filter[@]}"} > "$log" 2>&1
  local rc=$?
  if grep -q "error CS" "$log"; then echo "ABBRUCH  $name: baut nicht ($(grep -m1 -o 'error CS.*' "$log" | cut -c1-120))"
  elif [ -z "$datei" ]; then [ $rc -eq 0 ] && echo "ok       ohne Fehler: alle Tests grün" || echo "ABBRUCH  schon ohne eingebauten Fehler schlägt ein Test fehl"
  elif [ $rc -ne 0 ] && grep -q "\[FAIL\]" "$log"; then
    echo "gefunden $name: $(grep -c "\[FAIL\]" "$log") Test(s), z. B. $(grep -m1 "\[FAIL\]" "$log" | sed 's/.*Tests\.//; s/ \[FAIL\].*//')"
  elif [ $rc -eq 0 ]; then echo "NICHT gefunden $name"
  else echo "ABBRUCH  $name: Testlauf ohne Ergebnis"; fi
  rm -rf "$ziel"
}

eine ohne-fehler "" "" "" > "$work/ergebnis" &
laufend=1
while IFS= read -r zeile || [ -n "$zeile" ]; do
  case "$zeile" in ''|'#'*) continue ;; esac
  name="${zeile%% ::: *}"; rest="${zeile#* ::: }"
  datei="${rest%% ::: *}"; rest="${rest#* ::: }"
  richtig="${rest%% ::: *}"; falsch="${rest#* ::: }"
  [ "$falsch" = "$rest" ] && falsch=""
  richtig="${richtig% :::}"
  if [ $# -gt 0 ] && [[ " $* " != *" $name "* ]]; then continue; fi
  if [ "$laufend" -ge "${GEGENPROBE_PARALLEL:-4}" ]; then wait -n; laufend=$((laufend - 1)); fi
  eine "$name" "$datei" "$richtig" "$falsch" >> "$work/ergebnis" &
  laufend=$((laufend + 1))
done < <(tr -d '\r' < "$root/tools/gegenprobe.txt")
wait
sort "$work/ergebnis"
if grep -qE "^(NICHT|ABBRUCH)" "$work/ergebnis"; then echo "GEGENPROBE FEHLER" >&2; exit 1; fi
echo "GEGENPROBE OK"
