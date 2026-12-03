# Wirksamkeit der Techniken pro Kampfstil

*Automatisch erzeugt mit `mono simcheck.exe techniques 1.5 300 docs/TECHNIKEN.md` (TechniqueRanking.cs). Nicht von Hand ändern.*

Die grössere Person ist 1.5-mal so schwer. 300 Episoden pro Stil, Technik und Szenario, Modell = Standard (nicht kalibriert), Technik-Katalog = voll, Stärken und Verteidigung pro Stil = an.

**So ist es gerechnet:** Die kleinere Person setzt in jeder Lage, in der es geht, *nur diese eine Technik* ein und flieht sonst. Verglichen wird mit reinem Fliehen ohne Technik (gleiche Zufallszahlen). **Nutzen** = Unterschied der Fluchtquote in Prozentpunkten, gemittelt über die Szenarien, in denen die Technik zum Einsatz kam. So zeigt sich der Beitrag jeder Technik für sich allein. Kombinationen, wie sie der trainierte Agent lernt, sind meist noch besser. Seine Rangliste steht im StatsHUD (Tab «Techniken», Spalte «entscheidend»).

**Wichtig:** Alle Kennzahlen der Techniken sind Modellannahmen (docs/MODELL.md). Die Rangliste zeigt, was *im Modell* wirkt, und ist kein Beweis für die echte Welt.

## Beste Technik pro Stil

| Stil | beste Technik | Nutzen | stärkstes Szenario | zweitbeste |
|---|---|---:|---|---|
| Untrainiert | Wegstossen (ohne Training) (`PushOff`) | +17.8 | Handgelenk (+49.3) | Hammerfaust, auch von unten (`HammerFist`) (+0.0) |
| Boxen | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +75.8 | Handgelenk (+83.7) | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) (+63.0) |
| Kickboxen | Kniestoss in Leiste/Körper (`KneeGroin`) | +93.9 | Handgelenk (+98.7) | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) (+73.4) |
| Muay Thai | Kniestoss in Leiste/Körper (`KneeGroin`) | +96.8 | Handgelenk (+99.7) | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) (+88.2) |
| Karate | Handballenstoss ins Gesicht (`PalmStrike`) | +76.2 | Handgelenk (+81.7) | Ellbogenschlag (auch nach hinten) (`Elbow`) (+47.5) |
| Taekwondo | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +34.7 | Ecke (Schläge) (+34.7) | Frontaltritt / Teep (stösst weg) (`FrontKick`) (+24.2) |
| BJJ | Gewicht senken, Hüfte raus (`DropWeight`) | +59.0 | Umklammerung (+59.0) | Griff am Daumen lösen (`GripReleaseThumb`) (+46.3) |
| Ju-Jutsu | Kniestoss in Leiste/Körper (`KneeGroin`) | +95.5 | Handgelenk (+99.7) | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) (+91.6) |
| Judo | Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners (`SeoiNage`) | +85.6 | Handgelenk (+94.7) | Innenschenkelwurf (Uchi-Mata) (`UchiMata`) (+84.0) |
| Ringen | Gewicht senken, Hüfte raus (`DropWeight`) | +64.3 | Umklammerung (+64.3) | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) (+41.1) |
| Aikido | Griff am Daumen lösen (`GripReleaseThumb`) | +51.3 | Handgelenk (+51.3) | Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage) (`ShihoNage`) (+42.0) |
| Krav Maga | Kniestoss in Leiste/Körper (`KneeGroin`) | +96.1 | Handgelenk (+100.0) | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) (+92.5) |
| Wing Tsun | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | +92.5 | Handgelenk (+98.0) | Handballenstoss ins Gesicht (`PalmStrike`) (+83.1) |
| MMA | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) | +89.7 | Handgelenk (+94.3) | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) (+74.8) |

## Stärken und Verteidigung pro Stil (Annahmen, docs/MODELL.md 3b)

Stufe 0 = kein Schwerpunkt, 1 = trainiert, 2 = Kernkompetenz. Pro Stufe +0.25 Logit Trefferquote und +10 % Wirkung. Verteidigung: weniger Treffer des Angreifers (Prozentpunkte), seltener zu Boden gebracht / gepackt (Prozent).

