# Wirksamkeit der Techniken pro Kampfstil

*Automatisch erzeugt mit `mono simcheck.exe techniques 1.5 300 docs/TECHNIKEN.md` (TechniqueRanking.cs). Nicht von Hand ändern.*

Die grössere Person ist 1.5-mal so schwer. 300 Episoden pro Stil, Technik und Szenario, Modell = Standard (nicht kalibriert), Technik-Katalog = voll, Stärken und Verteidigung pro Stil = an.

**So ist es gerechnet:** Die kleinere Person setzt in jeder Lage, in der es geht, *nur diese eine Technik* ein und flieht sonst. Verglichen wird mit reinem Fliehen ohne Technik (gleiche Zufallszahlen). **Nutzen** = Unterschied der Fluchtquote in Prozentpunkten, gemittelt über die Szenarien, in denen die Technik zum Einsatz kam. So zeigt sich der Beitrag jeder Technik für sich allein. Kombinationen, wie sie der trainierte Agent lernt, sind meist noch besser. Seine Rangliste steht im StatsHUD (Tab «Techniken», Spalte «entscheidend»).

**Wichtig:** Alle Kennzahlen der Techniken sind Modellannahmen (docs/MODELL.md). Die Rangliste zeigt, was *im Modell* wirkt, und ist kein Beweis für die echte Welt.

Realismus (docs/MODELL.md 3c): Schaden aus Kraftmessungen, Stress, Angreifer-Typen und Anpassung an wiederholte Techniken, Verletzungen, enge Gänge und Kleidungsgriffe; Erfahrung der kleineren Person: Experte.

## Beste Technik pro Stil

| Stil | beste Technik | Nutzen | stärkstes Szenario | zweitbeste |
|---|---|---:|---|---|
| Untrainiert | Wegstossen (ohne Training) (`PushOff`) | +16.8 | Handgelenk (+45.3) | Hammerfaust, auch von unten (`HammerFist`) (+0.0) |
| Boxen | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +63.8 | Handgelenk (+74.7) | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) (+51.6) |
| Kickboxen | Kniestoss in Leiste/Körper (`KneeGroin`) | +88.8 | Handgelenk (+98.0) | Frontaltritt / Teep (stösst weg) (`FrontKick`) (+66.3) |
| Muay Thai | Kniestoss in Leiste/Körper (`KneeGroin`) | +89.8 | Handgelenk (+100.0) | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) (+87.1) |
| Karate | Handballenstoss ins Gesicht (`PalmStrike`) | +76.1 | Handgelenk (+83.3) | Frontaltritt / Teep (stösst weg) (`FrontKick`) (+67.2) |
| Taekwondo | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +65.7 | Handgelenk (+77.3) | Seitwärtstritt (Yop Chagi / Yoko-Geri) (`SideKick`) (+47.3) |
| BJJ | Gewicht senken, Hüfte raus (`DropWeight`) | +48.7 | Umklammerung (+48.7) | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) (+41.7) |
| Ju-Jutsu | Kniestoss in Leiste/Körper (`KneeGroin`) | +90.1 | Handgelenk (+99.3) | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) (+88.2) |
| Judo | Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners (`SeoiNage`) | +74.8 | Handgelenk (+86.0) | Innenschenkelwurf (Uchi-Mata) (`UchiMata`) (+73.2) |
| Ringen | Gewicht senken, Hüfte raus (`DropWeight`) | +62.7 | Umklammerung (+62.7) | Griff am Daumen lösen (`GripReleaseThumb`) (+44.3) |
| Aikido | Griff am Daumen lösen (`GripReleaseThumb`) | +41.3 | Handgelenk (+41.3) | Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage) (`ShihoNage`) (+36.0) |
| Krav Maga | Kniestoss in Leiste/Körper (`KneeGroin`) | +91.0 | Handgelenk (+99.7) | Handballenstoss ins Gesicht (`PalmStrike`) (+90.3) |
| Wing Tsun | Handballenstoss ins Gesicht (`PalmStrike`) | +91.3 | Handgelenk (+96.3) | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) (+90.3) |
| MMA | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) | +90.6 | Würgen (+96.0) | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) (+68.6) |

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
| 1 | Wegstossen (ohne Training) (`PushOff`) | +16.8 | Handgelenk (+45.3) | 94 % | 5 % |  |
| 2 | Hammerfaust, auch von unten (`HammerFist`) | +0.0 | Handgelenk (+0.0) | 41 % | 0 % |  |

