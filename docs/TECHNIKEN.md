# Wirksamkeit der Techniken pro Kampfstil

*Automatisch erzeugt mit `mono simcheck.exe techniques 1.5 300 docs/TECHNIKEN.md` (TechniqueRanking.cs). Nicht von Hand ändern.*

Die grössere Person ist 1.5-mal so schwer. 300 Episoden pro Stil, Technik und Szenario, Modell = Standard (nicht kalibriert), Technik-Katalog = voll, Stärken und Verteidigung pro Stil = an.

**So ist es gerechnet:** Die kleinere Person setzt in jeder Lage, in der es geht, *nur diese eine Technik* ein und flieht sonst. Verglichen wird mit reinem Fliehen ohne Technik (gleiche Zufallszahlen). **Nutzen** = Unterschied der Fluchtquote in Prozentpunkten, gemittelt über die Szenarien, in denen die Technik zum Einsatz kam. So zeigt sich der Beitrag jeder Technik für sich allein. Kombinationen, wie sie der trainierte Agent lernt, sind meist noch besser. Seine Rangliste steht im StatsHUD (Tab «Techniken», Spalte «entscheidend»).

**Wichtig:** Alle Kennzahlen der Techniken sind Modellannahmen (docs/MODELL.md). Die Rangliste zeigt, was *im Modell* wirkt, und ist kein Beweis für die echte Welt.

Realismus (docs/MODELL.md 3c): Schaden aus Kraftmessungen, Stress, Angreifer-Typen und Anpassung an wiederholte Techniken, Verletzungen, enge Gänge und Kleidungsgriffe; Erfahrung der kleineren Person: Experte.

## Beste Technik pro Stil

| Stil | beste Technik | Nutzen | stärkstes Szenario | zweitbeste |
|---|---|---:|---|---|
| Untrainiert | Wegstossen (ohne Training) (`PushOff`) | +15.4 | Handgelenk (+44.0) | Hammerfaust, auch von unten (`HammerFist`) (+0.0) |
| Boxen | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +52.4 | Handgelenk (+63.0) | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) (+45.8) |
| Kickboxen | Kniestoss in Leiste/Körper (`KneeGroin`) | +88.4 | Handgelenk (+97.7) | Frontaltritt / Teep (stösst weg) (`FrontKick`) (+63.8) |
| Muay Thai | Kniestoss in Leiste/Körper (`KneeGroin`) | +90.9 | Handgelenk (+100.0) | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) (+88.4) |
| Karate | Handballenstoss ins Gesicht (`PalmStrike`) | +72.3 | Handgelenk (+84.0) | Frontaltritt / Teep (stösst weg) (`FrontKick`) (+58.5) |
| Taekwondo | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +61.8 | Handgelenk (+77.3) | Seitwärtstritt (Yop Chagi / Yoko-Geri) (`SideKick`) (+35.7) |
| BJJ | Gewicht senken, Hüfte raus (`DropWeight`) | +50.0 | Umklammerung (+50.0) | Griff am Daumen lösen (`GripReleaseThumb`) (+43.0) |
| Ju-Jutsu | Kniestoss in Leiste/Körper (`KneeGroin`) | +90.8 | Handgelenk (+99.3) | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) (+82.1) |
| Judo | Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners (`SeoiNage`) | +73.8 | Handgelenk (+83.3) | Innenschenkelwurf (Uchi-Mata) (`UchiMata`) (+72.6) |
| Ringen | Gewicht senken, Hüfte raus (`DropWeight`) | +62.7 | Umklammerung (+62.7) | Griff am Daumen lösen (`GripReleaseThumb`) (+41.7) |
| Aikido | Griff am Daumen lösen (`GripReleaseThumb`) | +39.3 | Handgelenk (+39.3) | Arm über den Ellbogen nach unten führen (Ikkyo) (`IkkyoArm`) (+31.8) |
| Krav Maga | Kniestoss in Leiste/Körper (`KneeGroin`) | +90.7 | Handgelenk (+99.7) | Handballenstoss ins Gesicht (`PalmStrike`) (+85.7) |
| Wing Tsun | Handballenstoss ins Gesicht (`PalmStrike`) | +85.1 | Handgelenk (+94.7) | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) (+84.9) |
| MMA | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) | +90.8 | Würgen (+95.3) | Ellbogenschlag (auch nach hinten) (`Elbow`) (+67.4) |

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
| 1 | Wegstossen (ohne Training) (`PushOff`) | +15.4 | Handgelenk (+44.0) | 93 % | 5 % |  |
| 2 | Hammerfaust, auch von unten (`HammerFist`) | +0.0 | Handgelenk (+0.0) | 41 % | 0 % |  |