| Stil | Schläge | Offene Hand | Clinch (Knie, Ellbogen) | Tritte | Würfe | Hebel | Befreiungen | Boden | Schläge abwehren | am Boden | Takedown-Abwehr | Griff-Abwehr |
|---|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|---:|---:|---:|---:|
| Untrainiert | · | · | · | · | · | · | · | · | 0 % | 0 % | 0 % | 0 % |
| Boxen | 2 | · | · | · | · | · | · | · | 10 % | 0 % | 0 % | 0 % |
| Kickboxen | 2 | · | 1 | 2 | · | · | · | · | 8 % | 0 % | 10 % | 0 % |
| Muay Thai | 1 | · | 2 | 2 | 1 | · | 1 | · | 7 % | 0 % | 20 % | 5 % |
| Karate | 2 | 1 | 1 | 2 | · | · | · | · | 5 % | 0 % | 0 % | 0 % |
| Taekwondo | 1 | · | · | 2 | · | · | · | · | 4 % | 0 % | 0 % | 0 % |
| BJJ | · | · | · | · | 1 | 1 | 2 | 2 | 0 % | 12 % | 30 % | 10 % |
| Ju-Jutsu | · | 1 | 1 | 1 | 1 | 2 | 2 | 1 | 3 % | 4 % | 20 % | 10 % |
| Judo | · | · | · | · | 2 | 1 | 1 | 1 | 0 % | 6 % | 45 % | 15 % |
| Ringen | · | · | · | · | 2 | · | 2 | 1 | 0 % | 6 % | 50 % | 15 % |
| Aikido | · | 1 | · | · | 1 | 2 | 1 | · | 0 % | 0 % | 10 % | 15 % |
| Krav Maga | 1 | 2 | 2 | 1 | · | · | 1 | · | 5 % | 0 % | 0 % | 10 % |
| Wing Tsun | 2 | 2 | 1 | 1 | · | · | 1 | · | 5 % | 0 % | 0 % | 10 % |
| MMA | 1 | · | 2 | 1 | 2 | 1 | 1 | 2 | 7 % | 8 % | 40 % | 10 % |

## Untrainiert

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Wegstossen (ohne Training) (`PushOff`) | +17.8 | Handgelenk (+49.3) | 94 % | 5 % |  |
| 2 | Hammerfaust, auch von unten (`HammerFist`) | +0.0 | Handgelenk (+0.0) | 51 % | 1 % |  |

## Boxen

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +75.8 | Handgelenk (+83.7) | 61 % | 1 % | ✓ |
| 2 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +63.0 | Ecke (Schläge) (+66.0) | 54 % | 1 % | ✓ |
| 3 | Haken zum Kopf (`Hook`) | +44.8 | Handgelenk (+68.7) | 53 % | 1 % | ✓ |
| 4 | Gerade Schläge (Jab, Cross) (`JabCross`) | +29.1 | Würgen (+39.3) | 62 % | 1 % |  |
| 5 | Wegstossen (ohne Training) (`PushOff`) | +16.3 | Handgelenk (+45.7) | 94 % | 5 % |  |
| 6 | Schlag abtauchen und gleichzeitig kontern (Slip & Counter) (`SlipCounter`) | +1.0 | Ecke (Schläge) (+1.0) | 53 % | 0 % | ✓ |
| 7 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.0 | Handgelenk (+0.0) | 94 % | 5 % |  |

## Kickboxen

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +93.9 | Handgelenk (+98.7) | 60 % | 40 % |  |
| 2 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +73.4 | Handgelenk (+82.7) | 61 % | 1 % | ✓ |
| 3 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +67.7 | Handgelenk (+68.0) | 54 % | 1 % | ✓ |
| 4 | Haken zum Kopf (`Hook`) | +44.1 | Handgelenk (+59.7) | 53 % | 1 % | ✓ |
| 5 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +35.0 | Ecke (Schläge) (+35.0) | 47 % | 0 % | ✓ |
| 6 | Gerade Schläge (Jab, Cross) (`JabCross`) | +27.6 | Würgen (+37.3) | 61 % | 1 % |  |
| 7 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +23.2 | Handgelenk (+30.3) | 59 % | 0 % |  |
| 8 | Wegstossen (ohne Training) (`PushOff`) | +16.1 | Handgelenk (+42.7) | 94 % | 5 % |  |
| 9 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +4.5 | Umklammerung (+10.0) | 54 % | 0 % |  |
| 10 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +1.0 | Ecke (Schläge) (+1.0) | 54 % | 0 % |  |
| 11 | Schlag abtauchen und gleichzeitig kontern (Slip & Counter) (`SlipCounter`) | +1.0 | Ecke (Schläge) (+1.0) | 55 % | 0 % | ✓ |

