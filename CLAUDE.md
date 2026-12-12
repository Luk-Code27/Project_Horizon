# CLAUDE.md – Project Horizon

Diese Datei gibt Claude den Kontext für dieses Unity-Projekt. Sie gilt für jede Sitzung in diesem Repository.

## 1. Projektüberblick

- **Arbeitstitel:** Project Horizon (Platzhalter, der endgültige Name kommt später; das Präfix „Project“ soll bleiben)
- **Genre:** PC-exklusives Open-World Action-Adventure mit Rollenspiel-Elementen
- **Perspektive:** Third-Person
- **Setting:** High-Fantasy mit Magie, fotorealistischer Look mit etwas stilisierter, weniger „gritty“ Darstellung
- **Modell:** Singleplayer, Premium-Kaufspiel, kein Live-Service, keine Lootboxen
- **Konzept:** Game Concept Document (GCD) v6, liegt als PDF vor

### Altersfreigabe: USK 12 / PEGI 12 (verbindlich)

Alles, was gebaut wird, muss zu USK 12 passen:
- Keine Blut- oder Verletzungsdarstellung. Besiegte Gegner werden kampfunfähig, nicht getötet dargestellt.
- Zielpersonen werden überwältigt und gefesselt, niemals getötet oder exekutiert.
- Kneipenschlägereien sind unbewaffnet und cartoonhaft.
- Glücksspiel nur um die Spielwährung, nicht um Alkohol.
- Dunkle Story-Themen (Verschwörung, Verrat) sind erlaubt, solange die Darstellung nicht drastisch ist.

### Kernsysteme laut Konzept

- **Gilden-Rangsystem:** Aufstieg von Rang 10 bis Rang 1. Jeder Aufstieg löst ein Story-Trigger-Event aus. Bestimmte Ämter sind an Ränge gebunden (Job-Gating).
- **Reputation:** Beliebtheit (1–10, Start 5) und Bekanntheit (verstärkt die Wirkung). Beides steuert Preise, Mieten, Dialoge und das Verhalten der Wachen.
- **Kampf:** Drei Stile, Magie (Feuer, Eis, Blitz), Nahkampf und Fernkampf. Der gewählte Hauptstil geht bis 100 %, die anderen beiden bis maximal 50 %.
- **Leben & Rüstung:** 100 HP Gesundheit plus 100 HP Rüstungsleiste.
- **Wirtschaft:** Währung Aether-Kronen (AK), fünf Item-Stufen (Normal, Rare, Super Rare, Legendary, Mythic), Schmiede, Schwarzmarkt.
- **Crafting & Housing:** Kochstellen und Ambosse, Gasthäuser, Wohnungen mieten oder kaufen.
- **Infiltration & Verkleidung:** Skilltree für Schleichen, Einbruch und Sabotage, Verkleidungen, Identitätstrank.
- **Fahndungssystem:** Aufträge gegen humanoide Zielpersonen mit Tagesabläufen, immer Lebendfestnahme.
- **Tavernen:** Umhör-Skill, Minispiele (Würfel, Karten, Zielwurf), stilisierte Kneipenprügeleien.
- **Welt:** dynamisches Wetter mit Spielauswirkung, Freiklettern, Greifhaken, Gleiter, Reittiere, Schnellreise über Aether-Monolithen, Rätsel-Dungeons mit Elementarmagie.
- **Begleiter- oder Solo-Modus.**

Noch offen laut Konzept: Tag/Nacht-Zyklus, Stealth-Erkennung (Sichtkegel, Lärm, Alarmstufen), Gefangennahme des Spielers sowie alle konkreten Zahlen und das Balancing. Bei Fragen zu Systemdetails nicht raten, sondern nachfragen.

## 2. Technik

- **Engine:** Unity 6.3 LTS (Editor 6000.3.x) mit Universal Render Pipeline (URP)
- **Sprache:** C#
- **Eingabe:** Neues Input System (Paket `com.unity.inputsystem`, in den Player Settings ist nur das neue System aktiv). Die Aktionen liegen in `Assets/_Project/Input/InputSystem_Actions.inputactions` (der Menübefehl unten verschiebt sie dorthin, falls sie noch unter `Assets/` liegen).
- **Versionskontrolle:** Git mit GitHub (`Luk-Code27/Project_Horizon`), Branch `main`
- **Große Dateien:** Git LFS über `.gitattributes`. Kommt ein neuer Binär-Dateityp dazu (z. B. `.tga`, `.jpg`, `.exr`, `.ogg`, `.mp4`), wird er dort ergänzt, bevor die erste solche Datei committet wird.
- **Nicht committen:** `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Build/` (regelt die `.gitignore`)
- **Immer mitcommitten:** die `.meta`-Dateien zu jedem Asset