## Boxen

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +52.4 | Handgelenk (+63.0) | 47 % | 1 % | ✓ |
| 2 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +45.8 | Würgen (+49.3) | 40 % | 1 % | ✓ |
| 3 | Haken zum Kopf (`Hook`) | +35.8 | Handgelenk (+53.0) | 41 % | 1 % | ✓ |
| 4 | Gerade Schläge (Jab, Cross) (`JabCross`) | +18.7 | Würgen (+26.7) | 48 % | 1 % |  |
| 5 | Wegstossen (ohne Training) (`PushOff`) | +15.6 | Handgelenk (+44.7) | 94 % | 4 % |  |
| 6 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +1.1 | Würgen (+4.0) | 94 % | 4 % |  |
| 7 | Schlag abtauchen und gleichzeitig kontern (Slip & Counter) (`SlipCounter`) | +0.0 | Ecke (Schläge) (+0.0) | 44 % | 0 % | ✓ |

## Kickboxen

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +88.4 | Handgelenk (+97.7) | 55 % | 36 % |  |
| 2 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +63.8 | Handgelenk (+77.7) | 62 % | 0 % |  |
| 3 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +52.1 | Handgelenk (+64.0) | 46 % | 1 % | ✓ |
| 4 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +46.4 | Ecke (Schläge) (+53.7) | 39 % | 1 % | ✓ |
| 5 | Haken zum Kopf (`Hook`) | +37.6 | Handgelenk (+45.0) | 41 % | 1 % | ✓ |
| 6 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +19.1 | Handgelenk (+23.3) | 43 % | 0 % |  |
| 7 | Gerade Schläge (Jab, Cross) (`JabCross`) | +18.0 | Würgen (+24.3) | 47 % | 1 % |  |
| 8 | Wegstossen (ohne Training) (`PushOff`) | +16.7 | Handgelenk (+47.0) | 94 % | 5 % |  |
| 9 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +11.7 | Ecke (Schläge) (+11.7) | 34 % | 0 % | ✓ |
| 10 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +1.7 | Ecke (Schläge) (+1.7) | 46 % | 0 % |  |
| 11 | Schlag abtauchen und gleichzeitig kontern (Slip & Counter) (`SlipCounter`) | +1.0 | Ecke (Schläge) (+1.0) | 44 % | 0 % | ✓ |

## Muay Thai

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +90.9 | Handgelenk (+100.0) | 61 % | 39 % |  |
| 2 | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) | +88.4 | Würgen (+94.7) | 68 % | 31 % | ✓ |
| 3 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +69.6 | Umklammerung (+87.3) | 75 % | 6 % |  |
| 4 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +63.7 | Handgelenk (+74.7) | 62 % | 0 % |  |
| 5 | Feger aus dem Clinch (Muay-Thai-Dump) (`ClinchSweep`) | +59.8 | Wand (+63.0) | 36 % | 14 % | ✓ |
| 6 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +55.6 | Handgelenk (+59.7) | 42 % | 1 % | ✓ |
| 7 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +43.9 | Ecke (Schläge) (+47.7) | 35 % | 1 % | ✓ |
| 8 | Gerade Schläge (Jab, Cross) (`JabCross`) | +37.6 | Ecke (Schläge) (+41.7) | 45 % | 1 % |  |
| 9 | Haken zum Kopf (`Hook`) | +29.0 | Ecke (Schläge) (+31.7) | 36 % | 1 % | ✓ |
| 10 | Wegstossen (ohne Training) (`PushOff`) | +16.1 | Handgelenk (+45.3) | 94 % | 5 % |  |
| 11 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +13.7 | Ecke (Schläge) (+13.7) | 34 % | 0 % | ✓ |
| 12 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +1.3 | Ecke (Schläge) (+1.3) | 49 % | 0 % |  |
| 13 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +1.1 | Würgen (+3.7) | 95 % | 5 % |  |
| 14 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.8 | Wand (+1.7) | 91 % | 6 % |  |

