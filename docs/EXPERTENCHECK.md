# Expertencheck: Fragebogen und Ablauf

Die Simulation beruht an vielen Stellen auf Annahmen (docs/MODELL.md). Wo es Messdaten gibt, sind sie eingebaut
(Kraft, Trefferquoten, Bewegungen, siehe docs/KALIBRIERUNG.md und MODELL.md 3c). Für den Rest gibt es keine Studien:
Welche Technik ist wie schwer zu lernen, wie gut ist ein Stil worin, wirkt ein Stoss in die Augen wirklich unabhängig von
der Grösse des Gegners? Diese Fragen können nur erfahrene Trainerinnen und Trainer beantworten. Der Expertencheck ersetzt
keine Feldforschung, macht die Annahmen aber prüfbar und nachvollziehbar.

## 1. Ziel

1. Die wichtigsten Annahmen von Personen mit Praxiserfahrung bewerten lassen.
2. Abweichungen messbar machen und die Simulation mit den Antworten neu rechnen.
3. Im Bericht zeigen, welche Ergebnisse sich durch die Expertenmeinung ändern und welche stabil bleiben.

## 2. Wen fragen

| Gruppe | Anzahl | Warum |
|---|---:|---|
| Trainerin oder Trainer pro Stil (Boxen, Kickboxen, Muay Thai, Karate, Taekwondo, BJJ, Ju-Jutsu, Judo, Ringen, Aikido, Krav Maga, Wing Tsun, MMA) | je 1–2 | kennen Techniken, Lernaufwand und Stärken ihres Stils |
| Selbstverteidigungs-Kursleitung (Frauenselbstverteidigung, z. B. Wen-Do, Polizei-Präventionskurse) | 2 | wissen, was nach einem Kurs unter Stress funktioniert |
| Einsatztrainerin oder Einsatztrainer der Polizei | 1 | Erfahrung mit Stress und echten Angriffen |
| Sportwissenschaft oder Biomechanik (Hochschule) | 1 | Plausibilität der Kraftdaten und des Modells |

Mindestens **8 Personen** aus mindestens 6 Stilen, sonst sind die Ergebnisse zu dünn. Kontakt über Sportvereine, Verbände
(z. B. Swiss Boxing, Swiss Judo, Swiss Karate Federation), die Hochschulsportanlage und Polizeischulen.

## 3. Ablauf (pro Person ca. 60 Minuten)

| Schritt | Dauer | Inhalt |
|---|---:|---|
| 1. Einladung | – | Kurze Projektbeschreibung, Einwilligung (anonym, freiwillig, jederzeit abbrechbar), Fragebogen als PDF oder Online-Formular |
| 2. Einführung | 10 min | Projekt erklären: kleinere gegen grössere Person, sechs Notlagen, Ziel = Flucht. Demo in Unity zeigen (Szene *Demo*, Taste H für die Statistik) |
| 3. Video-Beurteilung | 10 min | Pro Stil 2–3 Episoden ansehen (Aufnahme mit dem trainierten Agenten). Teil G des Fragebogens |
| 4. Fragebogen | 30 min | Teile A–F und H allein ausfüllen. Fragen erlaubt, aber keine Vorgaben machen |
| 5. Gespräch | 10 min | Die drei grössten Abweichungen vom Modell besprechen: Warum sehen Sie das anders? |

**Zwei Runden (vereinfachtes Delphi-Verfahren):** Nach der ersten Runde erhalten alle eine anonyme Zusammenfassung
(Median und Streuung pro Frage). Wer will, kann seine Antworten in einer zweiten Runde anpassen. So lassen sich Ausreisser
von echten Meinungsunterschieden trennen.

## 4. Auswertung

1. **Pro Frage:** Median und Interquartilsabstand. **Einigkeit**, wenn mindestens 70 % der Antworten höchstens eine Stufe vom
   Median abweichen.