## Muay Thai

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +96.8 | Handgelenk (+99.7) | 67 % | 43 % |  |
| 2 | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) | +88.2 | Handgelenk (+95.0) | 75 % | 24 % | ✓ |
| 3 | Feger aus dem Clinch (Muay-Thai-Dump) (`ClinchSweep`) | +74.3 | Würgen (+78.0) | 48 % | 21 % | ✓ |
| 4 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +68.8 | Ecke (Schläge) (+71.3) | 54 % | 1 % | ✓ |
| 5 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +62.5 | Ecke (Schläge) (+67.0) | 47 % | 1 % | ✓ |
| 6 | Haken zum Kopf (`Hook`) | +52.8 | Handgelenk (+71.7) | 48 % | 1 % | ✓ |
| 7 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +52.7 | Umklammerung (+81.7) | 79 % | 5 % |  |
| 8 | Gerade Schläge (Jab, Cross) (`JabCross`) | +46.8 | Würgen (+52.7) | 59 % | 1 % |  |
| 9 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +31.3 | Ecke (Schläge) (+31.3) | 47 % | 0 % | ✓ |
| 10 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +22.5 | Handgelenk (+28.0) | 59 % | 0 % |  |
| 11 | Wegstossen (ohne Training) (`PushOff`) | +17.4 | Handgelenk (+48.0) | 94 % | 5 % |  |
| 12 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +0.7 | Ecke (Schläge) (+0.7) | 54 % | 0 % |  |
| 13 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.1 | Wand (+0.3) | 91 % | 7 % |  |
| 14 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.1 | Boden (Mount) (+0.3) | 95 % | 5 % |  |

## Karate

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Handballenstoss ins Gesicht (`PalmStrike`) | +76.2 | Handgelenk (+81.7) | 72 % | 1 % |  |
| 2 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +47.5 | Umklammerung (+74.0) | 74 % | 4 % |  |
| 3 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +32.3 | Ecke (Schläge) (+32.3) | 48 % | 0 % | ✓ |
| 4 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +25.0 | Handgelenk (+32.3) | 61 % | 0 % |  |
| 5 | Axttritt: Bein hoch, Ferse von oben auf Kopf/Schlüsselbein (Naeryo Chagi / Kakato-Otoshi) (`AxeKick`) | +22.3 | Ecke (Schläge) (+22.3) | 46 % | 0 % | ✓ |
| 6 | Seitwärtstritt (Yop Chagi / Yoko-Geri) (`SideKick`) | +18.0 | Ecke (Schläge) (+18.0) | 51 % | 0 % |  |
| 7 | Wegstossen (ohne Training) (`PushOff`) | +17.4 | Handgelenk (+49.0) | 94 % | 5 % |  |
| 8 | Drehtritt rückwärts mit der Ferse (Ushiro-Mawashi-Geri / Dwit Huryeo Chagi) (`SpinningBackKick`) | +16.7 | Ecke (Schläge) (+16.7) | 40 % | 0 % | ✓ |
| 9 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +6.0 | Handgelenk (+12.0) | 54 % | 0 % |  |
| 10 | Fussfeger im richtigen Moment (De-Ashi-Barai) (`FootSweep`) | +4.9 | Handgelenk (+8.3) | 37 % | 3 % | ✓ |
| 11 | Karate-Fauststoss (Gyaku-Zuki) mit Hüfteinsatz (`ReversePunch`) | +0.0 | Handgelenk (+0.0) | 63 % | 1 % |  |
| 12 | Hammerfaust, auch von unten (`HammerFist`) | +0.0 | Handgelenk (+0.0) | 57 % | 1 % |  |
| 13 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 54 % | 0 % | ✓ |