## Boxen

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +63.8 | Handgelenk (+74.7) | 48 % | 1 % | ✓ |
| 2 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +51.6 | Würgen (+55.0) | 41 % | 1 % | ✓ |
| 3 | Haken zum Kopf (`Hook`) | +40.5 | Handgelenk (+56.7) | 42 % | 1 % | ✓ |
| 4 | Gerade Schläge (Jab, Cross) (`JabCross`) | +19.5 | Würgen (+25.3) | 48 % | 1 % |  |
| 5 | Wegstossen (ohne Training) (`PushOff`) | +17.6 | Handgelenk (+48.0) | 94 % | 4 % |  |
| 6 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.7 | Würgen (+2.7) | 94 % | 4 % |  |
| 7 | Schlag abtauchen und gleichzeitig kontern (Slip & Counter) (`SlipCounter`) | +0.0 | Ecke (Schläge) (+0.0) | 44 % | 0 % | ✓ |

## Kickboxen

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +88.8 | Handgelenk (+98.0) | 56 % | 36 % |  |
| 2 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +66.3 | Handgelenk (+76.7) | 63 % | 0 % |  |
| 3 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +62.8 | Handgelenk (+74.3) | 47 % | 0 % | ✓ |
| 4 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +56.8 | Handgelenk (+57.7) | 41 % | 1 % | ✓ |
| 5 | Haken zum Kopf (`Hook`) | +44.0 | Handgelenk (+58.7) | 41 % | 1 % | ✓ |
| 6 | Gerade Schläge (Jab, Cross) (`JabCross`) | +21.0 | Würgen (+26.3) | 48 % | 1 % |  |
| 7 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +20.4 | Umklammerung (+23.3) | 43 % | 0 % |  |
| 8 | Wegstossen (ohne Training) (`PushOff`) | +17.7 | Handgelenk (+46.7) | 94 % | 5 % |  |
| 9 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +11.7 | Ecke (Schläge) (+11.7) | 33 % | 0 % | ✓ |
| 10 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +1.7 | Ecke (Schläge) (+1.7) | 46 % | 0 % |  |
| 11 | Schlag abtauchen und gleichzeitig kontern (Slip & Counter) (`SlipCounter`) | +1.0 | Ecke (Schläge) (+1.0) | 44 % | 0 % | ✓ |

## Muay Thai

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +89.8 | Handgelenk (+100.0) | 60 % | 38 % |  |
| 2 | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) | +87.1 | Würgen (+95.3) | 68 % | 31 % | ✓ |
| 3 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +66.0 | Handgelenk (+76.3) | 64 % | 0 % |  |
| 4 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +62.3 | Handgelenk (+71.7) | 43 % | 1 % | ✓ |
| 5 | Feger aus dem Clinch (Muay-Thai-Dump) (`ClinchSweep`) | +61.7 | Handgelenk (+66.7) | 37 % | 14 % | ✓ |
| 6 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +61.1 | Umklammerung (+84.0) | 78 % | 4 % |  |
| 7 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +50.1 | Wand (+55.3) | 36 % | 1 % | ✓ |
| 8 | Gerade Schläge (Jab, Cross) (`JabCross`) | +41.5 | Wand (+44.7) | 46 % | 1 % |  |
| 9 | Haken zum Kopf (`Hook`) | +29.3 | Würgen (+31.7) | 36 % | 1 % | ✓ |
| 10 | Wegstossen (ohne Training) (`PushOff`) | +18.0 | Handgelenk (+49.3) | 94 % | 5 % |  |
| 11 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +13.3 | Ecke (Schläge) (+13.3) | 33 % | 0 % | ✓ |
| 12 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +1.3 | Ecke (Schläge) (+1.3) | 47 % | 0 % |  |
| 13 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +1.2 | Würgen (+4.7) | 95 % | 5 % |  |
| 14 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.8 | Wand (+2.3) | 91 % | 6 % |  |