## Karate

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Handballenstoss ins Gesicht (`PalmStrike`) | +72.3 | Handgelenk (+84.0) | 60 % | 2 % |  |
| 2 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +58.5 | Handgelenk (+72.3) | 61 % | 0 % |  |
| 3 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +57.7 | Umklammerung (+72.0) | 66 % | 4 % |  |
| 4 | Seitwärtstritt (Yop Chagi / Yoko-Geri) (`SideKick`) | +30.0 | Ecke (Schläge) (+30.0) | 43 % | 0 % |  |
| 5 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +18.5 | Handgelenk (+24.3) | 43 % | 0 % |  |
| 6 | Wegstossen (ohne Training) (`PushOff`) | +17.1 | Handgelenk (+47.7) | 94 % | 5 % |  |
| 7 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +11.7 | Ecke (Schläge) (+11.7) | 35 % | 0 % | ✓ |
| 8 | Drehtritt rückwärts mit der Ferse (Ushiro-Mawashi-Geri / Dwit Huryeo Chagi) (`SpinningBackKick`) | +9.3 | Ecke (Schläge) (+9.3) | 28 % | 0 % | ✓ |
| 9 | Fussfeger im richtigen Moment (De-Ashi-Barai) (`FootSweep`) | +2.9 | Handgelenk (+6.0) | 25 % | 3 % | ✓ |
| 10 | Karate-Fauststoss (Gyaku-Zuki) mit Hüfteinsatz (`ReversePunch`) | +0.0 | Handgelenk (+0.0) | 50 % | 1 % |  |
| 11 | Hammerfaust, auch von unten (`HammerFist`) | +0.0 | Handgelenk (+0.0) | 46 % | 1 % |  |
| 12 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 41 % | 0 % | ✓ |
| 13 | Axttritt: Bein hoch, Ferse von oben auf Kopf/Schlüsselbein (Naeryo Chagi / Kakato-Otoshi) (`AxeKick`) | +0.0 | Ecke (Schläge) (+0.0) | 28 % | 0 % | ✓ |

## Taekwondo

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +61.8 | Handgelenk (+77.3) | 61 % | 0 % |  |
| 2 | Seitwärtstritt (Yop Chagi / Yoko-Geri) (`SideKick`) | +35.7 | Ecke (Schläge) (+35.7) | 44 % | 0 % |  |
| 3 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +17.4 | Würgen (+20.3) | 43 % | 0 % |  |
| 4 | Wegstossen (ohne Training) (`PushOff`) | +15.4 | Handgelenk (+43.3) | 94 % | 4 % |  |
| 5 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +9.3 | Ecke (Schläge) (+9.3) | 32 % | 0 % | ✓ |
| 6 | Drehtritt rückwärts mit der Ferse (Ushiro-Mawashi-Geri / Dwit Huryeo Chagi) (`SpinningBackKick`) | +7.7 | Ecke (Schläge) (+7.7) | 29 % | 0 % | ✓ |
| 7 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +1.7 | Ecke (Schläge) (+1.7) | 46 % | 0 % |  |
| 8 | Karate-Fauststoss (Gyaku-Zuki) mit Hüfteinsatz (`ReversePunch`) | +0.0 | Handgelenk (+0.0) | 46 % | 1 % |  |
| 9 | Axttritt: Bein hoch, Ferse von oben auf Kopf/Schlüsselbein (Naeryo Chagi / Kakato-Otoshi) (`AxeKick`) | +0.0 | Ecke (Schläge) (+0.0) | 30 % | 0 % | ✓ |