## Taekwondo

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +34.7 | Ecke (Schläge) (+34.7) | 47 % | 0 % | ✓ |
| 2 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +24.2 | Handgelenk (+29.7) | 60 % | 0 % |  |
| 3 | Axttritt: Bein hoch, Ferse von oben auf Kopf/Schlüsselbein (Naeryo Chagi / Kakato-Otoshi) (`AxeKick`) | +21.7 | Ecke (Schläge) (+21.7) | 45 % | 0 % | ✓ |
| 4 | Seitwärtstritt (Yop Chagi / Yoko-Geri) (`SideKick`) | +19.0 | Ecke (Schläge) (+19.0) | 51 % | 0 % |  |
| 5 | Drehtritt rückwärts mit der Ferse (Ushiro-Mawashi-Geri / Dwit Huryeo Chagi) (`SpinningBackKick`) | +15.3 | Ecke (Schläge) (+15.3) | 38 % | 0 % | ✓ |
| 6 | Wegstossen (ohne Training) (`PushOff`) | +14.8 | Handgelenk (+42.7) | 94 % | 4 % |  |
| 7 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +4.4 | Handgelenk (+8.0) | 55 % | 0 % |  |
| 8 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +2.0 | Ecke (Schläge) (+2.0) | 54 % | 0 % |  |
| 9 | Karate-Fauststoss (Gyaku-Zuki) mit Hüfteinsatz (`ReversePunch`) | +0.0 | Handgelenk (+0.0) | 59 % | 1 % |  |

## BJJ

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Gewicht senken, Hüfte raus (`DropWeight`) | +59.0 | Umklammerung (+59.0) | 83 % | 13 % |  |
| 2 | Griff am Daumen lösen (`GripReleaseThumb`) | +46.3 | Handgelenk (+46.3) | 87 % | 26 % |  |
| 3 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +43.2 | Umklammerung (+99.3) | 63 % | 51 % |  |
| 4 | Kimura-Griff an der Hand gegen die Umklammerung (`KimuraBearHug`) | +40.3 | Umklammerung (+40.3) | 91 % | 17 % | ✓ |
| 5 | Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | +22.4 | Umklammerung (+74.0) | 92 % | 22 % | ✓ |
| 6 | Wegstossen (ohne Training) (`PushOff`) | +20.3 | Handgelenk (+57.0) | 95 % | 6 % |  |
| 7 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +15.2 | Handgelenk (+39.7) | 95 % | 20 % | ✓ |
| 8 | Einzelbeinangriff (Single-Leg-Takedown) (`SingleLeg`) | +11.1 | Handgelenk (+17.0) | 47 % | 4 % | ✓ |
| 9 | Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | +7.6 | Handgelenk (+10.3) | 42 % | 5 % | ✓ |
| 10 | Hüftwurf (O-Goshi) (`HipThrow`) | +5.2 | Handgelenk (+8.3) | 41 % | 6 % |  |
| 11 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.3 | Wand (+1.3) | 92 % | 8 % |  |
| 12 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.1 | Umklammerung (+0.3) | 95 % | 5 % |  |
| 13 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +0.0 | Würgen (+0.0) | 96 % | 19 % |  |
| 14 | Hüftflucht (Shrimp) (`HipEscape`) | +0.0 | Handgelenk (+0.0) | 95 % | 10 % |  |
| 15 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 94 % | 17 % | ✓ |

