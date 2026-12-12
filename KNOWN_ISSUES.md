# Bekannte Probleme – Project Horizon

Was im Prototyp noch nicht rund läuft. Ursachen sind aus dem aktuellen Code abgeleitet (Stand Dez 2026, Commit `59a485f`), aber im Editor noch nicht bestätigt. Vor dem Beheben jeweils im Play Mode prüfen.

---

## 1. Player-Steuerung fühlt sich noch nicht ganz flüssig an

### Vermutete Ursachen

- **Füße rutschen (Foot Sliding):** Der Blend Tree in `AnimatorControllerSetup` setzt die Walk-Animation genau auf `walkSpeed` (4 m/s) und Run auf `sprintSpeed` (7,5 m/s). Die Mixamo-Walking-Animation ist für etwa 1,5 m/s gemacht. Beim normalen Gehen gleitet die Figur also deutlich schneller übers Gelände, als die Beine laufen. Das wirkt schnell „schwammig“.
- **Drehung mit fester Rate:** `PlayerMovement.RotateTowards` dreht mit konstant 720 °/s (`Quaternion.RotateTowards`). Eine Kehrtwende dauert so 0,25 s mit abruptem Start und Stopp, ohne weiches Ein- und Auslaufen. Gleichzeitig läuft die Figur sofort in die neue Richtung, während der Körper noch dreht, und schiebt sich dabei kurz seitwärts.
- **Bodenkontakt flackert:** `PlayerGravity.IsGrounded` ist direkt `controller.isGrounded`. Das kann an Rampen, Stufen und beim schnellen Bergablaufen einzelne Frames lang `false` sein (Stick-Kraft nur −2 m/s). In diesen Frames greift `airControl` 0,4 auf die Beschleunigung, und `PlayerMeleeAttack` bricht einen laufenden Angriff ab.
- **Lineares Beschleunigen:** `Vector3.MoveTowards` mit 25 bzw. 30 m/s² ist linear. Es fehlt eine Kurve, die am Anfang zügig anzieht und am Ende weich ankommt.
- **Kamera-Bezug ändert sich laufend:** Die Laufrichtung wird jedes Frame aus der Kamera berechnet. Dreht man die Kamera beim Laufen, zieht die Figur Kurven, die man nicht direkt gesteuert hat.

### Mögliche Lösungen

- Blend Tree an die echten Clip-Geschwindigkeiten anpassen: Schwellen auf die tatsächliche Laufgeschwindigkeit der Clips setzen oder die Animation über einen Parameter passend zur Geschwindigkeit schneller abspielen. Alternativ `walkSpeed` senken (z. B. 2–2,5 m/s) und zusätzlich ein Jog-Tempo einführen.
- Drehung mit `Mathf.SmoothDampAngle` oder `Quaternion.Slerp` statt fester Rate. Bei großen Richtungswechseln (über ca. 120°) die Geschwindigkeit kurz drosseln, damit die Figur sich erst dreht und dann losläuft.
- Eigene Bodenprüfung (SphereCast wie in `PlayerAnimationSync`) für `IsGrounded` mit kurzer Toleranz (ca. 0,1 s), statt nur `controller.isGrounded`. Stick-Kraft bergab erhöhen oder die Figur aktiv an den Boden ziehen (Ground Snapping).
- Beschleunigung über eine `AnimationCurve` im `PlayerMovementSettings`-Asset statt linear.
- Cinemachine-Damping prüfen (FreeLook Camera, Position/Rotation Damping), damit Kamera und Figur nicht gegeneinander arbeiten.

---

## 2. Angriffssystem ist noch etwas abgehackt (vermutlich auch wegen der Steuerung)

### Vermutete Ursachen

- **Leichter Schlag erst beim Loslassen:** Damit Klick und Halten unterscheidbar sind, meldet `PlayerAttackInput` den leichten Schlag erst beim Loslassen der Taste. Ein normaler Klick dauert etwa 0,1 s, um diese Zeit kommt jeder Schlag zu spät. Das ist der wahrscheinlichste Grund für das träge Gefühl.
- **Frühe Klicks gehen verloren:** Klicks werden erst ab 20 % des Schlags gemerkt (`comboInputOpen` 0,2). Wer schnell klickt, klickt oft davor, und der Klick zählt nicht. Der nächste Schlag startet außerdem erst ab 45–55 % (`comboStart`), dazwischen passiert scheinbar nichts.
- **Hartes Stehenbleiben und Drehsperre:** `attackMoveSpeedMultiplier` steht auf 0, die Figur bremst also bei jedem Schlag bis zum Stand ab (Bremskraft 12 m/s², aus dem Sprint ca. 0,6 s Rutschen). Drehen geht nur bis zum Trefferzeitpunkt (`HitStart`), danach ist die Richtung fest. Laufen und Angreifen fühlen sich dadurch wie zwei getrennte Modi an.
- **Zufällige Kombo-Reihenfolge:** Die drei leichten Schläge kommen in zufälliger Reihenfolge. Endpose des einen und Startpose des nächsten passen nicht immer zusammen. In 0,12 s Überblendung (`crossFadeCombo`) springt dann z. B. der Schwertarm sichtbar.
- **Ganzkörper-Animation:** Die Angriffe liegen auf der Basis-Ebene, auch die Beine. Bricht Bewegung die Ausklingphase ab, blenden die Beine 0,3 s (`crossFadeOut`) aus der Angriffspose ins Laufen, die Füße rutschen dabei.
- **Vorwärtssatz stört den Bodenkontakt (Verdacht):** `PlayerAttackLunge` ruft ein eigenes `controller.Move` nur waagerecht auf, und zwar vor `PlayerGravity` (Ausführungsreihenfolge −60 vor −40). Danach meldet `isGrounded` vermutlich `false`. `PlayerGravity` setzt die Fallgeschwindigkeit dann nicht zurück, `PlayerStepOffset` setzt die Step Offset auf 0. Das kann beim schweren Angriff zu Ruckeln an kleinen Kanten und einem plötzlichen Absacken nach dem Satz führen.
- **Debug-Ausgaben sind an:** `logDebug` ist in `PlayerAttackInput` und `PlayerMeleeAttack` standardmäßig `true`. Jedes `Debug.Log` kostet im Editor merklich Zeit und kann bei schnellen Klicks kleine Ruckler erzeugen.
- **Kampfwerte-Asset veraltet:** `PlayerCombatSettings.asset` enthält noch alte Felder (z. B. `crossFadeDuration`), die neuen Felder fehlen. Unity nimmt dafür die Standardwerte aus dem Code. Das funktioniert, ist aber unübersichtlich. Einmal im Editor speichern behebt das.