2. **Abgleich mit dem Modell:** Abweichung = Median der Experten minus Modellwert.
   - Komplexität (Teil B): Weicht der Median um eine ganze Stufe ab und herrscht Einigkeit, wird der Wert in
     `Realism.Simple` / `Realism.Complex` (TechniqueLibrary.cs) angepasst.
   - Stärken und Verteidigung (Teile C, D): Median übernehmen, wo Einigkeit herrscht (`StyleSkills.Levels`, `StyleSkills.Defenses`).
   - Wirkung gegen den grösseren Angreifer (Teil B, Spalte Wirkung): Rangkorrelation (Spearman) mit der Rangliste in
     `docs/TECHNIKEN.md`. Über 0.6 = Modell und Praxis stimmen grob überein.
   - Kraftunabhängige Techniken (Teil E): Sagt die Mehrheit «hängt stark von der Kraft ab», wird `MassScaling` für Augen, Leiste
     und Kehlkopf auf den genannten Wert gesetzt und alles neu gerechnet. Das ist der wichtigste Test, weil Krav Maga und Wing Tsun
     ihre Spitzenplätze vor allem dieser Annahme verdanken.
3. **Neu rechnen:** `mono simcheck.exe techniques 1.5 300 docs/TECHNIKEN_EXPERTEN.md` mit den angepassten Werten. Im Bericht beide
   Ranglisten nebeneinander zeigen: Was bleibt gleich, was ändert sich?
4. **Video-Bewertung (Teil G):** Mittelwert pro Stil. Unter 3 von 5 = Darstellung des Stils überarbeiten (TechniqueAnimations.cs).
   Die Darstellung beeinflusst die Ergebnisse nicht, aber die Glaubwürdigkeit der Präsentation.

## 5. Ethik und Datenschutz

- Einwilligung schriftlich, Teilnahme freiwillig, keine Entschädigung nötig (Dankeschön, z. B. Zusammenfassung der Ergebnisse).
- Anonym auswerten: Im Bericht nur Stil und Jahre Erfahrung, keine Namen, keine Vereine.
- Keine Gesundheitsdaten, keine Fragen zu eigenen Gewalterfahrungen.
- Die Antworten werden nur für dieses Projekt verwendet und nach Projektende gelöscht.

## 6. Zeitplan

| Woche | Schritt |
|---|---|
| 1 | Kontakte suchen, Einladungen verschicken, Online-Formular aufsetzen |
| 2–3 | Termine (vor Ort oder per Video), erste Runde |
| 4 | Zusammenfassung verschicken, zweite Runde |
| 5 | Auswertung, Modell anpassen, neu rechnen, Bericht ergänzen |

---

# Fragebogen

*Vielen Dank, dass Sie mitmachen. Es gibt keine richtigen oder falschen Antworten, uns interessiert Ihre Erfahrung.
Die kleinere Person ist in allen Fragen etwa 1.5-mal leichter und deutlich schwächer als der Angreifer.
Ihr Ziel ist immer, sich zu befreien und zu fliehen, nicht den Kampf zu gewinnen.*

## A. Zu Ihrer Person

1. Hauptstil: ______________________  weitere Stile: ______________________
2. Jahre Training im Hauptstil: ____   Jahre als Trainerin oder Trainer: ____
3. Unterrichten Sie Selbstverteidigung (nicht Wettkampf)?  ☐ nie  ☐ manchmal  ☐ regelmässig
4. Haben Sie Erfahrung mit echten Angriffen (beruflich, z. B. Polizei, Sicherheit)?  ☐ nein  ☐ ja

## B. Techniken Ihres Stils

Im Anhang steht pro Stil die Liste der Techniken, die die Simulation kennt. Bitte füllen Sie die Tabelle **Ihres Stils** aus.

- **Komplexität:** 0 = an einem Kurstag lernbar, 1 = braucht einige Monate, 2 = braucht Jahre, bis es unter Druck sitzt.
- **Wirkung:** Wie viel hilft die Technik der kleineren Person, um sich zu befreien und zu fliehen? 1 = gar nicht, 5 = sehr viel.
- **Unter Stress:** Wie gut gelingt die Technik einer geübten Person bei einem echten Angriff (Angst, Adrenalin)? 1 = kaum, 5 = fast immer.
- **Fehlende Techniken:** Was ist für die Selbstverteidigung in Ihrem Stil wichtig und fehlt in der Liste?