## Karate

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Handballenstoss ins Gesicht (`PalmStrike`) | +76.1 | Handgelenk (+83.3) | 60 % | 2 % |  |
| 2 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +67.2 | Handgelenk (+76.7) | 65 % | 0 % |  |
| 3 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +51.3 | Umklammerung (+67.3) | 66 % | 3 % |  |
| 4 | Seitwärtstritt (Yop Chagi / Yoko-Geri) (`SideKick`) | +50.3 | Ecke (Schläge) (+50.3) | 49 % | 0 % |  |
| 5 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +18.7 | Handgelenk (+24.3) | 43 % | 0 % |  |
| 6 | Wegstossen (ohne Training) (`PushOff`) | +18.3 | Handgelenk (+50.7) | 94 % | 5 % |  |
| 7 | Drehtritt rückwärts mit der Ferse (Ushiro-Mawashi-Geri / Dwit Huryeo Chagi) (`SpinningBackKick`) | +16.3 | Ecke (Schläge) (+16.3) | 32 % | 0 % | ✓ |
| 8 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +11.0 | Ecke (Schläge) (+11.0) | 33 % | 0 % | ✓ |
| 9 | Fussfeger im richtigen Moment (De-Ashi-Barai) (`FootSweep`) | +1.2 | Handgelenk (+1.7) | 25 % | 3 % | ✓ |
| 10 | Karate-Fauststoss (Gyaku-Zuki) mit Hüfteinsatz (`ReversePunch`) | +0.0 | Handgelenk (+0.0) | 50 % | 1 % |  |
| 11 | Hammerfaust, auch von unten (`HammerFist`) | +0.0 | Handgelenk (+0.0) | 46 % | 1 % |  |
| 12 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 41 % | 0 % | ✓ |
| 13 | Axttritt: Bein hoch, Ferse von oben auf Kopf/Schlüsselbein (Naeryo Chagi / Kakato-Otoshi) (`AxeKick`) | +0.0 | Ecke (Schläge) (+0.0) | 28 % | 0 % | ✓ |

## Taekwondo

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +65.7 | Handgelenk (+77.3) | 64 % | 0 % |  |
| 2 | Seitwärtstritt (Yop Chagi / Yoko-Geri) (`SideKick`) | +47.3 | Ecke (Schläge) (+47.3) | 45 % | 0 % |  |
| 3 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +18.4 | Handgelenk (+24.0) | 43 % | 0 % |  |
| 4 | Wegstossen (ohne Training) (`PushOff`) | +16.7 | Handgelenk (+44.0) | 93 % | 4 % |  |
| 5 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +13.0 | Ecke (Schläge) (+13.0) | 34 % | 0 % | ✓ |
| 6 | Drehtritt rückwärts mit der Ferse (Ushiro-Mawashi-Geri / Dwit Huryeo Chagi) (`SpinningBackKick`) | +12.7 | Ecke (Schläge) (+12.7) | 31 % | 0 % | ✓ |
| 7 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +2.0 | Ecke (Schläge) (+2.0) | 46 % | 0 % |  |
| 8 | Karate-Fauststoss (Gyaku-Zuki) mit Hüfteinsatz (`ReversePunch`) | +0.0 | Handgelenk (+0.0) | 46 % | 1 % |  |
| 9 | Axttritt: Bein hoch, Ferse von oben auf Kopf/Schlüsselbein (Naeryo Chagi / Kakato-Otoshi) (`AxeKick`) | +0.0 | Ecke (Schläge) (+0.0) | 31 % | 0 % | ✓ |