## Ju-Jutsu

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +95.5 | Handgelenk (+99.7) | 63 % | 40 % |  |
| 2 | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | +91.6 | Handgelenk (+96.7) | 42 % | 2 % | ✓ |
| 3 | Handballenstoss ins Gesicht (`PalmStrike`) | +80.0 | Handgelenk (+89.0) | 71 % | 2 % |  |
| 4 | Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners (`SeoiNage`) | +76.3 | Handgelenk (+85.0) | 42 % | 31 % | ✓ |
| 5 | Tritt in die Hoden (`GroinKick`) | +68.9 | Würgen (+78.0) | 52 % | 2 % |  |
| 6 | Gewicht senken, Hüfte raus (`DropWeight`) | +58.7 | Umklammerung (+58.7) | 82 % | 14 % |  |
| 7 | Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | +49.1 | Ecke (Schläge) (+82.7) | 43 % | 8 % | ✓ |
| 8 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +47.1 | Umklammerung (+79.7) | 75 % | 5 % |  |
| 9 | Griff am Daumen lösen (`GripReleaseThumb`) | +46.3 | Handgelenk (+46.3) | 86 % | 26 % |  |
| 10 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +43.9 | Boden (Mount) (+97.0) | 57 % | 40 % |  |
| 11 | Arm über den Ellbogen nach unten führen (Ikkyo) (`IkkyoArm`) | +43.1 | Handgelenk (+59.3) | 59 % | 23 % | ✓ |
| 12 | Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage) (`ShihoNage`) | +37.7 | Handgelenk (+37.7) | 47 % | 26 % | ✓ |
| 13 | Handgelenkhebel mit Wurf (Kote-Gaeshi) (`WristLock`) | +31.2 | Handgelenk (+52.0) | 62 % | 20 % |  |
| 14 | Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | +21.5 | Umklammerung (+68.0) | 92 % | 22 % | ✓ |
| 15 | Wegstossen (ohne Training) (`PushOff`) | +20.8 | Handgelenk (+55.3) | 95 % | 6 % |  |
| 16 | Handgelenk nach innen beugen, Schmerz zwingt in die Knie (Nikyo) (`Nikyo`) | +13.2 | Handgelenk (+24.0) | 64 % | 20 % | ✓ |
| 17 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +7.5 | Umklammerung (+14.7) | 49 % | 0 % |  |
| 18 | Hüftwurf (O-Goshi) (`HipThrow`) | +5.3 | Handgelenk (+7.0) | 41 % | 6 % |  |
| 19 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +0.0 | Würgen (+0.0) | 95 % | 21 % |  |
| 20 | Finger in die Augen (`EyePoke`) | +0.0 | Handgelenk (+0.0) | 34 % | 2 % |  |
| 21 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 53 % | 0 % | ✓ |

## Judo

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners (`SeoiNage`) | +85.6 | Handgelenk (+94.7) | 48 % | 41 % | ✓ |
| 2 | Innenschenkelwurf (Uchi-Mata) (`UchiMata`) | +84.0 | Handgelenk (+93.3) | 47 % | 37 % | ✓ |
| 3 | Grosse Innensichel (O-Uchi-Gari) (`OuchiGari`) | +75.3 | Ecke (Schläge) (+91.3) | 55 % | 8 % | ✓ |
| 4 | Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | +59.3 | Ecke (Schläge) (+92.7) | 48 % | 9 % | ✓ |
| 5 | Gewicht senken, Hüfte raus (`DropWeight`) | +55.0 | Umklammerung (+55.0) | 82 % | 11 % |  |
| 6 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +41.5 | Boden (Mount) (+99.0) | 57 % | 39 % |  |
| 7 | Griff am Daumen lösen (`GripReleaseThumb`) | +40.0 | Handgelenk (+40.0) | 84 % | 27 % |  |
| 8 | Fussfeger im richtigen Moment (De-Ashi-Barai) (`FootSweep`) | +30.9 | Handgelenk (+47.0) | 48 % | 3 % | ✓ |
| 9 | Wegstossen (ohne Training) (`PushOff`) | +18.9 | Handgelenk (+52.3) | 95 % | 5 % |  |
| 10 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +13.9 | Handgelenk (+32.3) | 96 % | 19 % | ✓ |
| 11 | Hüftwurf (O-Goshi) (`HipThrow`) | +11.8 | Handgelenk (+19.3) | 47 % | 6 % |  |
| 12 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.3 | Wand (+1.0) | 93 % | 7 % |  |
| 13 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +0.0 | Würgen (+0.0) | 96 % | 16 % |  |
| 14 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.0 | Handgelenk (+0.0) | 96 % | 5 % |  |
| 15 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 94 % | 15 % | ✓ |

## Ringen

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Gewicht senken, Hüfte raus (`DropWeight`) | +64.3 | Umklammerung (+64.3) | 84 % | 13 % |  |
| 2 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +41.1 | Boden (Mount) (+98.3) | 57 % | 40 % |  |
| 3 | Griff am Daumen lösen (`GripReleaseThumb`) | +40.0 | Handgelenk (+40.0) | 87 % | 25 % |  |
| 4 | Umsteiger aus der Umklammerung: Hüfte raus, hinter den Gegner (Switch) (`StandingSwitch`) | +29.7 | Umklammerung (+29.7) | 92 % | 14 % | ✓ |
| 5 | Wegstossen (ohne Training) (`PushOff`) | +20.1 | Handgelenk (+55.0) | 95 % | 5 % |  |
| 6 | Einzelbeinangriff (Single-Leg-Takedown) (`SingleLeg`) | +15.7 | Handgelenk (+21.0) | 51 % | 4 % | ✓ |
| 7 | Hüftwurf (O-Goshi) (`HipThrow`) | +13.4 | Handgelenk (+23.7) | 47 % | 6 % |  |
| 8 | Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | +13.3 | Handgelenk (+21.7) | 47 % | 5 % | ✓ |
| 9 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +13.0 | Handgelenk (+31.7) | 97 % | 20 % | ✓ |
| 10 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.3 | Wand (+0.7) | 94 % | 8 % |  |
| 11 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.0 | Handgelenk (+0.0) | 96 % | 5 % |  |
| 12 | Hüftflucht (Shrimp) (`HipEscape`) | +0.0 | Handgelenk (+0.0) | 95 % | 10 % |  |
| 13 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 94 % | 14 % | ✓ |