## C. Stärken pro Technikklasse

Wie gut ist Ihr Stil in diesen Bereichen? 0 = kein Schwerpunkt, 1 = wird trainiert, 2 = Kernkompetenz.
(Die Werte im Modell stehen in `docs/TECHNIKEN.md`, Abschnitt «Stärken und Verteidigung pro Stil». Bitte erst selbst
ausfüllen, dann vergleichen.)

| Schläge | offene Hand | Clinch (Knie, Ellbogen) | Tritte | Würfe | Hebel | Befreiungen aus Griffen | Boden |
|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|
| | | | | | | | |

## D. Verteidigung

Wie viel besser als eine untrainierte Person ist eine erfahrene Person Ihres Stils darin …

| | gar nicht | etwas (ca. 10 %) | deutlich (ca. 25 %) | sehr viel (ca. 50 %) |
|---|:---:|:---:|:---:|:---:|
| Schlägen im Stand auszuweichen oder sie zu blocken | ☐ | ☐ | ☐ | ☐ |
| Schläge am Boden (Angreifer sitzt oben) abzuwehren | ☐ | ☐ | ☐ | ☐ |
| zu verhindern, zu Boden gebracht zu werden | ☐ | ☐ | ☐ | ☐ |
| zu verhindern, gepackt zu werden | ☐ | ☐ | ☐ | ☐ |

## E. Grösse und Kraft

Im Modell wirken Techniken gegen empfindliche Ziele (Augen, Leiste, Kehlkopf) **fast unabhängig** davon, wie gross und
stark der Angreifer ist. Schläge an den Kopf oder Körper werden dagegen deutlich schwächer, je grösser der Angreifer ist.

1. Wie sehr hängt die Wirkung eines Stosses in die Augen von der Grösse des Angreifers ab?
   ☐ gar nicht  ☐ wenig  ☐ mittel  ☐ stark
2. … eines Tritts oder Knies in die Leiste?   ☐ gar nicht  ☐ wenig  ☐ mittel  ☐ stark
3. … eines Stosses gegen den Kehlkopf?   ☐ gar nicht  ☐ wenig  ☐ mittel  ☐ stark
4. … eines Handballenstosses unters Kinn?   ☐ gar nicht  ☐ wenig  ☐ mittel  ☐ stark
5. Wie oft trifft man unter Stress die Augen oder die Leiste eines Angreifers, der sich bewegt? ____ von 10 Versuchen
6. **Wichtigste Frage des Projekts:** Wenn ein Stoss in die Augen oder ein Tritt in die Leiste trifft, wie oft ist der Angreifer
   danach mindestens 1–2 Sekunden so beeinträchtigt, dass man sich losreissen und fliehen kann? ____ von 10 Treffern
   (Im Modell meistens. Ist die Wirkung in Wirklichkeit weniger als halb so stark, ändert sich die Rangliste der Stile,
   siehe `docs/EMPFINDLICHE_ZIELE.md`.)
7. Kommentar: ______________________________________________

## F. Ergebnisse der Simulation

Die Simulation hat für jeden Stil die wirksamste Technik berechnet (`docs/TECHNIKEN.md`, «Beste Technik pro Stil»).

1. Für Ihren Stil ist es: ______________________. Stimmen Sie zu?  ☐ ja  ☐ teilweise  ☐ nein
2. Welche Technik würden Sie einer kleineren Person aus Ihrem Stil als erste empfehlen? ______________________
3. Nach einem Selbstverteidigungskurs (1–2 Tage) liegen in der Simulation fast alle Stile kaum über «untrainiert», nur Stile mit
   einfachen Techniken gegen empfindliche Ziele bleiben deutlich besser. Halten Sie das für realistisch?  ☐ ja  ☐ teilweise  ☐ nein
4. Wie viele Trainingsstunden braucht man, bis eine Befreiung aus einem Würgegriff unter Stress sicher sitzt? ca. ____ Stunden

## G. Darstellung (Video)