## BJJ

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Gewicht senken, Hüfte raus (`DropWeight`) | +48.7 | Umklammerung (+48.7) | 76 % | 10 % |  |
| 2 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +41.7 | Boden (Mount) (+97.0) | 55 % | 39 % |  |
| 3 | Kimura-Griff an der Hand gegen die Umklammerung (`KimuraBearHug`) | +41.7 | Umklammerung (+41.7) | 90 % | 18 % | ✓ |
| 4 | Griff am Daumen lösen (`GripReleaseThumb`) | +40.3 | Handgelenk (+40.3) | 87 % | 25 % |  |
| 5 | Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | +23.8 | Umklammerung (+72.0) | 91 % | 21 % | ✓ |
| 6 | Wegstossen (ohne Training) (`PushOff`) | +19.6 | Handgelenk (+51.0) | 95 % | 5 % |  |
| 7 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +13.4 | Handgelenk (+37.0) | 96 % | 17 % | ✓ |
| 8 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +3.7 | Würgen (+6.7) | 95 % | 17 % |  |
| 9 | Einzelbeinangriff (Single-Leg-Takedown) (`SingleLeg`) | +3.6 | Handgelenk (+5.3) | 33 % | 4 % | ✓ |
| 10 | Hüftwurf (O-Goshi) (`HipThrow`) | +2.9 | Handgelenk (+4.7) | 31 % | 6 % |  |
| 11 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +1.2 | Würgen (+5.3) | 95 % | 5 % |  |
| 12 | Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | +1.2 | Handgelenk (+2.3) | 31 % | 5 % | ✓ |
| 13 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +1.2 | Wand (+1.7) | 92 % | 7 % |  |
| 14 | Hüftflucht (Shrimp) (`HipEscape`) | +0.0 | Handgelenk (+0.0) | 96 % | 10 % |  |
| 15 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 94 % | 16 % | ✓ |

## Ju-Jutsu

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +90.1 | Handgelenk (+99.3) | 58 % | 38 % |  |
| 2 | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | +88.2 | Handgelenk (+96.0) | 32 % | 2 % | ✓ |
| 3 | Handballenstoss ins Gesicht (`PalmStrike`) | +80.3 | Ecke (Schläge) (+87.3) | 61 % | 2 % |  |
| 4 | Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners (`SeoiNage`) | +61.6 | Handgelenk (+76.0) | 32 % | 20 % | ✓ |
| 5 | Tritt in die Hoden (`GroinKick`) | +55.6 | Würgen (+68.3) | 40 % | 2 % |  |
| 6 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +52.4 | Umklammerung (+78.3) | 66 % | 3 % |  |
| 7 | Gewicht senken, Hüfte raus (`DropWeight`) | +52.3 | Umklammerung (+52.3) | 76 % | 12 % |  |
| 8 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +41.2 | Boden (Mount) (+90.7) | 48 % | 28 % |  |
| 9 | Griff am Daumen lösen (`GripReleaseThumb`) | +40.7 | Handgelenk (+40.7) | 86 % | 23 % |  |
| 10 | Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | +36.6 | Ecke (Schläge) (+67.3) | 32 % | 7 % | ✓ |
| 11 | Arm über den Ellbogen nach unten führen (Ikkyo) (`IkkyoArm`) | +33.1 | Handgelenk (+46.0) | 48 % | 15 % | ✓ |
| 12 | Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage) (`ShihoNage`) | +32.0 | Handgelenk (+32.0) | 37 % | 19 % | ✓ |
| 13 | Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | +25.2 | Umklammerung (+69.0) | 92 % | 20 % | ✓ |
| 14 | Handgelenkhebel mit Wurf (Kote-Gaeshi) (`WristLock`) | +22.1 | Handgelenk (+41.0) | 47 % | 13 % |  |
| 15 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +19.3 | Handgelenk (+28.0) | 38 % | 1 % |  |
| 16 | Wegstossen (ohne Training) (`PushOff`) | +18.3 | Handgelenk (+48.7) | 95 % | 5 % |  |
| 17 | Handgelenk nach innen beugen, Schmerz zwingt in die Knie (Nikyo) (`Nikyo`) | +15.1 | Handgelenk (+27.3) | 51 % | 13 % | ✓ |
| 18 | Hüftwurf (O-Goshi) (`HipThrow`) | +2.7 | Handgelenk (+5.3) | 31 % | 6 % |  |
| 19 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +1.3 | Würgen (+1.3) | 95 % | 18 % |  |
| 20 | Finger in die Augen (`EyePoke`) | +0.0 | Handgelenk (+0.0) | 25 % | 2 % |  |
| 21 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 40 % | 0 % | ✓ |