## BJJ

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Gewicht senken, Hüfte raus (`DropWeight`) | +50.0 | Umklammerung (+50.0) | 76 % | 11 % |  |
| 2 | Griff am Daumen lösen (`GripReleaseThumb`) | +43.0 | Handgelenk (+43.0) | 86 % | 25 % |  |
| 3 | Kimura-Griff an der Hand gegen die Umklammerung (`KimuraBearHug`) | +38.7 | Umklammerung (+38.7) | 90 % | 17 % | ✓ |
| 4 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +29.3 | Boden (Mount) (+67.0) | 54 % | 37 % |  |
| 5 | Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | +24.3 | Umklammerung (+72.0) | 92 % | 21 % | ✓ |
| 6 | Wegstossen (ohne Training) (`PushOff`) | +17.9 | Handgelenk (+49.0) | 95 % | 5 % |  |
| 7 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +13.7 | Handgelenk (+31.7) | 96 % | 17 % | ✓ |
| 8 | Hüftwurf (O-Goshi) (`HipThrow`) | +4.3 | Handgelenk (+8.7) | 31 % | 6 % |  |
| 9 | Einzelbeinangriff (Single-Leg-Takedown) (`SingleLeg`) | +3.1 | Handgelenk (+5.0) | 34 % | 4 % | ✓ |
| 10 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +2.8 | Würgen (+3.3) | 95 % | 19 % |  |
| 11 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +1.7 | Wand (+2.3) | 91 % | 7 % |  |
| 12 | Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | +1.2 | Handgelenk (+2.3) | 31 % | 5 % | ✓ |
| 13 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +1.0 | Handgelenk (+3.0) | 95 % | 5 % |  |
| 14 | Hüftflucht (Shrimp) (`HipEscape`) | +0.0 | Handgelenk (+0.0) | 96 % | 10 % |  |
| 15 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 94 % | 16 % | ✓ |

## Ju-Jutsu

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +90.8 | Handgelenk (+99.3) | 57 % | 37 % |  |
| 2 | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | +82.1 | Handgelenk (+91.0) | 32 % | 2 % | ✓ |
| 3 | Handballenstoss ins Gesicht (`PalmStrike`) | +77.6 | Handgelenk (+84.0) | 59 % | 2 % |  |
| 4 | Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners (`SeoiNage`) | +60.3 | Handgelenk (+74.0) | 31 % | 19 % | ✓ |
| 5 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +58.5 | Umklammerung (+79.0) | 65 % | 4 % |  |
| 6 | Tritt in die Hoden (`GroinKick`) | +53.0 | Würgen (+60.0) | 40 % | 2 % |  |
| 7 | Gewicht senken, Hüfte raus (`DropWeight`) | +53.0 | Umklammerung (+53.0) | 76 % | 12 % |  |
| 8 | Griff am Daumen lösen (`GripReleaseThumb`) | +42.0 | Handgelenk (+42.0) | 86 % | 21 % |  |
| 9 | Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | +38.3 | Ecke (Schläge) (+65.0) | 31 % | 7 % | ✓ |
| 10 | Arm über den Ellbogen nach unten führen (Ikkyo) (`IkkyoArm`) | +31.8 | Handgelenk (+45.3) | 46 % | 14 % | ✓ |
| 11 | Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage) (`ShihoNage`) | +31.7 | Handgelenk (+31.7) | 38 % | 20 % | ✓ |
| 12 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +28.8 | Boden (Mount) (+64.7) | 47 % | 28 % |  |
| 13 | Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | +24.5 | Umklammerung (+69.0) | 92 % | 19 % | ✓ |
| 14 | Handgelenkhebel mit Wurf (Kote-Gaeshi) (`WristLock`) | +21.9 | Handgelenk (+38.7) | 48 % | 12 % |  |
| 15 | Wegstossen (ohne Training) (`PushOff`) | +18.3 | Handgelenk (+50.3) | 95 % | 5 % |  |
| 16 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +18.3 | Handgelenk (+28.3) | 38 % | 1 % |  |
| 17 | Handgelenk nach innen beugen, Schmerz zwingt in die Knie (Nikyo) (`Nikyo`) | +14.9 | Handgelenk (+26.0) | 50 % | 13 % | ✓ |
| 18 | Hüftwurf (O-Goshi) (`HipThrow`) | +4.8 | Handgelenk (+10.7) | 31 % | 6 % |  |
| 19 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +2.2 | Würgen (+2.7) | 95 % | 16 % |  |
| 20 | Finger in die Augen (`EyePoke`) | +0.0 | Handgelenk (+0.0) | 25 % | 2 % |  |
| 21 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 40 % | 0 % | ✓ |