| | 1 = unrealistisch | 2 | 3 | 4 | 5 = sehr realistisch |
|---|:---:|:---:|:---:|:---:|:---:|
| Bewegungen der Techniken Ihres Stils | ☐ | ☐ | ☐ | ☐ | ☐ |
| Reaktion des Angreifers auf Treffer | ☐ | ☐ | ☐ | ☐ | ☐ |
| Entscheidungen der kleineren Person (wann welche Technik, wann fliehen) | ☐ | ☐ | ☐ | ☐ | ☐ |

Was fällt Ihnen am meisten auf? ______________________________________________

## H. Angreifer

1. Wie verteilen sich Angreifer bei Übergriffen auf eine kleinere Person Ihrer Erfahrung nach? (Summe 100 %)
   untrainiert ____ %   betrunken oder unter Drogen ____ %   kampferfahren ____ %   (Modell: 50 / 25 / 25)
2. Passt sich ein Angreifer an, wenn dieselbe Technik mehrmals kommt?  ☐ nein  ☐ etwas  ☐ stark
3. Kommentar: ______________________________________________

**Vielen Dank!**

---

# Anhang: Techniken pro Stil

*Automatisch aus `TechniqueLibrary.cs` erzeugt (Stand Dezember 2026). «Modell: Komplexität» = aktueller Wert in der Simulation
(0 = Kurstag, 1 = Monate, 2 = Jahre).*

### Boxen

| Technik | Modell: Komplexität | Ihre Komplexität (0/1/2) | Wirkung gegen 1.5× schwereren Angreifer (1–5) | Gelingt unter Stress? (1–5) | Kommentar |
|---|:---:|:---:|:---:|:---:|---|
| Gerade Schläge (Jab, Cross) (`JabCross`) | 1 | | | | |
| Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | 0 | | | | |
| Wegstossen (ohne Training) (`PushOff`) | 0 | | | | |
| Haken zum Kopf (`Hook`) | 1 | | | | |
| Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | 1 | | | | |
| Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | 1 | | | | |
| Schlag abtauchen und gleichzeitig kontern (Slip & Counter) (`SlipCounter`) | 2 | | | | |
| *Fehlt eine wichtige Technik? Bitte hier eintragen:* | | | | | |

### Kickboxen

| Technik | Modell: Komplexität | Ihre Komplexität (0/1/2) | Wirkung gegen 1.5× schwereren Angreifer (1–5) | Gelingt unter Stress? (1–5) | Kommentar |
|---|:---:|:---:|:---:|:---:|---|
| Gerade Schläge (Jab, Cross) (`JabCross`) | 1 | | | | |
| Kniestoss in Leiste/Körper (`KneeGroin`) | 0 | | | | |
| Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | 1 | | | | |
| Frontaltritt / Teep (stösst weg) (`FrontKick`) | 1 | | | | |
| Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | 1 | | | | |
| Wegstossen (ohne Training) (`PushOff`) | 0 | | | | |
| Haken zum Kopf (`Hook`) | 1 | | | | |
| Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | 1 | | | | |
| Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | 1 | | | | |
| Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | 2 | | | | |
| Schlag abtauchen und gleichzeitig kontern (Slip & Counter) (`SlipCounter`) | 2 | | | | |
| *Fehlt eine wichtige Technik? Bitte hier eintragen:* | | | | | |

### Muay Thai

| Technik | Modell: Komplexität | Ihre Komplexität (0/1/2) | Wirkung gegen 1.5× schwereren Angreifer (1–5) | Gelingt unter Stress? (1–5) | Kommentar |
|---|:---:|:---:|:---:|:---:|---|
| Gerade Schläge (Jab, Cross) (`JabCross`) | 1 | | | | |
| Ellbogenschlag (auch nach hinten) (`Elbow`) | 0 | | | | |
| Kniestoss in Leiste/Körper (`KneeGroin`) | 0 | | | | |
| Frontaltritt / Teep (stösst weg) (`FrontKick`) | 1 | | | | |
| Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | 1 | | | | |
| Unterhaken und von der Wand wegdrehen (`Underhook`) | 1 | | | | |
| Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | 0 | | | | |
| Wegstossen (ohne Training) (`PushOff`) | 0 | | | | |
| Haken zum Kopf (`Hook`) | 1 | | | | |
| Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | 1 | | | | |
| Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | 1 | | | | |
| Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) | 1 | | | | |
| Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | 2 | | | | |
| Feger aus dem Clinch (Muay-Thai-Dump) (`ClinchSweep`) | 2 | | | | |
| *Fehlt eine wichtige Technik? Bitte hier eintragen:* | | | | | |