## Aikido

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Griff am Daumen lösen (`GripReleaseThumb`) | +51.3 | Handgelenk (+51.3) | 88 % | 28 % |  |
| 2 | Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage) (`ShihoNage`) | +42.0 | Handgelenk (+42.0) | 47 % | 26 % | ✓ |
| 3 | Arm über den Ellbogen nach unten führen (Ikkyo) (`IkkyoArm`) | +40.0 | Handgelenk (+59.0) | 61 % | 25 % | ✓ |
| 4 | Handgelenkhebel mit Wurf (Kote-Gaeshi) (`WristLock`) | +28.1 | Handgelenk (+48.0) | 61 % | 20 % |  |
| 5 | Wegstossen (ohne Training) (`PushOff`) | +19.8 | Handgelenk (+54.0) | 94 % | 5 % |  |
| 6 | Handgelenk nach innen beugen, Schmerz zwingt in die Knie (Nikyo) (`Nikyo`) | +11.1 | Handgelenk (+20.3) | 63 % | 21 % | ✓ |
| 7 | Hüftwurf (O-Goshi) (`HipThrow`) | +5.2 | Handgelenk (+7.7) | 41 % | 6 % |  |
| 8 | Atemwurf: Schwung des Gegners aufnehmen und umlenken (Kokyu-Nage) (`KokyuNage`) | +1.8 | Handgelenk (+3.0) | 41 % | 4 % | ✓ |
| 9 | Eingangswurf: hinter den Gegner treten und umlenken (Irimi-Nage) (`IriminNage`) | +0.5 | Handgelenk (+1.0) | 41 % | 2 % | ✓ |
| 10 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 53 % | 0 % | ✓ |

## Krav Maga

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +96.1 | Handgelenk (+100.0) | 67 % | 45 % |  |
| 2 | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | +92.5 | Handgelenk (+97.3) | 48 % | 2 % | ✓ |
| 3 | Handballenstoss ins Gesicht (`PalmStrike`) | +82.8 | Ecke (Schläge) (+91.3) | 77 % | 1 % |  |
| 4 | Tritt in die Hoden (`GroinKick`) | +67.3 | Würgen (+76.7) | 51 % | 2 % |  |
| 5 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +60.8 | Ecke (Schläge) (+66.3) | 49 % | 1 % | ✓ |
| 6 | Kopfstoss (nach vorne oder hinten) (`Headbutt`) | +59.7 | Umklammerung (+84.0) | 75 % | 11 % |  |
| 7 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +51.9 | Umklammerung (+74.7) | 79 % | 6 % |  |
| 8 | Gewicht senken, Hüfte raus (`DropWeight`) | +51.3 | Umklammerung (+51.3) | 83 % | 13 % |  |
| 9 | Haken zum Kopf (`Hook`) | +49.3 | Handgelenk (+67.0) | 49 % | 1 % | ✓ |
| 10 | Griff am Daumen lösen (`GripReleaseThumb`) | +49.0 | Handgelenk (+49.0) | 86 % | 27 % |  |
| 11 | Gerade Schläge (Jab, Cross) (`JabCross`) | +41.3 | Würgen (+45.0) | 59 % | 1 % |  |
| 12 | Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | +19.4 | Umklammerung (+59.0) | 91 % | 18 % | ✓ |
| 13 | Wegstossen (ohne Training) (`PushOff`) | +18.9 | Handgelenk (+52.3) | 94 % | 5 % |  |
| 14 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +13.0 | Handgelenk (+21.0) | 54 % | 0 % |  |
| 15 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +6.7 | Handgelenk (+11.3) | 50 % | 0 % |  |
| 16 | Hammerfaust, auch von unten (`HammerFist`) | +0.0 | Handgelenk (+0.0) | 54 % | 1 % |  |
| 17 | Schlag auf Nase/Gesicht (`FaceStrike`) | +0.0 | Handgelenk (+0.0) | 41 % | 2 % |  |
| 18 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +0.0 | Würgen (+0.0) | 93 % | 17 % |  |
| 19 | Finger in die Augen (`EyePoke`) | +0.0 | Handgelenk (+0.0) | 39 % | 2 % |  |
| 20 | Würgegriff: Arm hoch, unter dem Griff wegdrehen (360°-Befreiung) (`ChokeSpinOut`) | +0.0 | Würgen (+0.0) | 93 % | 22 % | ✓ |