## Judo

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners (`SeoiNage`) | +73.8 | Handgelenk (+83.3) | 38 % | 28 % | ✓ |
| 2 | Innenschenkelwurf (Uchi-Mata) (`UchiMata`) | +72.6 | Handgelenk (+82.7) | 37 % | 25 % | ✓ |
| 3 | Grosse Innensichel (O-Uchi-Gari) (`OuchiGari`) | +62.5 | Ecke (Schläge) (+87.7) | 40 % | 8 % | ✓ |
| 4 | Gewicht senken, Hüfte raus (`DropWeight`) | +53.0 | Umklammerung (+53.0) | 76 % | 10 % |  |
| 5 | Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | +50.8 | Ecke (Schläge) (+77.0) | 35 % | 9 % | ✓ |
| 6 | Griff am Daumen lösen (`GripReleaseThumb`) | +43.7 | Handgelenk (+43.7) | 87 % | 24 % |  |
| 7 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +27.6 | Umklammerung (+67.3) | 48 % | 29 % |  |
| 8 | Wegstossen (ohne Training) (`PushOff`) | +18.3 | Handgelenk (+49.0) | 96 % | 5 % |  |
| 9 | Fussfeger im richtigen Moment (De-Ashi-Barai) (`FootSweep`) | +11.3 | Handgelenk (+21.0) | 32 % | 3 % | ✓ |
| 10 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +10.9 | Handgelenk (+26.0) | 96 % | 16 % | ✓ |
| 11 | Hüftwurf (O-Goshi) (`HipThrow`) | +7.0 | Handgelenk (+15.0) | 35 % | 6 % |  |
| 12 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +2.8 | Würgen (+5.0) | 96 % | 16 % |  |
| 13 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +1.3 | Wand (+3.3) | 93 % | 6 % |  |
| 14 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.7 | Handgelenk (+2.0) | 95 % | 5 % |  |
| 15 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 94 % | 14 % | ✓ |

## Ringen

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Gewicht senken, Hüfte raus (`DropWeight`) | +62.7 | Umklammerung (+62.7) | 77 % | 13 % |  |
| 2 | Griff am Daumen lösen (`GripReleaseThumb`) | +41.7 | Handgelenk (+41.7) | 87 % | 23 % |  |
| 3 | Umsteiger aus der Umklammerung: Hüfte raus, hinter den Gegner (Switch) (`StandingSwitch`) | +40.3 | Umklammerung (+40.3) | 93 % | 14 % | ✓ |
| 4 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +28.0 | Boden (Mount) (+72.3) | 47 % | 29 % |  |
| 5 | Wegstossen (ohne Training) (`PushOff`) | +17.2 | Handgelenk (+47.3) | 96 % | 5 % |  |
| 6 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +14.0 | Handgelenk (+35.3) | 97 % | 17 % | ✓ |
| 7 | Hüftwurf (O-Goshi) (`HipThrow`) | +7.2 | Handgelenk (+15.7) | 35 % | 6 % |  |
| 8 | Einzelbeinangriff (Single-Leg-Takedown) (`SingleLeg`) | +5.7 | Handgelenk (+7.0) | 37 % | 4 % | ✓ |
| 9 | Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | +5.3 | Handgelenk (+7.3) | 34 % | 5 % | ✓ |
| 10 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +1.1 | Handgelenk (+2.3) | 96 % | 5 % |  |
| 11 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.8 | Wand (+1.7) | 93 % | 7 % |  |
| 12 | Hüftflucht (Shrimp) (`HipEscape`) | +0.0 | Handgelenk (+0.0) | 95 % | 9 % |  |
| 13 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 94 % | 14 % | ✓ |