### Ordnerstruktur unter Assets

Alle eigenen Inhalte liegen unter `Assets/_Project/`. So bleiben sie getrennt von Paketen aus dem Asset Store, die meist eigene Ordner direkt unter `Assets/` anlegen.

```
Assets/
├── _Project/
│   ├── Scripts/
│   │   ├── Player/        Steuerung, Bewegung, Spielerwerte
│   │   ├── Camera/        Kamera-Logik
│   │   ├── Combat/        Kampf, Magie, Schaden
│   │   ├── Systems/       Rang, Reputation, Wirtschaft, Wetter usw.
│   │   ├── UI/            HUD und Menüs
│   │   └── Utilities/     kleine Hilfsklassen
│   ├── Prefabs/           wiederverwendbare Objekte (Spieler, Gegner, Requisiten)
│   ├── Scenes/            Spielszenen (z. B. TestGround)
│   ├── Materials/         Materialien (URP/Lit)
│   ├── Art/
│   │   ├── Models/        3D-Modelle (.fbx, .blend)
│   │   ├── Textures/      Texturen
│   │   └── Animations/    Animationen und Animator Controller
│   ├── Audio/
│   │   ├── Music/
│   │   └── SFX/
│   ├── Input/             Input-Action-Assets
│   ├── ScriptableObjects/ Daten-Assets (z. B. Bewegungswerte, Item-Daten)
│   └── UI/                UI-Grafiken und Schriften
├── Settings/              URP-Einstellungen (von Unity angelegt, bleibt hier)
└── (Asset-Store-Pakete)
```

Regeln dazu:
- Dateien **nur im Unity-Editor** verschieben oder umbenennen, nicht im Datei-Explorer, sonst gehen Verweise kaputt.
- Ordnernamen auf Englisch, PascalCase.
- Die Beispielinhalte aus der Projektvorlage (`TutorialInfo/`, `Readme.asset`, `SampleScene`) können entfernt werden, sobald die eigene Testszene steht.

## 3. Code-Regeln

- Sauberer, gut lesbarer C#-Code mit klaren, sprechenden Namen.
- **Kommentare auf Deutsch, Code und Namen auf Englisch.**
- Namenskonventionen: Klassen, Methoden und Properties in `PascalCase`, private Felder in `camelCase`, Konstanten in `PascalCase`. Ein Skript pro Datei, Dateiname gleich Klassenname.
- **Kleine, getrennte Skripte statt großer Klassen.** Jedes Skript hat eine Aufgabe (z. B. `PlayerMovement`, `PlayerJump`, `CameraFollow` statt einem großen `PlayerController`).
- **Einstellbare Werte über `[SerializeField] private`** im Inspector, nicht hart im Code und nicht als `public`-Feld. Dazu `[Tooltip("...")]` auf Deutsch und, wo sinnvoll, `[Header]` und `[Range]`.
- Für die Steuerung das **neue Input System** verwenden (Input Actions). Nie die alte `Input`-Klasse (`Input.GetKey`, `Input.GetAxis`).
- Benötigte Komponenten über `[RequireComponent]` absichern. Verweise im `Awake` holen und nicht jedes Frame mit `GetComponent` oder `Find` suchen.
- Physik-Bewegung in `FixedUpdate`, Eingaben und Kamera in `Update` bzw. `LateUpdate`.
- Inhalte immer USK-12-konform (siehe oben).

## 4. Arbeitsweise