## Judo

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners (`SeoiNage`) | +74.8 | Handgelenk (+86.0) | 40 % | 29 % | ✓ |
| 2 | Innenschenkelwurf (Uchi-Mata) (`UchiMata`) | +73.2 | Handgelenk (+84.7) | 38 % | 26 % | ✓ |
| 3 | Grosse Innensichel (O-Uchi-Gari) (`OuchiGari`) | +57.2 | Ecke (Schläge) (+86.0) | 40 % | 7 % | ✓ |
| 4 | Gewicht senken, Hüfte raus (`DropWeight`) | +53.0 | Umklammerung (+53.0) | 76 % | 10 % |  |
| 5 | Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | +47.8 | Ecke (Schläge) (+80.0) | 36 % | 8 % | ✓ |
| 6 | Griff am Daumen lösen (`GripReleaseThumb`) | +43.3 | Handgelenk (+43.3) | 87 % | 25 % |  |
| 7 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +38.3 | Boden (Mount) (+92.0) | 49 % | 29 % |  |
| 8 | Wegstossen (ohne Training) (`PushOff`) | +17.4 | Handgelenk (+48.7) | 95 % | 4 % |  |
| 9 | Fussfeger im richtigen Moment (De-Ashi-Barai) (`FootSweep`) | +11.1 | Handgelenk (+17.0) | 33 % | 3 % | ✓ |
| 10 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +10.7 | Handgelenk (+27.7) | 96 % | 16 % | ✓ |
| 11 | Hüftwurf (O-Goshi) (`HipThrow`) | +5.2 | Handgelenk (+8.7) | 35 % | 6 % |  |
| 12 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +2.0 | Würgen (+3.0) | 96 % | 18 % |  |
| 13 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +1.3 | Wand (+2.7) | 93 % | 6 % |  |
| 14 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.7 | Handgelenk (+1.7) | 95 % | 4 % |  |
| 15 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 94 % | 14 % | ✓ |

## Ringen

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Gewicht senken, Hüfte raus (`DropWeight`) | +62.7 | Umklammerung (+62.7) | 77 % | 13 % |  |
| 2 | Griff am Daumen lösen (`GripReleaseThumb`) | +44.3 | Handgelenk (+44.3) | 87 % | 24 % |  |
| 3 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +37.3 | Umklammerung (+89.0) | 48 % | 29 % |  |
| 4 | Umsteiger aus der Umklammerung: Hüfte raus, hinter den Gegner (Switch) (`StandingSwitch`) | +36.3 | Umklammerung (+36.3) | 93 % | 15 % | ✓ |
| 5 | Wegstossen (ohne Training) (`PushOff`) | +20.2 | Handgelenk (+53.0) | 96 % | 5 % |  |
| 6 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +13.0 | Handgelenk (+35.3) | 97 % | 17 % | ✓ |
| 7 | Hüftwurf (O-Goshi) (`HipThrow`) | +7.3 | Handgelenk (+11.3) | 35 % | 6 % |  |
| 8 | Einzelbeinangriff (Single-Leg-Takedown) (`SingleLeg`) | +6.2 | Handgelenk (+8.7) | 37 % | 4 % | ✓ |
| 9 | Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | +6.2 | Handgelenk (+9.0) | 35 % | 5 % | ✓ |
| 10 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +1.4 | Würgen (+3.7) | 96 % | 5 % |  |
| 11 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +1.3 | Wand (+3.0) | 93 % | 7 % |  |
| 12 | Hüftflucht (Shrimp) (`HipEscape`) | +0.0 | Handgelenk (+0.0) | 95 % | 9 % |  |
| 13 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 94 % | 14 % | ✓ |