## Aikido

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Griff am Daumen lösen (`GripReleaseThumb`) | +39.3 | Handgelenk (+39.3) | 89 % | 21 % |  |
| 2 | Arm über den Ellbogen nach unten führen (Ikkyo) (`IkkyoArm`) | +31.8 | Handgelenk (+47.0) | 48 % | 17 % | ✓ |
| 3 | Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage) (`ShihoNage`) | +27.0 | Handgelenk (+27.0) | 36 % | 17 % | ✓ |
| 4 | Handgelenkhebel mit Wurf (Kote-Gaeshi) (`WristLock`) | +24.1 | Handgelenk (+40.3) | 48 % | 13 % |  |
| 5 | Wegstossen (ohne Training) (`PushOff`) | +17.7 | Handgelenk (+47.3) | 94 % | 5 % |  |
| 6 | Handgelenk nach innen beugen, Schmerz zwingt in die Knie (Nikyo) (`Nikyo`) | +15.2 | Handgelenk (+30.7) | 50 % | 14 % | ✓ |
| 7 | Hüftwurf (O-Goshi) (`HipThrow`) | +4.9 | Handgelenk (+10.0) | 32 % | 6 % |  |
| 8 | Atemwurf: Schwung des Gegners aufnehmen und umlenken (Kokyu-Nage) (`KokyuNage`) | +2.8 | Handgelenk (+7.7) | 29 % | 4 % | ✓ |
| 9 | Eingangswurf: hinter den Gegner treten und umlenken (Irimi-Nage) (`IriminNage`) | +2.0 | Handgelenk (+4.0) | 29 % | 3 % | ✓ |
| 10 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 40 % | 0 % | ✓ |

## Krav Maga

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +90.7 | Handgelenk (+99.7) | 61 % | 41 % |  |
| 2 | Handballenstoss ins Gesicht (`PalmStrike`) | +85.7 | Handgelenk (+95.0) | 68 % | 1 % |  |
| 3 | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | +84.1 | Handgelenk (+91.7) | 37 % | 2 % | ✓ |
| 4 | Kopfstoss (nach vorne oder hinten) (`Headbutt`) | +77.2 | Umklammerung (+93.3) | 67 % | 10 % |  |
| 5 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +64.5 | Umklammerung (+81.3) | 75 % | 6 % |  |
| 6 | Tritt in die Hoden (`GroinKick`) | +52.9 | Würgen (+60.7) | 40 % | 2 % |  |
| 7 | Gewicht senken, Hüfte raus (`DropWeight`) | +50.3 | Umklammerung (+50.3) | 76 % | 12 % |  |
| 8 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +48.3 | Handgelenk (+55.3) | 51 % | 0 % |  |
| 9 | Griff am Daumen lösen (`GripReleaseThumb`) | +40.7 | Handgelenk (+40.7) | 87 % | 21 % |  |
| 10 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +40.7 | Ecke (Schläge) (+44.7) | 35 % | 1 % | ✓ |
| 11 | Gerade Schläge (Jab, Cross) (`JabCross`) | +33.8 | Würgen (+36.7) | 46 % | 1 % |  |
| 12 | Haken zum Kopf (`Hook`) | +24.3 | Handgelenk (+33.0) | 36 % | 1 % | ✓ |
| 13 | Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | +21.8 | Umklammerung (+60.3) | 90 % | 18 % | ✓ |
| 14 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +16.9 | Handgelenk (+26.0) | 39 % | 0 % |  |
| 15 | Wegstossen (ohne Training) (`PushOff`) | +15.7 | Handgelenk (+44.3) | 94 % | 5 % |  |
| 16 | Würgegriff: Arm hoch, unter dem Griff wegdrehen (360°-Befreiung) (`ChokeSpinOut`) | +3.3 | Würgen (+4.7) | 94 % | 21 % | ✓ |
| 17 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +3.2 | Würgen (+5.0) | 93 % | 17 % |  |
| 18 | Hammerfaust, auch von unten (`HammerFist`) | +0.0 | Handgelenk (+0.0) | 43 % | 1 % |  |
| 19 | Schlag auf Nase/Gesicht (`FaceStrike`) | +0.0 | Handgelenk (+0.0) | 32 % | 2 % |  |
| 20 | Finger in die Augen (`EyePoke`) | +0.0 | Handgelenk (+0.0) | 30 % | 2 % |  |

