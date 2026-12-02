# Zwei am Steuer – Ausgearbeitetes Gameplay- & Technik-Konzept (Handoff für Claude)

> **Kontext & Ziel:** Dieses Dokument fasst alle verfeinerten Gameplay-Mechaniken, behobenen Design-Lücken, das Kamera-Rig, die technische Gesamtarchitektur (Godot 4.3+ C#, Steamworks P2P), die automatisierte Solo-Pipeline (Claude Code, Blockbench MCP, Aseprite CLI) sowie den 3-Wochen-Prototypenplan zusammen. Es dient als direkte Arbeitsgrundlage für Claude Code.

---

## 1. Kern-Optimierungen am Spielprinzip

Um zu verhindern, dass aus lustigem Koop-Chaos im Spielverlauf Frust oder Motion Sickness entsteht, wurden sechs strukturelle Verbesserungen am Grundkonzept vorgenommen:

1. **Kompromiss-Karten von „Steuerungs-Sabotage“ auf „Taktische Gier“ umbauen:** Nachteile, die aktiv die Steuerung ruinieren (wackelndes Zielen, träge Lenkung, blockierte Kamera), werden gestrichen. Stattdessen erzeugen Kompromiss-Karten hohe Machtspitzen gegen **taktische Risiken** (z. B. höherer Treibstoffverbrauch, mehr erlittener Rammschaden, entflammbare Ölspuren) oder belohnen aktives Zusammenspiel durch **Duo-Synergien**.
2. **Fahrerwechsel als aktiver „Dachsprung-Dodge“ statt 2-Sekunden-Todesfalle:** Ein freiwilliger Rollentausch legt das Fahrzeug nicht mehr 2 Sekunden lahm, sondern löst einen **0,8 Sekunden langen Fassrollen-Sprung mit Unverwundbarkeits-Frames und Landungs-Schockwelle** aus. Der automatische 4-Minuten-Wechsel (Boxenstopp-Zone) bestraft das Ignorieren nicht mehr durch schwankende Lenkung, sondern funktioniert als **Gier-Mechanik** (Anfahren bringt Heilung, Treibstoff und Gratis-Upgrade; Ignorieren spawnt einen zusätzlichen Elite-Gegner).
3. **Magnet-Greifhaken als aktive Sekundärfunktion des Schützen:** Statt XP-Drops manuell einzusammeln (übernimmt das Fahrzeug), erhält der Schütze einen **Magnet-Greifhaken**, um Fässer, Kanister und Gegner physisch in die Fahrbahn zu ziehen, an die Stoßstange zu heften oder das Fahrzeug um Poller herumzuschleudern.
4. **3× 4-Minuten-Lieferetappen statt ziellosem Überleben:** Ein 15-Minuten-Run gliedert sich in drei Etappen mit konkreten Kunden-Wegpunkten („Drive-Thru-Zonen“, 20 Sekunden halten für Trinkgeld, Reparatur und Treibstoff-Refill), gefolgt vom Final-Sprint.
5. **Zerstörbare Umgebung statt Physik-Stolperfallen:** Hecken, Zäune und Strandkörbe sind zerstörbar und bremsen das Fahrzeug kaum; Kartenränder nutzen Katapult-Rampen statt Sackgassen.
6. **Fokus-Scope & Koop-Zugänglichkeit:** Der aufwendige KI-Begleiter im Solo-Modus wird gestrichen (es bleibt die leicht umsetzbare *Solo-Doppelsteuerung* / Twin-Stick-Modus). Für Version 1.0 liegt der Fokus auf **3 stark unterschiedlichen Biomen und 4 radikalen Fahrzeugen** (weitere folgen als kostenlose Post-Launch-Updates). Zusätzlich zu Steam Remote Play Together wird ein kostenloser **„Friend’s Pass“** (Demo-Client mit Lobby-Join-Funktion) angeboten, damit der zweite Spieler nativ ohne Video-Stream-Lag mitspielen kann.

---

## 2. Ausgearbeitete Gameplay-Mechaniken im Detail

### 2.1 Bewegung, Drift & Der „Dachsprung-Dodge“

* **Arcade-Drift & Boost-Aufladung:** Hohe Bodenhaftung ohne Simulations-Rutschen. Hält der Fahrer die Drift-Taste beim Lenken, bricht das Heck kontrolliert aus, verbreitert die physische Ramm-Hitbox und schleudert Gegner weg. Nach 1,5 Sekunden Driften zündet beim Loslassen ein **2-sekündiger Turbo-Schub** (immun gegen Verlangsamung).
* **Dachsprung-Dodge (Freiwilliger Rollentausch):**
  * *Auslösung:* Drückt ein Spieler die Tausch-Taste, erscheint für 1,5 Sekunden ein Signal-Icon über dem Fahrzeug; bestätigt der Partner (oder im Couch-Koop direkt), springen beide Figuren über das Dach und tauschen die Plätze.
  * *Effekt:* **0,8 Sekunden Fassrollen-Sprung** in Lenkrichtung (+35 % Tempo, **0,6 Sekunden Unverwundbarkeits-Frames**). Beim Aufsetzen löst das Fahrzeug eine Druckwelle (Radius: 5 Meter) aus, die Kleingegner wegsprengt und feindliche Projektile löscht. Abklingzeit: 12 Sekunden.
* **Boxenstopp-Zonen (alle 4 Minuten):** Durchfahren der blinkenden Zone tauscht die Rollen automatisch und gewährt +25 % Reparatur, +50 % Treibstoff und eine Gratis-Upgrade-Kiste. Ignorieren behält die aktuellen Rollen bei, spawnt aber einen Elite-Gegner („Ordnungsamt-Inspektor“).

### 2.2 Sekundärfunktion des Schützen: Magnet-Greifhaken

Liegt auf der rechten Maustaste bzw. dem linken Gamepad-Trigger (Reichweite: 18 Meter, großzügiger Soft-Lock auf interagierbare Objekte):

* **Objekt-Schleuder & Stoßstangen-Bombe:** Greift explosive Fässer, Treibstoffkanister oder Requisiten. Sofortiges Loslassen schleudert das Objekt wie eine Abrissbirne in Gegnerhorden. Gedrückthalten magnetisiert das Objekt vorne an die Stoßstange – beim nächsten Ramm-Treffer detoniert es mit **doppeltem Flächenschaden** ohne Selbstschaden.
* **Panzerbrecher & Abschüttler:** Reißt gepanzerten Gegnern (z. B. *Strandkrabben*) den Panzer ab oder dreht sie um 180° für Ramm-Treffer. Reißt *Klammer-Kraken* vom Fahrzeug ab und schleudert sie weg.
* **Anker-Schwung (Koop-Physik):** Greift der Schütze unbewegliche Ankerpunkte (Laternenpfähle, Felsen, Hafenpoller), während der Fahrer einlenkt, schwingt das Auto in einer engen 180°-Kurve um den Anker herum und fegt mit dem Heck durch Gegnermassen.
* **XP-Staubsauger:** Kurzes Antippen ohne Zielobjekt saugt alle XP-Drops in einem 12-Meter-Kegel an.

### 2.3 Karten-, Upgrade- & Sonderkarten-System

Bei jedem gemeinsamen Level-Up verlangsamt sich das Spiel für **6 Sekunden um 90 % (Bullet-Time mit Countdown)** und zeigt drei Karten an.

* **Patt-Lösung („Veto- & Kapitäns-Token“):** Stimmen beide Spieler für dieselbe Karte, rastet sie sofort ein und gewährt +10 % Bonus-XP (*„Teamgeist!“*). Herrscht nach 6 Sekunden Uneinigkeit, entscheidet das **Kapitäns-Token** (dieser Spieler bekommt seinen Wunsch, das Token wechselt danach sofort zum Partner). Jeder Spieler besitzt zudem 1× pro Run ein **Veto**, um eine unpassende Karte aus der Auswahl zu streichen.

| Karten-Typ & Farbe | Mechanik & Design-Regel | Konkrete Beispiele |
| :--- | :--- | :--- |
| **1. Standard-Module** *(Weiß / Blau)* | Klassischer *Bullet-Heaven*-Ausbau. Bis zu 6 Waffen (Dach, Seiten, Front, Heck), je 5 Stufen. Auf Stufe 5 + passendes Passiv-Modul folgt die **Waffen-Evolution**. | • **Waffelrad + Turbo** = *Flammenwaffel* (zieht Feuerspur)<br>• **Softeis-Werfer + Kühlbox** = *Hirnfrost-Kanone* (friert Gegner ein, Zersplittern beim Rammen) |
| **2. Kompromiss-Karten** *(Gelb / Schwarz)* | Hohe Machtspitzen mit **taktischem Risiko** statt künstlicher Steuerungs-Sabotage. Beide Spieler müssen per Tastendruck zustimmen. | • **Frittenfett-Einspritzung:** Fahrer erhält +35 % Tempo & Drift-Boost, zieht aber eine brennbare Ölspur (+50 % Feuerschaden für Schütze, längerer Bremsweg).<br>• **Offenes Verdeck:** Schütze erhält +50 % Krit-Chance & 360°-Sicht, Fahrzeug nimmt aber +25 % Kollisionsschaden.<br>• **Überladener Kondensator:** Sonderwaffe lädt doppelt so schnell, verbraucht aber 4 % Treibstoff pro Schuss. |
| **3. Duo-Synergie-Karten** *(Grün)* | Belohnen direktes Zusammenspiel zwischen Fahrer und Schütze. | • **Drift-Scharfschütze:** +100 % Krit-Schaden für den Schützen, solange der Fahrer aktiv driftet.<br>• **Rammbock-Nachlader:** Alle 12 überfahrenen Gegner setzen den Cooldown der Sonderwaffe zurück.<br>• **Greifhaken-Katapult:** Mit dem Greifhaken herangezogene Objekte explodieren mit doppeltem Radius. |
| **4. Chaotische Sonderkarten** *(Gold / Lila – ~10 % Chance)* | Einmalig zündbare **Notfall-Trumpfkarten**. Landen im Spezial-Slot und zünden, wenn **beide Spieler gleichzeitig** Hupe/Ultimate drücken. | • **Die Heilige Handgranate von Speedy Späti:** 3s Engelschor (*„Halleluja!“*), Unverwundbarkeit und eine Softeis-Detonation verwandelt alle sichtbaren Gegner in XP-Eis am Stiel.<br>• **Finanzamt-Luftschlag:** Riesiger Kassenbon-Stempel trifft den stärksten Boss und lässt *Trinkgeld* regnen.<br>• **Zuckerschock-Overdrive:** 10s unendlich Treibstoff, +80 % Feuerrate & doppeltes Tempo, danach 3s „Fresskoma“ (langsames Rollen, heilende Donuts spawnen).<br>• **Geister-Abschleppwagen:** Verhindert einmalig 0 HP; zieht das Wrack 5s mit Mach 2 durch die Horde und repariert 40 % HP. |

### 2.4 Drops, Ressourcen-Ökonomie & Treibstoff-Notfallsystem

* **XP-Eiswürfel & Münzen:** Blau (1 XP), Grün (5 XP), Gold (25 XP). Werden durch das Fahrzeug eingesammelt oder per Greifhaken angesaugt.
* **Benzinkanister (Treibstoff):** Droppen von Elite-Gegnern und spawnen am Straßenrand (+30 % Tank). Bei 0 % fährt das Auto im „Reserve-Stottern“ (50 % Tempo, kein Drift-Boost). *Gummiband-Schutz:* Unter 15 % Tank verdreifacht sich die Drop-Chance kleiner Reserve-Kanister (+10 %), der Schütze kann Wracks/Elites per Greifhaken anzapfen (+15 % Tank), und jede 4-Minuten-Lieferung füllt den Tank auf 100 %.
* **Trinkgeld-Scheine (Meta-Währung):** Droppen bei Lieferungen, zerstörten Kassen und *Chefin-Zusatzaufträgen*.
* **Schraubenschlüssel & Bimmel-Mega-Magnet:** +20 % HP-Reparatur bzw. 5s kartenweiter XP-Sog.

### 2.5 Status- & Elementar-Kombos

* **Ölig / Rutschig** (Sonnencreme, Frittenfett) + **Feuer** (Flammenwaffel, Magma) = **Fettbrand-Explosion** (massiver Flächenschaden).
* **Eingefroren** (Hirnfrost-Kanone) + **Ramm-Treffer** (Fahrer) = **Zersplittern** (Sofort-Kill bei Standardgegnern, Eissplitter verletzen Umstehende).
* **Betäubt** (Stinkwolke, Lautsprecher) + **Greifhaken-Wurf** = **Doppelter Aufprallschaden**.

### 2.6 Umgebungsphysik, Arenagrenzen & Biom-Gegenstände (Welt 1–5)

* **3-Stufen-Kollision:** (1) *Leicht zerstörbar* (Zäune, Schirme, Mülleimer – zersplittern ohne Tempo-Verlust), (2) *Mittlere Hindernisse* (Buden, Hecken – beim Driften/Turbo ohne Widerstand durchbrochen), (3) *Schwere Ankerpunkte* (Poller, Felsen – sauberes Abgleiten + Greifhaken-Anker).
* **Arenagrenzen:** Mittelgroße Arenen (`350 × 350 m`) ohne Sackgassen; Außenkanten besitzen **Katapult-Rampen**, die das Auto mit Turbo-Schub zurück Richtung Zentrum schleudern.

| Welt / Biom | Biom-Physik & Besonderheit | Interaktive Umgebungsgegenstände (Fahrer & Schütze) |
| :--- | :--- | :--- |
| **1. Strandpromenade** | Weite Sandflächen (leichtes Driften), flaches Wasser verlangsamt leicht. | • **Sonnenschirme:** Katapultieren beim Rammen als Speere durch Gegnerreihen.<br>• **Sonnencreme-Fässer:** Rutschige Spur (Auto schneller, Gegner rutschen).<br>• **Riesen-Sandburgen:** Zerstörbare Trinkgeld-Schatztruhen.<br>• **Gepanzerte Strandkrabben:** Per Greifhaken umdrehen oder entpanzern. |
| **2. Campingplatz** | Enge Gassen zwischen Parzellen, zerstörbare Zäune und Markisen. | • **Propangas-Flaschen:** Kettenreaktions-Bomben für Greifhaken-Würfe.<br>• **Dixi-Klos:** Umfahren erzeugt giftgrüne Stinkwolke (betäubt Gegner).<br>• **Ausgebrannte Wohnwagen:** Massive Greifhaken-Anker für 180°-Drifts. |
| **3. Kleingartenkolonie** | Zerstörbare Hecken-Labyrinthe (eigene Abkürzungen durchbrechen). | • **Gartenzwerg-Statuen:** Explodieren beim Überfahren in Keramik-Splitter.<br>• **Düngemittel-Säcke:** Ätzende Wolke schmilzt Gegner-Panzerung.<br>• **Rasensprenger & Hydranten:** Wasserfontänen holen *Mutanten-Möwen* vom Himmel. |
| **4. Seebrücke & Hafen** | Schmale Holzstege; Absturz ins Wasser kostet 15 % HP (Rettungsring-Reset). | • **Hafenpoller:** Greifhaken-Anker zum Herumreißen vor der Kaimauer.<br>• **Fischfässer:** Locken Möwenschwärme auf den Boden zum Überfahren.<br>• **Ladekran-Haken:** Schütze zieht Container auf Bosse herab. |
| **5. Vulkan-Freizeitpark** | Lava-Bäche (ziehen HP ab, entzünden Stoßstange), Achterbahn-Abkürzungen. | • **Magma-Fässer:** Überfahren macht Frontstoßstange für 8s zum Feuer-Rammbock.<br>• **Achterbahn-Booster-Pads:** Katapultieren das Auto auf erhöhte Schienen.<br>• **Riesen-Maskottchen-Piñatas:** Droppen garantiert eine *Chaotische Sonderkarte*. |

### 2.7 Diegetisches Onboarding (0:00–0:30)

Jeder Run startet im Innenhof von *Speedy Späti*: Zum Öffnen des Ausfahrtstors driftet der Fahrer durch eine Pappkarton-Barriere, der Schütze schleudert ein Fass per Greifhaken auf den Tor-Schalter und beide drücken gemeinsam die Hupe. Kein Text-Tutorial.

---

## 3. Kamera-Setup & Koop-Rig (Godot 4 C#)

* **Kamera-Entscheidung:** Perspektiv-Kamera (`FOV = 45°`, `Y = 0°` Drehung für intuitive Stick-Achsen auf 16:9-Screens) mit **Live-Toggle (`F1`)** zwischen **`-52°` (3/4-Ansicht)** für maximale 3D-Plastizität und **`-70°` (Steep Top-Down)** für minimale Parallaxe beim Greifhaken-Zielen.
* **Ziel-Ebene:** Maus-Raycasts schneiden eine horizontale mathematische Ebene auf Turmhöhe (`Y = 1.0m`), sodass Schüsse unabhängig vom Kamerawinkel parallel zum Boden fliegen.

```csharp
using Godot;

public partial class KoopCameraRig : Node3D
{
    [ExportGroup("Targets")]
    [Export] public Node3D VehicleTarget { get; set; }
    [Export] public Camera3D Camera { get; set; }

    [ExportGroup("Angle Presets")]
    [Export] public float Angle34Deg = -52.0f;
    [Export] public float Distance34 = 22.0f;
    [Export] public float AngleSteepDeg = -70.0f;
    [Export] public float DistanceSteep = 25.5f;

    [ExportGroup("Coop Framing & Zoom")]
    [Export] public float FollowLerpSpeed = 8.0f;
    [Export] public float LookAheadDriver = 2.5f;
    [Export] public float LookAheadGunner = 1.5f;
    [Export] public float MaxSpeedZoomOut = 5.0f;

    private bool _useSteepAngle = false;
    private float _currentPitchDeg;
    private float _currentDistance;
    private Vector3 _gunnerAimDirXZ = Vector3.Zero;
    private readonly Plane _aimPlane = new Plane(Vector3.Up, 1.0f);

    public override void _Ready()
    {
        _currentPitchDeg = Angle34Deg;
        _currentDistance = Distance34;
        Camera.Projection = Camera3D.ProjectionType.Perspective;
        Camera.Fov = 45.0f;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.F1)
            _useSteepAngle = !_useSteepAngle;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (VehicleTarget == null || Camera == null) return;
        float dt = (float)delta;

        float targetPitch = _useSteepAngle ? AngleSteepDeg : Angle34Deg;
        float targetBaseDist = _useSteepAngle ? DistanceSteep : Distance34;

        float speedFactor = 0.0f;
        if (VehicleTarget is RigidBody3D rb)
            speedFactor = Mathf.Clamp(rb.LinearVelocity.Length() / 25.0f, 0.0f, 1.0f);

        _currentPitchDeg = Mathf.Lerp(_currentPitchDeg, targetPitch, dt * 6.0f);
        _currentDistance = Mathf.Lerp(_currentDistance, targetBaseDist + (speedFactor * MaxSpeedZoomOut), dt * 4.0f);

        Vector3 forwardXZ = -VehicleTarget.GlobalTransform.Basis.Z;
        forwardXZ.Y = 0;
        forwardXZ = forwardXZ.Normalized();

        Vector3 desiredFocus = VehicleTarget.GlobalPosition
                               + (forwardXZ * LookAheadDriver)
                               + (_gunnerAimDirXZ * LookAheadGunner);

        GlobalPosition = GlobalPosition.Lerp(desiredFocus, dt * FollowLerpSpeed);
        RotationDegrees = new Vector3(_currentPitchDeg, 0.0f, 0.0f);
        Camera.Position = new Vector3(0.0f, 0.0f, _currentDistance);
    }

    public Vector3 UpdateAndGetGunnerAimWorld(Vector2 screenMousePos, Vector2 gamepadRightStick)
    {
        Vector3 targetWorld = VehicleTarget.GlobalPosition;
        if (gamepadRightStick.LengthSquared() > 0.04f)
        {
            _gunnerAimDirXZ = new Vector3(gamepadRightStick.X, 0.0f, gamepadRightStick.Y).Normalized();
            targetWorld = VehicleTarget.GlobalPosition + (_gunnerAimDirXZ * 10.0f);
        }
        else
        {
            Vector3 rayOrigin = Camera.ProjectRayOrigin(screenMousePos);
            Vector3 rayDir = Camera.ProjectRayNormal(screenMousePos);
            Vector3? hit = _aimPlane.IntersectsRay(rayOrigin, rayDir);
            if (hit.HasValue)
            {
                targetWorld = hit.Value;
                Vector3 delta = targetWorld - VehicleTarget.GlobalPosition;
                delta.Y = 0;
                _gunnerAimDirXZ = delta.LengthSquared() > 0.1f ? delta.Normalized() : Vector3.Zero;
            }
        }
        return targetWorld;
    }
}
```

---

## 4. Technische Architektur für das vollständige Produkt

### 4.1 Engine, Rendering & Performance-Budget (60 FPS Steam Deck)

* **Engine & Sprache:** **Godot 4.3+ mit C# (.NET 8)**; strikter **Fixed Timestep bei 60 Hz** (`dt = 0.01667s`) für Physik, Trefferabfragen und Netcode-Ticks.
* **PS1-Render-Pipeline:** Interne Auflösung `960 × 540` (16:9, Nearest-Upscaling), abschaltbarer Vertex-Snapping-/Affine-Texture-Shader, Dither-Transparenz-Shader für verdeckende Objekte, max. `25.000` Dreiecke pro Frame.
* **Massen-Gegner-Tech (DOD):** **Keine `RigidBody3D`-Nodes für Gegner!** Gegner werden als C#-Structs in einem flachen Array verwaltet, über ein **2D Spatial Hash Grid** (XZ-Ebene, `4m × 4m` Zellen) auf Kollisionen geprüft und per `MultiMeshInstance3D` (GPU-Instancing) gerendert.
* **Entity-Limits:** Max. `400` aktive Gegner, max. `600` gepoolte Projektile (0 GC-Spikes), max. `80` dynamische Umgebungs-Props.

### 4.2 Netzwerk- & Koop-Architektur (Peer-to-Peer)

* **Transport-Layer:** `Steamworks SDK (Steam Networking Sockets / SDR)` über Valves Relay-Netzwerk (keine eigenen Server, keine laufenden Kosten).
* **Host-Autoritatives Modell & Rollen-Entkopplung:** Der Host berechnet Physik und Simulation. Clients senden neutrale `PlayerInputPacket`s (`StickLeft`, `AimWorldXZ`, `ButtonsBitmask`). Der Host mappt `Peer_1` und `Peer_2` dynamisch auf `DriverSlot` oder `GunnerSlot` (entscheidend für den *Dachsprung-Dodge*).
* **Anti-Lag & Reconnect:** Client-Side Prediction der Fahrzeugbewegung beim Gast (`30 Hz` State-Snapshots vom Host) + `150 ms` Server-Rewind-Toleranz für Greifhaken und Schüsse. Kompletter Run-State passt in `< 15 KB` für nahtloses Reconnect. Support für Couch-Koop, Online-Koop, Steam Remote Play Together und einen kostenlosen **Friend’s Pass** (Demo-Client).

### 4.3 Modulare System-Architektur & Telemetrie

* **Unified Stat System:** `ModifiableStat` (`BaseValue`, `FlatBonus`, `PercentAdditive`, `PercentMultiplicative`).
* **Gameplay Event Bus:** Zentrale C#-Events (`OnDriftStarted`, `OnEnemyRammed`, `OnPropHooked`, `OnRoleSwapped`, `OnDeliveryCompleted`).
* **Daten-Container:** Alle Waffen, Evolutionen, Karten, Gegner-Archetypen und Biom-Tabellen liegen als Godot `Resource` (`.tres`) vor.
* **Blame-Tracker & 15s-Replay-Buffer:** Hintergrund-Tracker zählt Missgeschicke für Chefin-Funksprüche und die Duo-Statistikkarte. Ein Ringpuffer (`~120 MB` RAM) speichert die letzten 900 Frames und exportiert auf Tastendruck ein `1080 × 1920` (9:16) MP4-Clip für TikTok/Shorts.

### 4.4 Automatisierte Balancing- & QA-Pipeline

* Start per `--headless --simulate=5000`: Zwei deterministische KI-Testbots (*Ramm-Fahrer* vs. *Artillerie-Fahrer*) spielen 5.000 Runs in wenigen Minuten durch und exportieren eine Telemetrie-CSV (Winrate, Treibstoff-Notstände, DPS-Verteilung pro Waffe/Karte).

---

## 5. Automatisierte Solo-Produktions-Pipeline

### 5.1 Code & Simulation (Claude Code)

* Claude Code schreibt C#-Systeme, `.tscn`-Szenen, `.tres`-Daten-Container, `.gdshader`-Dateien sowie die Headless-Bot-Simulationen und Netcode-Stresstests direkt im Repository.

### 5.2 3D-Assets: Blockbench MCP & Automatisierung

#### 1. Live-Steuerung über Blockbench MCP (Empfohlener Workflow)
Es existieren ausgereifte Open-Source-MCP-Brücken (z. B. `blockbench-mcp` von *sosadly* oder `blockbench-mcp-plugin` von *jasonjgardner*), die aus einem lokalen Blockbench-Plugin und einem MCP-Server bestehen:
* **Einrichtung:** Das Plugin wird in der Blockbench-Desktop-App geladen (*File → Plugins → Load Plugin from File / URL*) und der Server per CLI in das Projekt eingebunden (`claude mcp add blockbench ...`).
* **Was Claude Code dann konkret übernimmt:**
  * **3D-Blockout & Detailbau:** Claude erstellt neue Projekte, setzt und rotiert Quader (`add_cube`), gruppiert Einzelteile (z. B. `chassis`, `wheel_fl`, `turret_mount`) und prüft Symmetrie.
  * **Visuelle Selbstkontrolle:** Über Tools wie `capture_screenshot` und `set_camera_angle` schießt Claude selbstständig Bilder aus dem Blockbench-Viewport, erkennt schwebende oder falsch proportionierte Teile und korrigiert sie iterativ.
  * **Direkter Godot-Export:** Per `export_model` schreibt Claude das fertige Modell als `.gltf`/`.glb` direkt in den Godot-Asset-Ordner.

#### 2. Zwei weitere Automatisierungs-Hebel für Claude + Blockbench
Neben der Live-Steuerung per MCP lässt sich Blockbench auf zwei weitere Arten in die CLI-Pipeline einbinden:
* **Eigene Export-Plugins in JavaScript:** Blockbench-Plugins sind simple `.js`-Dateien (`Plugin.register(...)`). Claude Code kann ein maßgeschneidertes Plugin schreiben, das auf Knopfdruck alle offenen Modelle mit der Aseprite-Textur verknüpft, den Pivot-Point auf den Boden setzt und sie in einem Rutsch nach Godot exportiert.
* **Direkte `.bbmodel`-Manipulation:** Blockbench speichert Projekte nativ im `.bbmodel`-Format (reines JSON). Claude Code kann auch ohne geöffnete GUI bestehende `.bbmodel`-Dateien per Skript auf Fehler prüfen, UV-Koordinaten anpassen oder Varianten generieren.

#### 3. Steam-Offenlegungspflicht beachten (KI-Label-Vermeidung)
* **Claude Code (C# / Skripte)** und **Aseprite** gelten auf Steam als reine Entwicklungswerkzeuge und erfordern **keinen** KI-Hinweis.
* **3D-Assets & Texte:** Werden 3D-Modelle vollständig von der KI per Blockbench MCP generiert und unverändert übernommen, wären sie auf Steam kennzeichnungspflichtig. *Lösung:* Nutze Claude + Blockbench MCP für den **schnellen 3D-Blockout, das Slot-Setup und den automatisierten Export**, führe aber den finalen Feinschliff an den Fahrzeugen und Gegnern manuell in Blockbench durch und schreibe finale Kartentexte/Übersetzungen selbst (bzw. mit Muttersprachlern).

### 5.3 Texturen, Billboards & UI: Aseprite CLI

* **PS1-Texturen (`64×64` / `128×128` px):** Alle 3D-Modelle nutzen eine gemeinsame 32-Farben-Master-Palette aus Aseprite (`Nearest`-Filtering in Godot).
* **3D-Billboards:** Explosionen, Feuer, Drops und Rauch laufen als 4–6-Frame-Loops über `AnimatedSprite3D` (Y-Billboard).
* **Batch-Export:** Automatischer Export über `aseprite -b datei.aseprite --sheet atlas.png --data atlas.json` direkt in den Godot-Ordner.
* **Keine Keyframe-Animationen:** Fahrzeuge und Gegner werden 100 % prozedural über C#-Federphysik (Body Roll) und Vertex-Shader (Hoppel-Kurven, Squash & Stretch) animiert.

### 5.4 Audio & Lokalisierung

* Synthetische Retro-SFX per Python-Skript; eingesprochene Chefin-Funksprüche werden per FFmpeg-Batch durch einen Walkie-Talkie-Bandpassfilter gejagt.
* Lokalisierung über Godot-`.csv` (DE, EN, ZH-CN, JA, ES, PT-BR, RU) inkl. automatisiertem UI-Überlauf-Check.

---

## 6. 3-Wochen-Prototypenplan & Abnahmekriterien

| Woche | Fokus-Modul (Produktions-Code) | Bewusste Stubs (Platzhalter) |
| :--- | :--- | :--- |
| **Woche 1** | **Vehicle Controller, Kamera & 3-Stufen-Physik:** Arcade-Drift, Boost, Dachsprung-Dodge, `KoopCameraRig` (`-52°`/`-70°` Toggle), zerstörbare Hindernisse + Anker-Poller. | Kein Multiplayer, keine Waffen, keine UI-Menüs, Greybox-Klötze. |
| **Woche 2** | **Spatial Hash Grid, 3 Waffen & Greifhaken:** C#-Gegner-Array (300 Kapseln), Softeis-Werfer, Waffelrad, Magnet-Greifhaken (Fässer ziehen/werfen), XP/Fuel-Drops. | 1 Biom (Strand-Arena), 1 Fahrzeug (Eiswagen), keine Bosse. |
| **Woche 3** | **Steamworks P2P-Sync & Karten-System:** Peer-to-Role-Mapping, Client-Side Prediction, 6s Bullet-Time-Wahl (inkl. Veto/Kapitäns-Token) mit 6 Kompromiss- & 2 Sonderkarten, 15-Minuten-Timer. | Kein Meta-Fortschritt, Platzhalter-SFX, nur DE/EN. |

* **Abnahmekriterium nach Tag 21:** Playtest mit 5 externen Duos via Steam. Wenn Fahren/Zielen für den Gast lagfrei funktioniert und mindestens 4 von 5 Duos sofort eine zweite Runde spielen wollen, startet der Vertical Slice.