## Aikido

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Griff am Daumen lösen (`GripReleaseThumb`) | +41.3 | Handgelenk (+41.3) | 86 % | 22 % |  |
| 2 | Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage) (`ShihoNage`) | +36.0 | Handgelenk (+36.0) | 38 % | 21 % | ✓ |
| 3 | Arm über den Ellbogen nach unten führen (Ikkyo) (`IkkyoArm`) | +30.2 | Handgelenk (+46.3) | 48 % | 17 % | ✓ |
| 4 | Handgelenkhebel mit Wurf (Kote-Gaeshi) (`WristLock`) | +21.6 | Handgelenk (+39.7) | 47 % | 13 % |  |
| 5 | Wegstossen (ohne Training) (`PushOff`) | +17.8 | Handgelenk (+50.0) | 94 % | 5 % |  |
| 6 | Handgelenk nach innen beugen, Schmerz zwingt in die Knie (Nikyo) (`Nikyo`) | +13.3 | Handgelenk (+27.3) | 50 % | 14 % | ✓ |
| 7 | Hüftwurf (O-Goshi) (`HipThrow`) | +3.0 | Wand (+3.3) | 32 % | 5 % |  |
| 8 | Atemwurf: Schwung des Gegners aufnehmen und umlenken (Kokyu-Nage) (`KokyuNage`) | +1.0 | Handgelenk (+1.7) | 29 % | 4 % | ✓ |
| 9 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 40 % | 0 % | ✓ |
| 10 | Eingangswurf: hinter den Gegner treten und umlenken (Irimi-Nage) (`IriminNage`) | +0.0 | Handgelenk (+0.0) | 30 % | 3 % | ✓ |

## Krav Maga

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +91.0 | Handgelenk (+99.7) | 60 % | 40 % |  |
| 2 | Handballenstoss ins Gesicht (`PalmStrike`) | +90.3 | Handgelenk (+94.7) | 71 % | 1 % |  |
| 3 | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | +89.5 | Handgelenk (+96.3) | 38 % | 2 % | ✓ |
| 4 | Kopfstoss (nach vorne oder hinten) (`Headbutt`) | +76.4 | Umklammerung (+92.7) | 70 % | 10 % |  |
| 5 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +61.7 | Umklammerung (+81.7) | 77 % | 5 % |  |
| 6 | Tritt in die Hoden (`GroinKick`) | +55.0 | Würgen (+64.3) | 40 % | 2 % |  |
| 7 | Gewicht senken, Hüfte raus (`DropWeight`) | +50.3 | Umklammerung (+50.3) | 76 % | 12 % |  |
| 8 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +49.8 | Handgelenk (+56.0) | 52 % | 0 % |  |
| 9 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +44.1 | Ecke (Schläge) (+48.0) | 36 % | 1 % | ✓ |
| 10 | Griff am Daumen lösen (`GripReleaseThumb`) | +42.0 | Handgelenk (+42.0) | 88 % | 22 % |  |
| 11 | Gerade Schläge (Jab, Cross) (`JabCross`) | +36.8 | Wand (+40.3) | 47 % | 1 % |  |
| 12 | Haken zum Kopf (`Hook`) | +27.3 | Handgelenk (+36.7) | 37 % | 1 % | ✓ |
| 13 | Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | +20.6 | Umklammerung (+60.3) | 90 % | 17 % | ✓ |
| 14 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +19.7 | Handgelenk (+28.3) | 39 % | 0 % |  |
| 15 | Wegstossen (ohne Training) (`PushOff`) | +16.7 | Handgelenk (+46.3) | 94 % | 5 % |  |
| 16 | Würgegriff: Arm hoch, unter dem Griff wegdrehen (360°-Befreiung) (`ChokeSpinOut`) | +2.3 | Würgen (+4.3) | 94 % | 22 % | ✓ |
| 17 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +2.3 | Würgen (+4.0) | 93 % | 15 % |  |
| 18 | Hammerfaust, auch von unten (`HammerFist`) | +0.0 | Handgelenk (+0.0) | 44 % | 1 % |  |
| 19 | Schlag auf Nase/Gesicht (`FaceStrike`) | +0.0 | Handgelenk (+0.0) | 32 % | 2 % |  |
| 20 | Finger in die Augen (`EyePoke`) | +0.0 | Handgelenk (+0.0) | 30 % | 2 % |  |