## Wing Tsun

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Handballenstoss ins Gesicht (`PalmStrike`) | +85.1 | Handgelenk (+94.7) | 67 % | 1 % |  |
| 2 | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | +84.9 | Handgelenk (+92.3) | 37 % | 2 % | ✓ |
| 3 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +56.5 | Handgelenk (+70.7) | 65 % | 4 % |  |
| 4 | Tritt in die Hoden (`GroinKick`) | +53.8 | Würgen (+63.3) | 40 % | 2 % |  |
| 5 | Griff am Daumen lösen (`GripReleaseThumb`) | +43.7 | Handgelenk (+43.7) | 88 % | 23 % |  |
| 6 | Wegstossen (ohne Training) (`PushOff`) | +18.4 | Handgelenk (+53.0) | 94 % | 5 % |  |
| 7 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +17.7 | Handgelenk (+30.0) | 39 % | 0 % |  |
| 8 | Gerade Schläge (Jab, Cross) (`JabCross`) | +16.8 | Handgelenk (+21.0) | 48 % | 1 % |  |
| 9 | Arm des Gegners wegschlagen und kontrollieren (Pak Sao / Lap Sao) (`ChiSaoTrap`) | +9.1 | Handgelenk (+23.7) | 94 % | 17 % | ✓ |
| 10 | Schlag auf Nase/Gesicht (`FaceStrike`) | +0.0 | Handgelenk (+0.0) | 36 % | 2 % |  |
| 11 | Finger in die Augen (`EyePoke`) | +0.0 | Handgelenk (+0.0) | 30 % | 2 % |  |
| 12 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 45 % | 0 % | ✓ |

## MMA

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) | +90.8 | Würgen (+95.3) | 66 % | 31 % | ✓ |
| 2 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +67.4 | Umklammerung (+85.7) | 74 % | 5 % |  |
| 3 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +62.8 | Handgelenk (+71.3) | 42 % | 1 % | ✓ |
| 4 | Gewicht senken, Hüfte raus (`DropWeight`) | +54.7 | Umklammerung (+54.7) | 74 % | 11 % |  |
| 5 | Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | +50.6 | Ecke (Schläge) (+75.0) | 37 % | 9 % | ✓ |
| 6 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +48.8 | Handgelenk (+59.3) | 50 % | 0 % |  |
| 7 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +48.7 | Ecke (Schläge) (+54.0) | 34 % | 1 % | ✓ |
| 8 | Kimura-Griff an der Hand gegen die Umklammerung (`KimuraBearHug`) | +42.3 | Umklammerung (+42.3) | 91 % | 17 % | ✓ |
| 9 | Gerade Schläge (Jab, Cross) (`JabCross`) | +40.8 | Ecke (Schläge) (+43.3) | 45 % | 1 % |  |
| 10 | Griff am Daumen lösen (`GripReleaseThumb`) | +37.3 | Handgelenk (+37.3) | 86 % | 22 % |  |
| 11 | Umsteiger aus der Umklammerung: Hüfte raus, hinter den Gegner (Switch) (`StandingSwitch`) | +33.3 | Umklammerung (+33.3) | 92 % | 13 % | ✓ |
| 12 | Haken zum Kopf (`Hook`) | +33.0 | Handgelenk (+40.3) | 35 % | 1 % | ✓ |
| 13 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +28.9 | Boden (Mount) (+69.0) | 55 % | 38 % |  |
| 14 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +19.9 | Würgen (+27.7) | 38 % | 1 % |  |
| 15 | Wegstossen (ohne Training) (`PushOff`) | +16.2 | Handgelenk (+43.3) | 95 % | 5 % |  |
| 16 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +12.6 | Handgelenk (+31.7) | 96 % | 15 % | ✓ |
| 17 | Hüftwurf (O-Goshi) (`HipThrow`) | +7.9 | Handgelenk (+15.3) | 34 % | 6 % |  |
| 18 | Einzelbeinangriff (Single-Leg-Takedown) (`SingleLeg`) | +6.8 | Handgelenk (+9.3) | 38 % | 4 % | ✓ |
| 19 | Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | +4.2 | Handgelenk (+5.3) | 35 % | 5 % | ✓ |
| 20 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +2.2 | Würgen (+3.0) | 95 % | 15 % |  |
| 21 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +1.3 | Würgen (+4.7) | 95 % | 5 % |  |
| 22 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +0.7 | Ecke (Schläge) (+0.7) | 44 % | 0 % |  |
| 23 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.7 | Wand (+1.3) | 93 % | 6 % |  |
| 24 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.1 | Ecke (Schläge) (+0.3) | 94 % | 15 % | ✓ |
| 25 | Hüftflucht (Shrimp) (`HipEscape`) | +0.0 | Handgelenk (+0.0) | 95 % | 10 % |  |
| 26 | Schlag abtauchen und gleichzeitig kontern (Slip & Counter) (`SlipCounter`) | +0.0 | Ecke (Schläge) (+0.0) | 39 % | 0 % | ✓ |