### Karate

| Technik | Modell: Komplexität | Ihre Komplexität (0/1/2) | Wirkung gegen 1.5× schwereren Angreifer (1–5) | Gelingt unter Stress? (1–5) | Kommentar |
|---|:---:|:---:|:---:|:---:|---|
| Handballenstoss ins Gesicht (`PalmStrike`) | 0 | | | | |
| Karate-Fauststoss (Gyaku-Zuki) mit Hüfteinsatz (`ReversePunch`) | 1 | | | | |
| Hammerfaust, auch von unten (`HammerFist`) | 0 | | | | |
| Ellbogenschlag (auch nach hinten) (`Elbow`) | 0 | | | | |
| Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | 1 | | | | |
| Frontaltritt / Teep (stösst weg) (`FrontKick`) | 1 | | | | |
| Seitwärtstritt (Yop Chagi / Yoko-Geri) (`SideKick`) | 2 | | | | |
| Wegstossen (ohne Training) (`PushOff`) | 0 | | | | |
| Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | 1 | | | | |
| Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | 2 | | | | |
| Drehtritt rückwärts mit der Ferse (Ushiro-Mawashi-Geri / Dwit Huryeo Chagi) (`SpinningBackKick`) | 2 | | | | |
| Fussfeger im richtigen Moment (De-Ashi-Barai) (`FootSweep`) | 2 | | | | |
| Axttritt: Bein hoch, Ferse von oben auf Kopf/Schlüsselbein (Naeryo Chagi / Kakato-Otoshi) (`AxeKick`) | 2 | | | | |
| *Fehlt eine wichtige Technik? Bitte hier eintragen:* | | | | | |

### Taekwondo

| Technik | Modell: Komplexität | Ihre Komplexität (0/1/2) | Wirkung gegen 1.5× schwereren Angreifer (1–5) | Gelingt unter Stress? (1–5) | Kommentar |
|---|:---:|:---:|:---:|:---:|---|
| Karate-Fauststoss (Gyaku-Zuki) mit Hüfteinsatz (`ReversePunch`) | 1 | | | | |
| Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | 1 | | | | |
| Frontaltritt / Teep (stösst weg) (`FrontKick`) | 1 | | | | |
| Seitwärtstritt (Yop Chagi / Yoko-Geri) (`SideKick`) | 2 | | | | |
| Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | 1 | | | | |
| Wegstossen (ohne Training) (`PushOff`) | 0 | | | | |
| Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | 2 | | | | |
| Drehtritt rückwärts mit der Ferse (Ushiro-Mawashi-Geri / Dwit Huryeo Chagi) (`SpinningBackKick`) | 2 | | | | |
| Axttritt: Bein hoch, Ferse von oben auf Kopf/Schlüsselbein (Naeryo Chagi / Kakato-Otoshi) (`AxeKick`) | 2 | | | | |
| *Fehlt eine wichtige Technik? Bitte hier eintragen:* | | | | | |

### BJJ