## Wing Tsun

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | +92.5 | Handgelenk (+98.0) | 48 % | 2 % | ✓ |
| 2 | Handballenstoss ins Gesicht (`PalmStrike`) | +83.1 | Ecke (Schläge) (+90.7) | 77 % | 1 % |  |
| 3 | Tritt in die Hoden (`GroinKick`) | +66.6 | Würgen (+80.0) | 51 % | 2 % |  |
| 4 | Griff am Daumen lösen (`GripReleaseThumb`) | +49.0 | Handgelenk (+49.0) | 86 % | 29 % |  |
| 5 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +46.7 | Umklammerung (+74.3) | 73 % | 4 % |  |
| 6 | Gerade Schläge (Jab, Cross) (`JabCross`) | +28.8 | Würgen (+38.3) | 61 % | 1 % |  |
| 7 | Wegstossen (ohne Training) (`PushOff`) | +20.2 | Handgelenk (+54.7) | 94 % | 5 % |  |
| 8 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +7.6 | Handgelenk (+15.0) | 50 % | 0 % |  |
| 9 | Arm des Gegners wegschlagen und kontrollieren (Pak Sao / Lap Sao) (`ChiSaoTrap`) | +5.7 | Handgelenk (+20.7) | 95 % | 21 % | ✓ |
| 10 | Schlag auf Nase/Gesicht (`FaceStrike`) | +0.0 | Handgelenk (+0.0) | 47 % | 2 % |  |
| 11 | Finger in die Augen (`EyePoke`) | +0.0 | Handgelenk (+0.0) | 39 % | 2 % |  |
| 12 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 58 % | 0 % | ✓ |

## MMA

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) | +89.7 | Handgelenk (+94.3) | 76 % | 26 % | ✓ |
| 2 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +74.8 | Ecke (Schläge) (+79.7) | 54 % | 1 % | ✓ |
| 3 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +72.2 | Ecke (Schläge) (+75.7) | 48 % | 1 % | ✓ |
| 4 | Haken zum Kopf (`Hook`) | +60.1 | Handgelenk (+73.0) | 48 % | 1 % | ✓ |
| 5 | Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | +58.7 | Ecke (Schläge) (+91.3) | 48 % | 9 % | ✓ |
| 6 | Gewicht senken, Hüfte raus (`DropWeight`) | +55.3 | Umklammerung (+55.3) | 83 % | 12 % |  |
| 7 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +53.3 | Umklammerung (+81.0) | 79 % | 6 % |  |
| 8 | Gerade Schläge (Jab, Cross) (`JabCross`) | +51.5 | Wand (+55.7) | 59 % | 1 % |  |
| 9 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +42.0 | Boden (Mount) (+99.7) | 65 % | 52 % |  |
| 10 | Kimura-Griff an der Hand gegen die Umklammerung (`KimuraBearHug`) | +41.0 | Umklammerung (+41.0) | 92 % | 20 % | ✓ |
| 11 | Griff am Daumen lösen (`GripReleaseThumb`) | +40.3 | Handgelenk (+40.3) | 84 % | 23 % |  |
| 12 | Umsteiger aus der Umklammerung: Hüfte raus, hinter den Gegner (Switch) (`StandingSwitch`) | +32.7 | Umklammerung (+32.7) | 91 % | 16 % | ✓ |
| 13 | Wegstossen (ohne Training) (`PushOff`) | +20.7 | Handgelenk (+55.0) | 96 % | 5 % |  |
| 14 | Einzelbeinangriff (Single-Leg-Takedown) (`SingleLeg`) | +17.3 | Handgelenk (+26.7) | 51 % | 4 % | ✓ |
| 15 | Hüftwurf (O-Goshi) (`HipThrow`) | +14.0 | Handgelenk (+20.7) | 48 % | 6 % |  |
| 16 | Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | +13.8 | Handgelenk (+20.0) | 46 % | 5 % | ✓ |
| 17 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +13.0 | Handgelenk (+30.3) | 96 % | 19 % | ✓ |
| 18 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +12.3 | Handgelenk (+17.3) | 55 % | 0 % |  |
| 19 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +7.7 | Handgelenk (+14.3) | 49 % | 0 % |  |
| 20 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +1.3 | Ecke (Schläge) (+1.3) | 50 % | 0 % |  |
| 21 | Schlag abtauchen und gleichzeitig kontern (Slip & Counter) (`SlipCounter`) | +1.3 | Ecke (Schläge) (+1.3) | 52 % | 0 % | ✓ |
| 22 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.3 | Wand (+1.3) | 93 % | 7 % |  |
| 23 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +0.0 | Würgen (+0.0) | 97 % | 17 % |  |
| 24 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.0 | Handgelenk (+0.0) | 96 % | 5 % |  |
| 25 | Hüftflucht (Shrimp) (`HipEscape`) | +0.0 | Handgelenk (+0.0) | 95 % | 10 % |  |
| 26 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 94 % | 17 % | ✓ |