- **Erst planen, dann bauen:** Bei jeder größeren Aufgabe zuerst einen kurzen Plan vorstellen und auf Luks Freigabe warten. Erst danach Code schreiben.
- **Kleine Schritte:** Jeder Schritt soll für sich in Unity testbar sein.
- **Test-Anleitung nach jedem Schritt:** Kurz erklären, wie man den Schritt im Unity-Editor testet (was in Play Mode passieren soll, welche Taste was tut).
- **Unity-Schritte genau erklären:** Luk ist Unity-Einsteiger. Arbeitsschritte im Editor Schritt für Schritt beschreiben, mit genauen Menüpfaden und Namen, z. B. „Im Hierarchy-Fenster das Objekt `Player` anklicken, im Inspector auf *Add Component* klicken und `PlayerMovement` eingeben“. Auch angeben, welche Felder im Inspector womit befüllt werden.
- **Commits nur nach Okay:** Erst nach Luks Okay committen und pushen. Kurze Commit-Nachricht auf Deutsch, z. B. „Spielerbewegung mit Laufen und Rennen“.
- Bei Unklarheiten im Konzept nachfragen statt annehmen.

## 5. Aktueller Stand und nächstes Ziel

**Stand (Dez 2026):** Erster Prototyp ist im Code fertig, die Einrichtung im Editor macht Luk.
- Ordnerstruktur unter `Assets/_Project/` steht, die Vorlage-Inhalte sind entfernt.
- Menü *Project Horizon > Testgelände erzeugen* richtet alles ein: verschiebt die Input-Datei, baut die Szene `TestGround`, legt Player mit allen Komponenten, CameraTarget, Cinemachine-Kamera `PlayerCamera` und CursorLock an. Außerdem richtet er die Animations-Importe ein, erzeugt den Animator Controller und hängt die Figur als `Model` unter den Player (Kapsel unsichtbar). Mehrfach ausführbar, ergänzt nur Fehlendes. Skripte in `Scripts/Editor/` (`TestGroundBuilder`, `PlayerSetup`, `PlayerModelSetup`, `PlayerCameraSetup`, `AnimationImportSetup`, `AnimatorControllerSetup`, `CharacterMaterialSetup`, `SetupUtility`).
- Spieler-Skripte in `Scripts/Player/`: `PlayerInputReader`, `PlayerMovement`, `PlayerGravity`, `PlayerJump`, `PlayerStepOffset` (Step Offset nur am Boden), `PlayerAnimationSync` (meldet „am Boden“ an den Animator nur mit Boden direkt unter der Mitte), Werte im Daten-Asset `ScriptableObjects/PlayerMovementSettings.asset`. Bewegung über den Character Controller (Höhe 1,8 m, Radius 0,3 m, Skin Width 0,03 m, Center y −0,1; der Menübefehl setzt das nur, solange noch Unity-Standardwerte drinstehen).
- Figur: Mixamo `Art/Characters/akai_e_espiritu.fbx` (Humanoid). Animationen in `Art/Animations`: Idle, Walking, Running, Jumping (nur Frame 15–23 als JumpStart), Falling Idle, Falling To Landing (ab Frame 8 als Land). Animator Controller `Art/Animations/PlayerAnimator.controller` mit Blend Tree auf `Speed` plus JumpStart/Fall/Land, Parameter kommen aus `PlayerAnimationSync`. Kein Root Motion, die Bewegung kommt aus dem Code. „Testgelände erzeugen“ legt den Controller nur an, wenn er fehlt; *Project Horizon > Animator neu bauen* baut ihn und die selbst angelegten Clip-Importe neu (Übergänge daher im Code `AnimatorControllerSetup` ändern). Material: `Art/Characters/M_Akai.mat` (URP Lit) mit herausgeholter `akai_diffuse.png`, per Remap in der FBX; eine Normal Map ist in der FBX nicht enthalten. Die Figur sitzt um die Skin Width tiefer, damit sie nicht schwebt.
- Kamera: Cinemachine 3 (FreeLook Camera), dazu `Scripts/Utilities/CursorLock.cs`.
- Nahkampf (Dez 2026): Clips aus Mixamo „Pro Sword and Shield“ unter `Art/Animations/Combat` (nach Dateinamen zugeordnet, Zuordnung in `AnimationImportSetup`). Kombo aus 3 leichten Schlägen (`Attack1–3`, zufällige Reihenfolge, jeder einmal) plus schwerer Angriff `HeavyAttack` (`slash (4)`, Taste halten ≥ 0,3 s; Klick löst beim Loslassen aus), per Code über `PlayerMeleeAttack` überblendet. Eingabe/Buffer in `PlayerAttackInput`, Treffer in `MeleeHitDetector`, Vorwärtssatz des schweren Angriffs per Code über den Character Controller in `PlayerAttackLunge` (Clip-XZ-Bewegung wird verworfen, nicht Root Motion). Cancel-Fenster (`ComboStart`), Bewegung bricht Ausklingphase ab, eigene Bremskraft und Drehung beim Angriff, Blocken auf eigener Oberkörper-Ebene mit `UpperBodyMask` (`PlayerBlock`, Aktion `Player/Block` = rechte Maus). Treffer per Bereich vor der Figur nur im Trefferfenster, jedes Ziel einmal pro Schlag. Werte in `ScriptableObjects/PlayerCombatSettings.asset`. `PlayerActionState` bremst Bewegung und sperrt Sprung beim Angriff. Platzhalter-Waffen aus Grundformen an den Händen (`WeaponSetup`; der Schild wird bei jedem „Testgelände erzeugen“ neu parallel zum Unterarm gesetzt). Testgegner `TestEnemy` mit `Health`, `EnemyHitReaction` (rotes Aufleuchten), `EnemyDefeat` (umfallen, wegschrumpfen, nach 5 s wieder da), `WorldHealthBar` und eigenem `EnemyAnimator` (wird wie der PlayerAnimator nur über „Animator neu bauen“ überschrieben).
- Leben & Gegner-KI (Dez 2026): Spieler-Leben über `Health` + `PlayerDamageReceiver` (entscheidet unverwundbar/Parade/Block/Treffer), `PlayerHitReaction` (Clips `impact (2)`/`(3)` als Hit1/Hit2, `impact` als BlockImpact im Oberkörper, Rückstoß über `PlayerActionState.ExternalVelocity` in der einen Bewegung von `PlayerMovement`), `PlayerUnconscious` (`death (2)` als Unconscious, Abblenden, Aufwachen an `PlayerSpawn`, meldet `Revived`). Werte in `ScriptableObjects/PlayerHealthSettings.asset` (Parade-Fenster 0,3 s). Lebensleiste oben links im `HUD`: Logik `PlayerHealthBar`, Optik `HealthBarView` (Indigo, Violett, Kupfer), dazu `ScreenFader`. Gegner-KI in `Scripts/Enemy/`: `EnemyBrain` (Zustände), `EnemyLocomotion` (Character Controller, Blend Tree MoveX/MoveZ mit walk/run/walk (2)/strafe/strafe (2)), `EnemyAttack` (Attack1 = `attack (4)` 15 Schaden, Attack2 = `slash` 25 Schaden, verlangsamtes Ausholen), `EnemyTelegraph` (Kupfer-Licht). Werte in `ScriptableObjects/EnemyAISettings.asset`. Der schwere Angriff des Spielers unterbricht Gegnerangriffe (kurzes Taumeln), normale Treffer nicht. Der Testgegner behält seinen Capsule Collider als Trefferfläche, `EnemyLocomotion` ignoriert ihn per `Physics.IgnoreCollision`.
- Zielerfassung (Dez 2026): Aktion `Player/LockOn` (mittlere Maustaste, Tab). `PlayerLockOn` (Ziel wählen, lösen ab 15 m oder bei bewusstlosem Ziel, Zielwechsel per deutlicher Mausbewegung mit 0,3 s Sperre, beim Blocken ohne Lock-on Drehen zum nächsten Gegner), `LockOnTarget` an den Gegnern, Werte in `ScriptableObjects/PlayerLockOnSettings.asset`. `PlayerMovement` fragt nur Richtung, Tempo und Drehung bei `PlayerLockOn` ab (Shift im Lock-on = freies Rennen). Kamera: zweite Cinemachine-Kamera `LockOnCamera` (`Scripts/Camera/LockOnCamera.cs`) mit `LockOnTargetGroup`, Vorrang nur im Lock-on, Maus-Drehen der FreeLook dann aus. Marker `LockOnMarker`/`LockOnMarkerView` (Kupfer-Raute) im HUD. Im Animator enthält der Zustand `Locomotion` jetzt zwei Blend Trees (normal über `Speed`, Lock-on 2D über `MoveX`/`MoveZ` mit den Sword-and-Shield-Clips), umgeschaltet über `LockOnBlend` (`PlayerLockOnAnimatorSetup`). Zweiter Testgegner `TestEnemy2`.

**Nächstes Ziel:** noch offen, wird mit Luk abgestimmt.