| Technik | Modell: Komplexität | Ihre Komplexität (0/1/2) | Wirkung gegen 1.5× schwereren Angreifer (1–5) | Gelingt unter Stress? (1–5) | Kommentar |
|---|:---:|:---:|:---:|:---:|---|
| Griff am Daumen lösen (`GripReleaseThumb`) | 0 | | | | |
| Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | 1 | | | | |
| Gewicht senken, Hüfte raus (`DropWeight`) | 0 | | | | |
| Unterhaken und von der Wand wegdrehen (`Underhook`) | 1 | | | | |
| Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | 0 | | | | |
| Wegstossen (ohne Training) (`PushOff`) | 0 | | | | |
| Hüftwurf (O-Goshi) (`HipThrow`) | 2 | | | | |
| Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | 1 | | | | |
| Hüftflucht (Shrimp) (`HipEscape`) | 1 | | | | |
| Tritt aus der Rückenlage gegen den stehenden Gegner (`UpKick`) | 1 | | | | |
| Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | 2 | | | | |
| Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | 1 | | | | |
| Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | 1 | | | | |
| Kimura-Griff an der Hand gegen die Umklammerung (`KimuraBearHug`) | 2 | | | | |
| Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | 1 | | | | |
| Einzelbeinangriff (Single-Leg-Takedown) (`SingleLeg`) | 2 | | | | |
| *Fehlt eine wichtige Technik? Bitte hier eintragen:* | | | | | |

### Ju-Jutsu

| Technik | Modell: Komplexität | Ihre Komplexität (0/1/2) | Wirkung gegen 1.5× schwereren Angreifer (1–5) | Gelingt unter Stress? (1–5) | Kommentar |
|---|:---:|:---:|:---:|:---:|---|
| Handballenstoss ins Gesicht (`PalmStrike`) | 0 | | | | |
| Ellbogenschlag (auch nach hinten) (`Elbow`) | 0 | | | | |
| Kniestoss in Leiste/Körper (`KneeGroin`) | 0 | | | | |
| Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | 1 | | | | |
| Griff am Daumen lösen (`GripReleaseThumb`) | 0 | | | | |
| Handgelenkhebel mit Wurf (Kote-Gaeshi) (`WristLock`) | 2 | | | | |
| Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | 1 | | | | |
| Gewicht senken, Hüfte raus (`DropWeight`) | 0 | | | | |
| Wegstossen (ohne Training) (`PushOff`) | 0 | | | | |
| Hüftwurf (O-Goshi) (`HipThrow`) | 2 | | | | |
| Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | 1 | | | | |
| Finger in die Augen (`EyePoke`) | 0 | | | | |
| Tritt in die Hoden (`GroinKick`) | 0 | | | | |
| Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | 1 | | | | |
| Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | 0 | | | | |
| Tritt aus der Rückenlage gegen den stehenden Gegner (`UpKick`) | 1 | | | | |
| Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | 2 | | | | |
| Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners (`SeoiNage`) | 2 | | | | |
| Arm über den Ellbogen nach unten führen (Ikkyo) (`IkkyoArm`) | 2 | | | | |
| Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage) (`ShihoNage`) | 2 | | | | |
| Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | 1 | | | | |
| Handgelenk nach innen beugen, Schmerz zwingt in die Knie (Nikyo) (`Nikyo`) | 2 | | | | |
| *Fehlt eine wichtige Technik? Bitte hier eintragen:* | | | | | |

### Judo

| Technik | Modell: Komplexität | Ihre Komplexität (0/1/2) | Wirkung gegen 1.5× schwereren Angreifer (1–5) | Gelingt unter Stress? (1–5) | Kommentar |
|---|:---:|:---:|:---:|:---:|---|
| Griff am Daumen lösen (`GripReleaseThumb`) | 0 | | | | |
| Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | 1 | | | | |
| Gewicht senken, Hüfte raus (`DropWeight`) | 0 | | | | |
| Unterhaken und von der Wand wegdrehen (`Underhook`) | 1 | | | | |
| Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | 0 | | | | |
| Wegstossen (ohne Training) (`PushOff`) | 0 | | | | |
| Hüftwurf (O-Goshi) (`HipThrow`) | 2 | | | | |
| Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | 1 | | | | |
| Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | 2 | | | | |
| Grosse Innensichel (O-Uchi-Gari) (`OuchiGari`) | 2 | | | | |
| Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners (`SeoiNage`) | 2 | | | | |
| Fussfeger im richtigen Moment (De-Ashi-Barai) (`FootSweep`) | 2 | | | | |
| Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | 1 | | | | |
| Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | 1 | | | | |
| Innenschenkelwurf (Uchi-Mata) (`UchiMata`) | 2 | | | | |
| *Fehlt eine wichtige Technik? Bitte hier eintragen:* | | | | | |

### Ringen