## Robustheit (Sensitivitätsanalyse)

12 Ziehungen, in jeder werden alle Kennzahlen jeder Technik (Trefferquote, Schaden, Betäubung, Griff lösen, Gleichgewicht, Abstand) zufällig um bis zu ±20 % verändert und die Stärken/Verteidigung pro Stil um bis zu ±50 %. 150 Episoden pro Zelle. **Gleiche beste Technik** = wie oft die Nummer 1 dieselbe bleibt, **unter den ersten zwei** = wie oft sie mindestens Platz 2 bleibt, **Rangkorrelation** = Spearman zwischen der Rangliste oben und der gestörten (1 = identische Reihenfolge).

| Stil | beste Technik (oben) | gleiche beste Technik | unter den ersten zwei | Rangkorrelation | andere Sieger |
|---|---|---:|---:|---:|---|
| Untrainiert | `PushOff` | 100 % | 100 % | 1.00 | – |
| Boxen | `BodyHook` | 92 % | 100 % | 0.96 | Uppercut (1×) |
| Kickboxen | `KneeGroin` | 100 % | 100 % | 0.94 | – |
| Muay Thai | `KneeGroin` | 100 % | 100 % | 0.96 | – |
| Karate | `PalmStrike` | 100 % | 100 % | 0.85 | – |
| Taekwondo | `RoundKickHead` | 50 % | 67 % | 0.71 | FrontKick (3×), KickKnee (2×), AxeKick (1×) |
| BJJ | `DropWeight` | 83 % | 100 % | 0.99 | GripReleaseThumb (2×) |
| Ju-Jutsu | `KneeGroin` | 92 % | 100 % | 0.96 | ThroatStrike (1×) |
| Judo | `SeoiNage` | 58 % | 83 % | 0.98 | OuchiGari (3×), UchiMata (2×) |
| Ringen | `DropWeight` | 83 % | 100 % | 0.95 | GripReleaseThumb (2×) |
| Aikido | `GripReleaseThumb` | 67 % | 100 % | 0.93 | WristLock (2×), IkkyoArm (2×) |
| Krav Maga | `KneeGroin` | 100 % | 100 % | 0.97 | – |
| Wing Tsun | `ThroatStrike` | 83 % | 100 % | 0.98 | PalmStrike (2×) |
| MMA | `ClinchKnee` | 83 % | 100 % | 0.96 | Uppercut (1×), BodyHook (1×) |

**Lesart:** Bleibt die beste Technik in den meisten Ziehungen dieselbe und ist die Rangkorrelation hoch (über 0.8), hängt das Ergebnis nicht an den genauen Zahlen, sondern an der Art der Technik. Wo die Sieger wechseln, liegen mehrere Techniken praktisch gleichauf und die Reihenfolge zwischen ihnen ist nicht belastbar.