### Mögliche Lösungen

- Leichten Schlag **sofort beim Drücken** starten. Wird die Taste länger gehalten, den Schlag in den schweren Angriff überführen (oder den schweren Angriff auf eine eigene Taste legen, z. B. Shift + Klick oder mittlere Maustaste).
- `comboInputOpen` auf 0 setzen, damit jeder Klick während eines Schlags gemerkt wird. Cancel-Fenster (`comboStart`) pro Schlag im Play Mode feinjustieren, eher etwas früher.
- `attackMoveSpeedMultiplier` auf ca. 0,2–0,3 setzen und Drehen länger erlauben, damit die Figur beim Schlagen leicht weiterläuft und sich ausrichten lässt.
- Feste Kombo-Reihenfolge, deren Posen ineinander übergehen, oder die zufällige Auswahl nur zwischen passenden Folgeschlägen.
- Angriffe nur für den Oberkörper (eigene Ebene mit Avatar-Maske wie beim Blocken), wenn die Figur sich bewegt, damit die Beine weiterlaufen.
- Vorwärtssatz in die eine `controller.Move`-Bewegung von `PlayerMovement` einrechnen (zusätzliche Geschwindigkeit über `PlayerActionState`), statt zweimal pro Frame zu bewegen.
- `logDebug` standardmäßig auf `false`.
- Später: Trefferfeedback wie kurzer Hit Stop (wenige Frames Zeitlupe), Kamerawackeln und Sound, das lässt Treffer weniger „leer“ wirken.

---

## 3. Beim Springen ragen die Beine an Kisten- und Plattformkanten ins Objekt

### Vermutete Ursachen

- **Kollision nur über die Kapsel:** Der Character Controller ist eine Kapsel mit 0,3 m Radius. Das Mesh der Figur kollidiert selbst nicht. In der Sprung-, Fall- und Landepose sind Beine und Knie oft weiter vorne oder seitlich als die Kapsel und können so in die Kiste ragen.
- **Stehen auf der Kapselrundung:** An einer Kante trägt die untere Halbkugel der Kapsel die Figur noch, wenn die Mitte schon bis zu 0,3 m über den Rand hinaus ist. `controller.isGrounded` ist dann `true`, die Figur „steht“, aber unter den Füßen ist kein Boden. Die Beine hängen dann seitlich an der Kistenwand, und die Füße stehen in der Luft oder in der Wand. `PlayerAnimationSync.HasGroundBelowCenter` verhindert hier nur die falsche Landeanimation, nicht die Position.
- **Step Offset in der Luft 0:** `PlayerStepOffset` setzt die Step Offset in der Luft bewusst auf 0, damit die Figur nicht an Kanten hochgeschoben wird. Gut gegen Hochrutschen, aber die Kapsel rutscht dadurch an der Rundung langsam an der Kante hoch oder hinunter, während die Animation schon landet.
- **Keine Fuß-IK:** Die Füße folgen nur der Animation. Es gibt kein Inverse Kinematics (kein IK Pass im Animator, kein `OnAnimatorIK`), das die Füße auf die tatsächliche Oberfläche setzt.
- **Skin Width:** Das Model sitzt um 0,03 m (Skin Width) tiefer, damit es auf ebenem Boden nicht schwebt. An Kanten kann das die Füße zusätzlich etwas ins Objekt drücken.

### Mögliche Lösungen

- **Von der Kante rutschen lassen:** Wenn `isGrounded` gilt, aber unter der Mitte kein Boden ist (Prüfung wie in `HasGroundBelowCenter`), die Figur sanft von der Kante wegschieben, bis sie entweder ganz oben steht oder fällt. Das ist die Standardlösung für Character Controller und behebt den Großteil.
- **Fuß-IK:** Im Animator auf der Basis-Ebene *IK Pass* aktivieren und in einem eigenen Skript (z. B. `PlayerFootIK`) in `OnAnimatorIK` per Raycast unter jedem Fuß die Bodenhöhe suchen und die Füße dorthin setzen. Alternativ das Paket *Animation Rigging* (Two Bone IK). Die Hüfte dabei leicht absenken, damit das tiefere Bein erreicht werden kann.
- **Sprung- und Fallpose prüfen:** Bei JumpStart und Falling Idle schauen, wie weit die Knie nach vorne gehen. Eventuell andere Clips oder ein kleiner Versatz.
- **Kapsel anpassen:** Radius testweise etwas größer (z. B. 0,35 m), damit die Beine öfter innerhalb der Kapsel bleiben. Nachteil: Die Figur passt schlechter durch enge Stellen.
- **Kanten-Erkennung für später:** Langfristig (Freiklettern und Greifhaken stehen im Konzept) braucht es ohnehin eine Kantenerkennung. Darüber ließen sich Kantengriffe und ein sauberes Hochziehen statt „halb auf der Kante stehen“ umsetzen.