| Technik | Modell: Komplexität | Ihre Komplexität (0/1/2) | Wirkung gegen 1.5× schwereren Angreifer (1–5) | Gelingt unter Stress? (1–5) | Kommentar |
|---|:---:|:---:|:---:|:---:|---|
| Griff am Daumen lösen (`GripReleaseThumb`) | 0 | | | | |
| Gewicht senken, Hüfte raus (`DropWeight`) | 0 | | | | |
| Unterhaken und von der Wand wegdrehen (`Underhook`) | 1 | | | | |
| Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | 0 | | | | |
| Wegstossen (ohne Training) (`PushOff`) | 0 | | | | |
| Hüftwurf (O-Goshi) (`HipThrow`) | 2 | | | | |
| Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | 1 | | | | |
| Hüftflucht (Shrimp) (`HipEscape`) | 1 | | | | |
| Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | 2 | | | | |
| Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | 1 | | | | |
| Umsteiger aus der Umklammerung: Hüfte raus, hinter den Gegner (Switch) (`StandingSwitch`) | 2 | | | | |
| Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | 1 | | | | |
| Einzelbeinangriff (Single-Leg-Takedown) (`SingleLeg`) | 2 | | | | |
| *Fehlt eine wichtige Technik? Bitte hier eintragen:* | | | | | |

### Aikido

| Technik | Modell: Komplexität | Ihre Komplexität (0/1/2) | Wirkung gegen 1.5× schwereren Angreifer (1–5) | Gelingt unter Stress? (1–5) | Kommentar |
|---|:---:|:---:|:---:|:---:|---|
| Griff am Daumen lösen (`GripReleaseThumb`) | 0 | | | | |
| Handgelenkhebel mit Wurf (Kote-Gaeshi) (`WristLock`) | 2 | | | | |
| Wegstossen (ohne Training) (`PushOff`) | 0 | | | | |
| Hüftwurf (O-Goshi) (`HipThrow`) | 2 | | | | |
| Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | 1 | | | | |
| Arm über den Ellbogen nach unten führen (Ikkyo) (`IkkyoArm`) | 2 | | | | |
| Eingangswurf: hinter den Gegner treten und umlenken (Irimi-Nage) (`IriminNage`) | 2 | | | | |
| Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage) (`ShihoNage`) | 2 | | | | |
| Handgelenk nach innen beugen, Schmerz zwingt in die Knie (Nikyo) (`Nikyo`) | 2 | | | | |
| Atemwurf: Schwung des Gegners aufnehmen und umlenken (Kokyu-Nage) (`KokyuNage`) | 2 | | | | |
| *Fehlt eine wichtige Technik? Bitte hier eintragen:* | | | | | |

### Krav Maga

| Technik | Modell: Komplexität | Ihre Komplexität (0/1/2) | Wirkung gegen 1.5× schwereren Angreifer (1–5) | Gelingt unter Stress? (1–5) | Kommentar |
|---|:---:|:---:|:---:|:---:|---|
| Handballenstoss ins Gesicht (`PalmStrike`) | 0 | | | | |
| Gerade Schläge (Jab, Cross) (`JabCross`) | 1 | | | | |
| Hammerfaust, auch von unten (`HammerFist`) | 0 | | | | |
| Ellbogenschlag (auch nach hinten) (`Elbow`) | 0 | | | | |
| Kniestoss in Leiste/Körper (`KneeGroin`) | 0 | | | | |
| Schlag auf Nase/Gesicht (`FaceStrike`) | 0 | | | | |
| Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | 1 | | | | |
| Frontaltritt / Teep (stösst weg) (`FrontKick`) | 1 | | | | |
| Griff am Daumen lösen (`GripReleaseThumb`) | 0 | | | | |
| Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | 1 | | | | |
| Gewicht senken, Hüfte raus (`DropWeight`) | 0 | | | | |
| Wegstossen (ohne Training) (`PushOff`) | 0 | | | | |
| Finger in die Augen (`EyePoke`) | 0 | | | | |
| Tritt in die Hoden (`GroinKick`) | 0 | | | | |
| Kopfstoss (nach vorne oder hinten) (`Headbutt`) | 0 | | | | |
| Haken zum Kopf (`Hook`) | 1 | | | | |
| Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | 1 | | | | |
| Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | 0 | | | | |
| Tritt aus der Rückenlage gegen den stehenden Gegner (`UpKick`) | 1 | | | | |
| Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | 1 | | | | |
| Würgegriff: Arm hoch, unter dem Griff wegdrehen (360°-Befreiung) (`ChokeSpinOut`) | 1 | | | | |
| *Fehlt eine wichtige Technik? Bitte hier eintragen:* | | | | | |