## Wing Tsun

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Handballenstoss ins Gesicht (`PalmStrike`) | +91.3 | Handgelenk (+96.3) | 70 % | 2 % |  |
| 2 | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | +90.3 | Handgelenk (+97.7) | 38 % | 2 % | ✓ |
| 3 | Tritt in die Hoden (`GroinKick`) | +57.9 | Handgelenk (+67.0) | 40 % | 2 % |  |
| 4 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +53.5 | Umklammerung (+73.7) | 67 % | 3 % |  |
| 5 | Griff am Daumen lösen (`GripReleaseThumb`) | +42.3 | Handgelenk (+42.3) | 88 % | 22 % |  |
| 6 | Gerade Schläge (Jab, Cross) (`JabCross`) | +20.4 | Würgen (+30.3) | 48 % | 1 % |  |
| 7 | Wegstossen (ohne Training) (`PushOff`) | +19.8 | Handgelenk (+54.3) | 94 % | 5 % |  |
| 8 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +19.5 | Handgelenk (+32.0) | 39 % | 1 % |  |
| 9 | Arm des Gegners wegschlagen und kontrollieren (Pak Sao / Lap Sao) (`ChiSaoTrap`) | +8.7 | Handgelenk (+26.3) | 94 % | 17 % | ✓ |
| 10 | Schlag auf Nase/Gesicht (`FaceStrike`) | +0.0 | Handgelenk (+0.0) | 37 % | 2 % |  |
| 11 | Finger in die Augen (`EyePoke`) | +0.0 | Handgelenk (+0.0) | 30 % | 2 % |  |
| 12 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 45 % | 0 % | ✓ |

## MMA

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) | +90.6 | Würgen (+96.0) | 68 % | 32 % | ✓ |
| 2 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +68.6 | Handgelenk (+75.0) | 43 % | 1 % | ✓ |
| 3 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +61.1 | Umklammerung (+81.3) | 77 % | 5 % |  |
| 4 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +56.6 | Würgen (+59.0) | 35 % | 1 % | ✓ |
| 5 | Gewicht senken, Hüfte raus (`DropWeight`) | +53.0 | Umklammerung (+53.0) | 74 % | 10 % |  |
| 6 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +50.8 | Handgelenk (+59.0) | 53 % | 0 % |  |
| 7 | Gerade Schläge (Jab, Cross) (`JabCross`) | +47.6 | Wand (+52.0) | 45 % | 1 % |  |
| 8 | Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | +46.4 | Ecke (Schläge) (+76.3) | 36 % | 8 % | ✓ |
| 9 | Griff am Daumen lösen (`GripReleaseThumb`) | +45.0 | Handgelenk (+45.0) | 89 % | 25 % |  |
| 10 | Kimura-Griff an der Hand gegen die Umklammerung (`KimuraBearHug`) | +41.3 | Umklammerung (+41.3) | 92 % | 15 % | ✓ |
| 11 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +40.3 | Boden (Mount) (+95.7) | 56 % | 40 % |  |
| 12 | Haken zum Kopf (`Hook`) | +35.3 | Handgelenk (+39.0) | 35 % | 1 % | ✓ |
| 13 | Umsteiger aus der Umklammerung: Hüfte raus, hinter den Gegner (Switch) (`StandingSwitch`) | +35.0 | Umklammerung (+35.0) | 93 % | 14 % | ✓ |
| 14 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +22.6 | Umklammerung (+33.3) | 38 % | 1 % |  |
| 15 | Wegstossen (ohne Training) (`PushOff`) | +17.0 | Handgelenk (+44.7) | 96 % | 5 % |  |
| 16 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +12.8 | Handgelenk (+32.0) | 96 % | 15 % | ✓ |
| 17 | Einzelbeinangriff (Single-Leg-Takedown) (`SingleLeg`) | +8.0 | Handgelenk (+10.7) | 39 % | 5 % | ✓ |
| 18 | Hüftwurf (O-Goshi) (`HipThrow`) | +7.1 | Handgelenk (+11.3) | 34 % | 6 % |  |
| 19 | Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | +5.4 | Handgelenk (+7.7) | 34 % | 5 % | ✓ |
| 20 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +2.2 | Würgen (+3.3) | 96 % | 16 % |  |
| 21 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +1.1 | Würgen (+3.3) | 95 % | 4 % |  |
| 22 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +0.7 | Ecke (Schläge) (+0.7) | 45 % | 0 % |  |
| 23 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.7 | Wand (+1.7) | 92 % | 6 % |  |
| 24 | Hüftflucht (Shrimp) (`HipEscape`) | +0.0 | Handgelenk (+0.0) | 95 % | 10 % |  |
| 25 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 94 % | 15 % | ✓ |
| 26 | Schlag abtauchen und gleichzeitig kontern (Slip & Counter) (`SlipCounter`) | +0.0 | Ecke (Schläge) (+0.0) | 39 % | 0 % | ✓ |