## Robustheit (Sensitivitätsanalyse)

12 Ziehungen, in jeder werden alle Kennzahlen jeder Technik (Trefferquote, Schaden, Betäubung, Griff lösen, Gleichgewicht, Abstand) zufällig um bis zu ±20 % verändert und die Stärken/Verteidigung pro Stil um bis zu ±50 %, die gemessenen Kraftverhältnisse um ±20 %, die Stress-Annahmen um ±50 %. 150 Episoden pro Zelle. **Gleiche beste Technik** = wie oft die Nummer 1 dieselbe bleibt, **unter den ersten zwei** = wie oft sie mindestens Platz 2 bleibt, **Rangkorrelation** = Spearman zwischen der Rangliste oben und der gestörten (1 = identische Reihenfolge).

| Stil | beste Technik (oben) | gleiche beste Technik | unter den ersten zwei | Rangkorrelation | andere Sieger |
|---|---|---:|---:|---:|---|
| Untrainiert | `PushOff` | 100 % | 100 % | 1.00 | – |
| Boxen | `BodyHook` | 92 % | 100 % | 0.95 | Uppercut (1×) |
| Kickboxen | `KneeGroin` | 100 % | 100 % | 0.94 | – |
| Muay Thai | `KneeGroin` | 75 % | 100 % | 0.96 | ClinchKnee (3×) |
| Karate | `PalmStrike` | 75 % | 92 % | 0.96 | FrontKick (2×), Elbow (1×) |
| Taekwondo | `FrontKick` | 100 % | 100 % | 0.93 | – |
| BJJ | `DropWeight` | 83 % | 100 % | 0.97 | GripReleaseThumb (2×) |
| Ju-Jutsu | `KneeGroin` | 100 % | 100 % | 0.96 | – |
| Judo | `SeoiNage` | 75 % | 83 % | 0.98 | OuchiGari (2×), UchiMata (1×) |
| Ringen | `DropWeight` | 92 % | 100 % | 0.98 | GripReleaseThumb (1×) |
| Aikido | `GripReleaseThumb` | 67 % | 92 % | 0.94 | ShihoNage (2×), IkkyoArm (2×) |
| Krav Maga | `KneeGroin` | 75 % | 100 % | 0.98 | PalmStrike (2×), ThroatStrike (1×) |
| Wing Tsun | `PalmStrike` | 25 % | 100 % | 0.97 | ThroatStrike (9×) |
| MMA | `ClinchKnee` | 100 % | 100 % | 0.97 | – |

**Lesart:** Bleibt die beste Technik in den meisten Ziehungen dieselbe und ist die Rangkorrelation hoch (über 0.8), hängt das Ergebnis nicht an den genauen Zahlen, sondern an der Art der Technik. Wo die Sieger wechseln, liegen mehrere Techniken praktisch gleichauf und die Reihenfolge zwischen ihnen ist nicht belastbar.