### Wing Tsun

| Technik | Modell: Komplexität | Ihre Komplexität (0/1/2) | Wirkung gegen 1.5× schwereren Angreifer (1–5) | Gelingt unter Stress? (1–5) | Kommentar |
|---|:---:|:---:|:---:|:---:|---|
| Handballenstoss ins Gesicht (`PalmStrike`) | 0 | | | | |
| Gerade Schläge (Jab, Cross) (`JabCross`) | 1 | | | | |
| Ellbogenschlag (auch nach hinten) (`Elbow`) | 0 | | | | |
| Schlag auf Nase/Gesicht (`FaceStrike`) | 0 | | | | |
| Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | 1 | | | | |
| Griff am Daumen lösen (`GripReleaseThumb`) | 0 | | | | |
| Wegstossen (ohne Training) (`PushOff`) | 0 | | | | |
| Finger in die Augen (`EyePoke`) | 0 | | | | |
| Tritt in die Hoden (`GroinKick`) | 0 | | | | |
| Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | 1 | | | | |
| Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | 0 | | | | |
| Arm des Gegners wegschlagen und kontrollieren (Pak Sao / Lap Sao) (`ChiSaoTrap`) | 2 | | | | |
| *Fehlt eine wichtige Technik? Bitte hier eintragen:* | | | | | |

### MMA

| Technik | Modell: Komplexität | Ihre Komplexität (0/1/2) | Wirkung gegen 1.5× schwereren Angreifer (1–5) | Gelingt unter Stress? (1–5) | Kommentar |
|---|:---:|:---:|:---:|:---:|---|
| Gerade Schläge (Jab, Cross) (`JabCross`) | 1 | | | | |
| Ellbogenschlag (auch nach hinten) (`Elbow`) | 0 | | | | |
| Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | 1 | | | | |
| Frontaltritt / Teep (stösst weg) (`FrontKick`) | 1 | | | | |
| Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | 1 | | | | |
| Griff am Daumen lösen (`GripReleaseThumb`) | 0 | | | | |
| Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | 1 | | | | |
| Gewicht senken, Hüfte raus (`DropWeight`) | 0 | | | | |
| Unterhaken und von der Wand wegdrehen (`Underhook`) | 1 | | | | |
| Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | 0 | | | | |
| Wegstossen (ohne Training) (`PushOff`) | 0 | | | | |
| Hüftwurf (O-Goshi) (`HipThrow`) | 2 | | | | |
| Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | 1 | | | | |
| Hüftflucht (Shrimp) (`HipEscape`) | 1 | | | | |
| Haken zum Kopf (`Hook`) | 1 | | | | |
| Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | 1 | | | | |
| Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | 1 | | | | |
| Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) | 1 | | | | |
| Tritt aus der Rückenlage gegen den stehenden Gegner (`UpKick`) | 1 | | | | |
| Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | 2 | | | | |
| Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | 2 | | | | |
| Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | 1 | | | | |
| Umsteiger aus der Umklammerung: Hüfte raus, hinter den Gegner (Switch) (`StandingSwitch`) | 2 | | | | |
| Kimura-Griff an der Hand gegen die Umklammerung (`KimuraBearHug`) | 2 | | | | |
| Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | 1 | | | | |
| Schlag abtauchen und gleichzeitig kontern (Slip & Counter) (`SlipCounter`) | 2 | | | | |
| Einzelbeinangriff (Single-Leg-Takedown) (`SingleLeg`) | 2 | | | | |
| *Fehlt eine wichtige Technik? Bitte hier eintragen:* | | | | | |