## Robustheit (Sensitivitätsanalyse)

12 Ziehungen, in jeder werden alle Kennzahlen jeder Technik (Trefferquote, Schaden, Betäubung, Griff lösen, Gleichgewicht, Abstand) zufällig um bis zu ±20 % verändert und die Stärken/Verteidigung pro Stil um bis zu ±50 %, die gemessenen Kraftverhältnisse um ±20 %, die Stress-Annahmen um ±50 %. 150 Episoden pro Zelle. **Gleiche beste Technik** = wie oft die Nummer 1 dieselbe bleibt, **unter den ersten zwei** = wie oft sie mindestens Platz 2 bleibt, **Rangkorrelation** = Spearman zwischen der Rangliste oben und der gestörten (1 = identische Reihenfolge).

| Stil | beste Technik (oben) | gleiche beste Technik | unter den ersten zwei | Rangkorrelation | andere Sieger |
|---|---|---:|---:|---:|---|
| Untrainiert | `PushOff` | 100 % | 100 % | 1.00 | – |
| Boxen | `BodyHook` | 92 % | 100 % | 0.96 | Uppercut (1×) |
| Kickboxen | `KneeGroin` | 100 % | 100 % | 0.95 | – |
| Muay Thai | `KneeGroin` | 92 % | 100 % | 0.95 | ClinchKnee (1×) |
| Karate | `PalmStrike` | 83 % | 100 % | 0.97 | FrontKick (2×) |
| Taekwondo | `FrontKick` | 83 % | 100 % | 0.93 | SideKick (2×) |
| BJJ | `DropWeight` | 75 % | 100 % | 0.96 | GripReleaseThumb (2×), KimuraBearHug (1×) |
| Ju-Jutsu | `KneeGroin` | 58 % | 100 % | 0.96 | ThroatStrike (3×), PalmStrike (2×) |
| Judo | `SeoiNage` | 67 % | 83 % | 0.97 | UchiMata (3×), OuchiGari (1×) |
| Ringen | `DropWeight` | 92 % | 100 % | 0.97 | GripReleaseThumb (1×) |
| Aikido | `GripReleaseThumb` | 67 % | 100 % | 0.95 | ShihoNage (2×), IkkyoArm (2×) |
| Krav Maga | `KneeGroin` | 42 % | 100 % | 0.98 | ThroatStrike (4×), PalmStrike (3×) |
| Wing Tsun | `PalmStrike` | 33 % | 100 % | 0.98 | ThroatStrike (8×) |
| MMA | `ClinchKnee` | 100 % | 100 % | 0.96 | – |

**Lesart:** Bleibt die beste Technik in den meisten Ziehungen dieselbe und ist die Rangkorrelation hoch (über 0.8), hängt das Ergebnis nicht an den genauen Zahlen, sondern an der Art der Technik. Wo die Sieger wechseln, liegen mehrere Techniken praktisch gleichauf und die Reihenfolge zwischen ihnen ist nicht belastbar.

