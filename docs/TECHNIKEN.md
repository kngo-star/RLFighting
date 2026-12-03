# Wirksamkeit der Techniken pro Kampfstil

*Automatisch erzeugt mit `mono simcheck.exe techniques 1.5 300 docs/TECHNIKEN.md` (TechniqueRanking.cs). Nicht von Hand ändern.*

Die grössere Person ist 1.5-mal so schwer. 300 Episoden pro Stil, Technik und Szenario, Modell = Standard (nicht kalibriert), Technik-Katalog = voll.

**So ist es gerechnet:** Die kleinere Person setzt in jeder Lage, in der es geht, *nur diese eine Technik* ein und flieht sonst. Verglichen wird mit reinem Fliehen ohne Technik (gleiche Zufallszahlen). **Nutzen** = Unterschied der Fluchtquote in Prozentpunkten, gemittelt über die Szenarien, in denen die Technik zum Einsatz kam. So zeigt sich der Beitrag jeder Technik für sich allein. Kombinationen, wie sie der trainierte Agent lernt, sind meist noch besser. Seine Rangliste steht im StatsHUD (Tab «Techniken», Spalte «entscheidend»).

**Wichtig:** Alle Kennzahlen der Techniken sind Modellannahmen (docs/MODELL.md). Die Rangliste zeigt, was *im Modell* wirkt, und ist kein Beweis für die echte Welt.

## Beste Technik pro Stil

| Stil | beste Technik | Nutzen | stärkstes Szenario | zweitbeste |
|---|---|---:|---|---|
| Untrainiert | Wegstossen (ohne Training) (`PushOff`) | +17.8 | Handgelenk (+49.3) | Hammerfaust, auch von unten (`HammerFist`) (+0.0) |
| Boxen | Gerade Schläge (Jab, Cross) (`JabCross`) | +41.9 | Wand (+45.0) | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) (+41.8) |
| Kickboxen | Kniestoss in Leiste/Körper (`KneeGroin`) | +92.5 | Handgelenk (+98.3) | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) (+43.3) |
| Muay Thai | Kniestoss in Leiste/Körper (`KneeGroin`) | +93.6 | Handgelenk (+98.3) | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) (+69.9) |
| Karate | Handballenstoss ins Gesicht (`PalmStrike`) | +64.3 | Handgelenk (+77.0) | Ellbogenschlag (auch nach hinten) (`Elbow`) (+43.7) |
| Taekwondo | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +19.1 | Handgelenk (+32.7) | Wegstossen (ohne Training) (`PushOff`) (+17.9) |
| BJJ | Gewicht senken, Hüfte raus (`DropWeight`) | +46.0 | Umklammerung (+46.0) | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) (+45.4) |
| Ju-Jutsu | Kniestoss in Leiste/Körper (`KneeGroin`) | +94.1 | Handgelenk (+99.7) | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) (+88.4) |
| Judo | Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners (`SeoiNage`) | +64.1 | Handgelenk (+77.7) | Grosse Innensichel (O-Uchi-Gari) (`OuchiGari`) (+51.0) |
| Ringen | Gewicht senken, Hüfte raus (`DropWeight`) | +46.3 | Umklammerung (+46.3) | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) (+43.0) |
| Aikido | Griff am Daumen lösen (`GripReleaseThumb`) | +43.0 | Handgelenk (+43.0) | Wegstossen (ohne Training) (`PushOff`) (+18.6) |
| Krav Maga | Kniestoss in Leiste/Körper (`KneeGroin`) | +93.9 | Handgelenk (+98.0) | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) (+86.4) |
| Wing Tsun | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | +85.8 | Handgelenk (+91.3) | Handballenstoss ins Gesicht (`PalmStrike`) (+64.4) |
| MMA | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) | +68.3 | Ecke (Schläge) (+77.7) | Gewicht senken, Hüfte raus (`DropWeight`) (+48.0) |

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
| 1 | Gerade Schläge (Jab, Cross) (`JabCross`) | +41.9 | Wand (+45.0) | 56 % | 1 % |  |
| 2 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +41.8 | Wand (+46.0) | 41 % | 1 % | ✓ |
| 3 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +41.6 | Handgelenk (+46.7) | 47 % | 1 % | ✓ |
| 4 | Haken zum Kopf (`Hook`) | +39.3 | Handgelenk (+48.7) | 43 % | 1 % | ✓ |
| 5 | Wegstossen (ohne Training) (`PushOff`) | +17.4 | Handgelenk (+47.0) | 94 % | 5 % |  |
| 6 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.1 | Handgelenk (+0.3) | 94 % | 4 % |  |

## Kickboxen

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +92.5 | Handgelenk (+98.3) | 53 % | 35 % |  |
| 2 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +43.3 | Ecke (Schläge) (+50.7) | 41 % | 1 % | ✓ |
| 3 | Gerade Schläge (Jab, Cross) (`JabCross`) | +41.3 | Ecke (Schläge) (+47.7) | 56 % | 1 % |  |
| 4 | Haken zum Kopf (`Hook`) | +39.8 | Handgelenk (+55.0) | 43 % | 1 % | ✓ |
| 5 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +39.6 | Handgelenk (+46.7) | 47 % | 1 % | ✓ |
| 6 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +20.0 | Handgelenk (+37.7) | 46 % | 1 % |  |
| 7 | Wegstossen (ohne Training) (`PushOff`) | +17.4 | Handgelenk (+49.0) | 94 % | 5 % |  |
| 8 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +8.3 | Ecke (Schläge) (+8.3) | 35 % | 0 % | ✓ |
| 9 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +3.0 | Handgelenk (+5.3) | 48 % | 0 % |  |
| 10 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +0.3 | Ecke (Schläge) (+0.3) | 46 % | 0 % |  |

## Muay Thai

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +93.6 | Handgelenk (+98.3) | 53 % | 33 % |  |
| 2 | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) | +69.9 | Ecke (Schläge) (+76.3) | 63 % | 7 % | ✓ |
| 3 | Feger aus dem Clinch (Muay-Thai-Dump) (`ClinchSweep`) | +63.1 | Würgen (+63.7) | 41 % | 15 % | ✓ |
| 4 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +43.1 | Ecke (Schläge) (+48.0) | 41 % | 1 % | ✓ |
| 5 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +42.5 | Umklammerung (+70.7) | 69 % | 3 % |  |
| 6 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +41.9 | Handgelenk (+48.3) | 47 % | 1 % | ✓ |
| 7 | Haken zum Kopf (`Hook`) | +40.9 | Handgelenk (+47.7) | 43 % | 1 % | ✓ |
| 8 | Gerade Schläge (Jab, Cross) (`JabCross`) | +40.3 | Ecke (Schläge) (+43.7) | 56 % | 1 % |  |
| 9 | Wegstossen (ohne Training) (`PushOff`) | +17.3 | Handgelenk (+50.3) | 93 % | 5 % |  |
| 10 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +6.0 | Ecke (Schläge) (+6.0) | 34 % | 0 % | ✓ |
| 11 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +1.8 | Handgelenk (+3.0) | 49 % | 0 % |  |
| 12 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.1 | Wand (+0.3) | 89 % | 6 % |  |
| 13 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +0.0 | Ecke (Schläge) (+0.0) | 47 % | 0 % |  |
| 14 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.0 | Handgelenk (+0.0) | 94 % | 4 % |  |

## Karate

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Handballenstoss ins Gesicht (`PalmStrike`) | +64.3 | Handgelenk (+77.0) | 65 % | 1 % |  |
| 2 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +43.7 | Umklammerung (+66.7) | 69 % | 4 % |  |
| 3 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +18.7 | Handgelenk (+31.0) | 46 % | 1 % |  |
| 4 | Wegstossen (ohne Training) (`PushOff`) | +18.1 | Handgelenk (+48.3) | 94 % | 5 % |  |
| 5 | Fussfeger im richtigen Moment (De-Ashi-Barai) (`FootSweep`) | +6.4 | Handgelenk (+12.0) | 37 % | 3 % | ✓ |
| 6 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +5.7 | Ecke (Schläge) (+5.7) | 32 % | 0 % | ✓ |
| 7 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +3.3 | Handgelenk (+5.0) | 48 % | 0 % |  |
| 8 | Drehtritt rückwärts mit der Ferse (Ushiro-Mawashi-Geri / Dwit Huryeo Chagi) (`SpinningBackKick`) | +3.0 | Ecke (Schläge) (+3.0) | 29 % | 0 % | ✓ |
| 9 | Seitwärtstritt (Yop Chagi / Yoko-Geri) (`SideKick`) | +0.7 | Ecke (Schläge) (+0.7) | 42 % | 0 % |  |
| 10 | Karate-Fauststoss (Gyaku-Zuki) mit Hüfteinsatz (`ReversePunch`) | +0.0 | Handgelenk (+0.0) | 55 % | 1 % |  |
| 11 | Hammerfaust, auch von unten (`HammerFist`) | +0.0 | Handgelenk (+0.0) | 51 % | 1 % |  |
| 12 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 49 % | 0 % | ✓ |

## Taekwondo

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +19.1 | Handgelenk (+32.7) | 46 % | 1 % |  |
| 2 | Wegstossen (ohne Training) (`PushOff`) | +17.9 | Handgelenk (+48.0) | 94 % | 5 % |  |
| 3 | Halbkreistritt zum Kopf (High Kick, Mawashi-Geri jodan) (`RoundKickHead`) | +7.0 | Ecke (Schläge) (+7.0) | 34 % | 0 % | ✓ |
| 4 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +5.7 | Handgelenk (+10.3) | 51 % | 0 % |  |
| 5 | Drehtritt rückwärts mit der Ferse (Ushiro-Mawashi-Geri / Dwit Huryeo Chagi) (`SpinningBackKick`) | +2.7 | Ecke (Schläge) (+2.7) | 27 % | 0 % | ✓ |
| 6 | Seitwärtstritt (Yop Chagi / Yoko-Geri) (`SideKick`) | +1.3 | Ecke (Schläge) (+1.3) | 40 % | 0 % |  |
| 7 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +1.3 | Ecke (Schläge) (+1.3) | 46 % | 0 % |  |
| 8 | Karate-Fauststoss (Gyaku-Zuki) mit Hüfteinsatz (`ReversePunch`) | +0.0 | Handgelenk (+0.0) | 55 % | 1 % |  |

## BJJ

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Gewicht senken, Hüfte raus (`DropWeight`) | +46.0 | Umklammerung (+46.0) | 81 % | 10 % |  |
| 2 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +45.4 | Umklammerung (+93.0) | 50 % | 28 % |  |
| 3 | Griff am Daumen lösen (`GripReleaseThumb`) | +38.7 | Handgelenk (+38.7) | 87 % | 22 % |  |
| 4 | Kimura-Griff an der Hand gegen die Umklammerung (`KimuraBearHug`) | +33.7 | Umklammerung (+33.7) | 86 % | 15 % | ✓ |
| 5 | Wegstossen (ohne Training) (`PushOff`) | +19.0 | Handgelenk (+52.3) | 94 % | 5 % |  |
| 6 | Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | +18.6 | Umklammerung (+61.7) | 90 % | 19 % | ✓ |
| 7 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +12.7 | Handgelenk (+31.7) | 94 % | 17 % | ✓ |
| 8 | Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | +3.0 | Handgelenk (+5.0) | 37 % | 4 % | ✓ |
| 9 | Hüftwurf (O-Goshi) (`HipThrow`) | +2.4 | Handgelenk (+4.3) | 37 % | 6 % |  |
| 10 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.2 | Wand (+0.7) | 90 % | 6 % |  |
| 11 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +0.0 | Würgen (+0.0) | 94 % | 15 % |  |
| 12 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.0 | Handgelenk (+0.0) | 94 % | 5 % |  |
| 13 | Hüftflucht (Shrimp) (`HipEscape`) | +0.0 | Handgelenk (+0.0) | 94 % | 9 % |  |
| 14 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 93 % | 14 % | ✓ |

## Ju-Jutsu

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +94.1 | Handgelenk (+99.7) | 55 % | 35 % |  |
| 2 | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | +88.4 | Handgelenk (+93.7) | 36 % | 2 % | ✓ |
| 3 | Handballenstoss ins Gesicht (`PalmStrike`) | +65.8 | Handgelenk (+75.0) | 65 % | 2 % |  |
| 4 | Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners (`SeoiNage`) | +63.0 | Handgelenk (+74.7) | 34 % | 20 % | ✓ |
| 5 | Tritt in die Hoden (`GroinKick`) | +54.9 | Handgelenk (+66.0) | 44 % | 2 % |  |
| 6 | Gewicht senken, Hüfte raus (`DropWeight`) | +48.7 | Umklammerung (+48.7) | 81 % | 11 % |  |
| 7 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +43.2 | Boden (Mount) (+92.0) | 50 % | 28 % |  |
| 8 | Griff am Daumen lösen (`GripReleaseThumb`) | +41.0 | Handgelenk (+41.0) | 88 % | 23 % |  |
| 9 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +40.9 | Umklammerung (+68.0) | 69 % | 3 % |  |
| 10 | Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | +36.4 | Ecke (Schläge) (+68.3) | 39 % | 7 % | ✓ |
| 11 | Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage) (`ShihoNage`) | +25.3 | Handgelenk (+25.3) | 40 % | 15 % | ✓ |
| 12 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +19.4 | Handgelenk (+34.0) | 46 % | 1 % |  |
| 13 | Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | +19.3 | Umklammerung (+63.3) | 91 % | 18 % | ✓ |
| 14 | Arm über den Ellbogen nach unten führen (Ikkyo) (`IkkyoArm`) | +19.1 | Handgelenk (+26.7) | 47 % | 12 % | ✓ |
| 15 | Wegstossen (ohne Training) (`PushOff`) | +15.9 | Handgelenk (+45.3) | 94 % | 4 % |  |
| 16 | Handgelenkhebel mit Wurf (Kote-Gaeshi) (`WristLock`) | +7.8 | Handgelenk (+17.7) | 49 % | 11 % |  |
| 17 | Hüftwurf (O-Goshi) (`HipThrow`) | +1.6 | Handgelenk (+3.3) | 36 % | 6 % |  |
| 18 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +0.0 | Würgen (+0.0) | 94 % | 16 % |  |
| 19 | Finger in die Augen (`EyePoke`) | +0.0 | Handgelenk (+0.0) | 28 % | 2 % |  |
| 20 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 48 % | 0 % | ✓ |

## Judo

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Schulterwurf (Seoi-Nage), nutzt den Schwung des Gegners (`SeoiNage`) | +64.1 | Handgelenk (+77.7) | 35 % | 21 % | ✓ |
| 2 | Grosse Innensichel (O-Uchi-Gari) (`OuchiGari`) | +51.0 | Ecke (Schläge) (+78.0) | 43 % | 7 % | ✓ |
| 3 | Gewicht senken, Hüfte raus (`DropWeight`) | +48.0 | Umklammerung (+48.0) | 81 % | 12 % |  |
| 4 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +45.3 | Umklammerung (+94.0) | 52 % | 30 % |  |
| 5 | Griff am Daumen lösen (`GripReleaseThumb`) | +35.3 | Handgelenk (+35.3) | 86 % | 20 % |  |
| 6 | Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | +35.1 | Ecke (Schläge) (+63.0) | 36 % | 7 % | ✓ |
| 7 | Wegstossen (ohne Training) (`PushOff`) | +18.3 | Handgelenk (+50.0) | 94 % | 5 % |  |
| 8 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +11.6 | Handgelenk (+29.7) | 94 % | 17 % | ✓ |
| 9 | Fussfeger im richtigen Moment (De-Ashi-Barai) (`FootSweep`) | +5.3 | Handgelenk (+11.7) | 37 % | 3 % | ✓ |
| 10 | Hüftwurf (O-Goshi) (`HipThrow`) | +1.9 | Handgelenk (+4.0) | 37 % | 6 % |  |
| 11 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.2 | Wand (+0.7) | 89 % | 6 % |  |
| 12 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +0.0 | Würgen (+0.0) | 94 % | 15 % |  |
| 13 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.0 | Handgelenk (+0.0) | 94 % | 5 % |  |
| 14 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 93 % | 14 % | ✓ |

## Ringen

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Gewicht senken, Hüfte raus (`DropWeight`) | +46.3 | Umklammerung (+46.3) | 81 % | 11 % |  |
| 2 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +43.0 | Boden (Mount) (+93.0) | 49 % | 28 % |  |
| 3 | Griff am Daumen lösen (`GripReleaseThumb`) | +40.7 | Handgelenk (+40.7) | 88 % | 23 % |  |
| 4 | Umsteiger aus der Umklammerung: Hüfte raus, hinter den Gegner (Switch) (`StandingSwitch`) | +24.3 | Umklammerung (+24.3) | 86 % | 14 % | ✓ |
| 5 | Wegstossen (ohne Training) (`PushOff`) | +17.6 | Handgelenk (+49.0) | 94 % | 5 % |  |
| 6 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +10.9 | Handgelenk (+27.0) | 95 % | 17 % | ✓ |
| 7 | Hüftwurf (O-Goshi) (`HipThrow`) | +2.3 | Handgelenk (+4.0) | 37 % | 6 % |  |
| 8 | Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | +2.0 | Handgelenk (+3.0) | 37 % | 5 % | ✓ |
| 9 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.1 | Wand (+0.3) | 90 % | 6 % |  |
| 10 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.1 | Wand (+0.3) | 94 % | 5 % |  |
| 11 | Hüftflucht (Shrimp) (`HipEscape`) | +0.0 | Handgelenk (+0.0) | 95 % | 9 % |  |
| 12 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 93 % | 13 % | ✓ |

## Aikido

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Griff am Daumen lösen (`GripReleaseThumb`) | +43.0 | Handgelenk (+43.0) | 86 % | 22 % |  |
| 2 | Wegstossen (ohne Training) (`PushOff`) | +18.6 | Handgelenk (+52.0) | 94 % | 5 % |  |
| 3 | Arm über den Ellbogen nach unten führen (Ikkyo) (`IkkyoArm`) | +17.7 | Handgelenk (+26.3) | 47 % | 13 % | ✓ |
| 4 | Vier-Richtungen-Wurf über den gehaltenen Arm (Shiho-Nage) (`ShihoNage`) | +17.0 | Handgelenk (+17.0) | 36 % | 13 % | ✓ |
| 5 | Handgelenkhebel mit Wurf (Kote-Gaeshi) (`WristLock`) | +8.8 | Handgelenk (+20.7) | 50 % | 12 % |  |
| 6 | Hüftwurf (O-Goshi) (`HipThrow`) | +2.1 | Handgelenk (+5.3) | 37 % | 6 % |  |
| 7 | Eingangswurf: hinter den Gegner treten und umlenken (Irimi-Nage) (`IriminNage`) | +0.2 | Handgelenk (+0.3) | 35 % | 3 % | ✓ |
| 8 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 48 % | 0 % | ✓ |

## Krav Maga

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Kniestoss in Leiste/Körper (`KneeGroin`) | +93.9 | Handgelenk (+98.0) | 54 % | 35 % |  |
| 2 | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | +86.4 | Handgelenk (+95.3) | 36 % | 2 % | ✓ |
| 3 | Handballenstoss ins Gesicht (`PalmStrike`) | +63.8 | Handgelenk (+76.7) | 65 % | 1 % |  |
| 4 | Tritt in die Hoden (`GroinKick`) | +54.2 | Würgen (+63.3) | 44 % | 2 % |  |
| 5 | Gewicht senken, Hüfte raus (`DropWeight`) | +47.3 | Umklammerung (+47.3) | 82 % | 11 % |  |
| 6 | Kopfstoss (nach vorne oder hinten) (`Headbutt`) | +43.5 | Umklammerung (+72.7) | 60 % | 7 % |  |
| 7 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +42.7 | Ecke (Schläge) (+50.0) | 41 % | 1 % | ✓ |
| 8 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +42.3 | Umklammerung (+72.3) | 69 % | 3 % |  |
| 9 | Gerade Schläge (Jab, Cross) (`JabCross`) | +41.8 | Ecke (Schläge) (+46.0) | 56 % | 1 % |  |
| 10 | Griff am Daumen lösen (`GripReleaseThumb`) | +41.7 | Handgelenk (+41.7) | 88 % | 23 % |  |
| 11 | Haken zum Kopf (`Hook`) | +40.5 | Handgelenk (+53.0) | 43 % | 1 % | ✓ |
| 12 | Wegstossen (ohne Training) (`PushOff`) | +19.0 | Handgelenk (+51.7) | 94 % | 5 % |  |
| 13 | Einzelne Finger aufhebeln, bis der Griff aufgeht (`FingerPeel`) | +17.4 | Umklammerung (+54.3) | 91 % | 17 % | ✓ |
| 14 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +16.4 | Handgelenk (+28.0) | 46 % | 1 % |  |
| 15 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +4.0 | Handgelenk (+7.3) | 49 % | 0 % |  |
| 16 | Hammerfaust, auch von unten (`HammerFist`) | +0.0 | Handgelenk (+0.0) | 51 % | 1 % |  |
| 17 | Schlag auf Nase/Gesicht (`FaceStrike`) | +0.0 | Handgelenk (+0.0) | 36 % | 2 % |  |
| 18 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +0.0 | Würgen (+0.0) | 93 % | 16 % |  |
| 19 | Finger in die Augen (`EyePoke`) | +0.0 | Handgelenk (+0.0) | 28 % | 2 % |  |
| 20 | Würgegriff: Arm hoch, unter dem Griff wegdrehen (360°-Befreiung) (`ChokeSpinOut`) | +0.0 | Würgen (+0.0) | 94 % | 19 % | ✓ |

## Wing Tsun

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Stoss gegen den Kehlkopf (Handkante oder Fingerspitzen) (`ThroatStrike`) | +85.8 | Handgelenk (+91.3) | 36 % | 2 % | ✓ |
| 2 | Handballenstoss ins Gesicht (`PalmStrike`) | +64.4 | Handgelenk (+71.0) | 64 % | 2 % |  |
| 3 | Tritt in die Hoden (`GroinKick`) | +55.2 | Handgelenk (+63.3) | 44 % | 2 % |  |
| 4 | Gerade Schläge (Jab, Cross) (`JabCross`) | +41.0 | Ecke (Schläge) (+46.0) | 56 % | 1 % |  |
| 5 | Griff am Daumen lösen (`GripReleaseThumb`) | +40.3 | Handgelenk (+40.3) | 85 % | 23 % |  |
| 6 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +40.1 | Umklammerung (+69.3) | 68 % | 3 % |  |
| 7 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +18.2 | Handgelenk (+33.3) | 46 % | 1 % |  |
| 8 | Wegstossen (ohne Training) (`PushOff`) | +17.3 | Handgelenk (+48.0) | 94 % | 5 % |  |
| 9 | Arm des Gegners wegschlagen und kontrollieren (Pak Sao / Lap Sao) (`ChiSaoTrap`) | +4.9 | Handgelenk (+18.7) | 94 % | 18 % | ✓ |
| 10 | Schlag auf Nase/Gesicht (`FaceStrike`) | +0.0 | Handgelenk (+0.0) | 36 % | 2 % |  |
| 11 | Finger in die Augen (`EyePoke`) | +0.0 | Handgelenk (+0.0) | 28 % | 2 % |  |
| 12 | Handkantenschlag an Hals/Schläfe (Shuto-Uchi) (`KnifeHand`) | +0.0 | Handgelenk (+0.0) | 48 % | 0 % | ✓ |

## MMA

Nur fliehen (Basis): Handgelenk 0 % · Wand 0 % · Umklammerung 0 % · Würgen 0 % · Boden (Mount) 0 % · Ecke (Schläge) 0 %

| # | Technik | Nutzen | bestes Szenario | Treffer/Wirkung | löst Griff | neu |
|---:|---|---:|---|---:|---:|:---:|
| 1 | Knie aus dem Thai-Clinch (Kopf runterziehen) (`ClinchKnee`) | +68.3 | Ecke (Schläge) (+77.7) | 65 % | 7 % | ✓ |
| 2 | Gewicht senken, Hüfte raus (`DropWeight`) | +48.0 | Umklammerung (+48.0) | 80 % | 12 % |  |
| 3 | Brücke und Rolle aus dem Mount (Upa) (`BridgeRoll`) | +44.5 | Boden (Mount) (+95.3) | 52 % | 30 % |  |
| 4 | Aufwärtshaken ans Kinn, auch auf kurze Distanz (`Uppercut`) | +43.1 | Ecke (Schläge) (+45.7) | 41 % | 1 % | ✓ |
| 5 | Leberhaken (lähmt kurz, auch bei grösseren Gegnern) (`BodyHook`) | +42.3 | Handgelenk (+47.7) | 47 % | 1 % | ✓ |
| 6 | Gerade Schläge (Jab, Cross) (`JabCross`) | +42.1 | Wand (+47.7) | 56 % | 1 % |  |
| 7 | Ellbogenschlag (auch nach hinten) (`Elbow`) | +41.0 | Umklammerung (+67.0) | 68 % | 3 % |  |
| 8 | Haken zum Kopf (`Hook`) | +40.4 | Handgelenk (+47.0) | 44 % | 1 % | ✓ |
| 9 | Griff am Daumen lösen (`GripReleaseThumb`) | +36.3 | Handgelenk (+36.3) | 87 % | 23 % |  |
| 10 | Grosse Aussensichel (O-Soto-Gari) (`OsotoGari`) | +35.8 | Ecke (Schläge) (+67.7) | 38 % | 7 % | ✓ |
| 11 | Kimura-Griff an der Hand gegen die Umklammerung (`KimuraBearHug`) | +30.7 | Umklammerung (+30.7) | 84 % | 15 % | ✓ |
| 12 | Umsteiger aus der Umklammerung: Hüfte raus, hinter den Gegner (Switch) (`StandingSwitch`) | +22.7 | Umklammerung (+22.7) | 85 % | 14 % | ✓ |
| 13 | Tritt gegen Knie/Schienbein, Fussstampfer (`KickKnee`) | +19.1 | Handgelenk (+38.7) | 46 % | 1 % |  |
| 14 | Wegstossen (ohne Training) (`PushOff`) | +17.0 | Handgelenk (+45.7) | 94 % | 5 % |  |
| 15 | Arm wegziehen und seitlich am Gegner vorbei (Arm Drag) (`ArmDrag`) | +12.2 | Handgelenk (+32.3) | 94 % | 17 % | ✓ |
| 16 | Hüftwurf (O-Goshi) (`HipThrow`) | +3.1 | Handgelenk (+5.0) | 37 % | 6 % |  |
| 17 | Frontaltritt / Teep (stösst weg) (`FrontKick`) | +1.8 | Handgelenk (+2.7) | 48 % | 0 % |  |
| 18 | Beinangriff mit beiden Armen (Double-Leg-Takedown) (`DoubleLeg`) | +1.8 | Handgelenk (+3.0) | 37 % | 5 % | ✓ |
| 19 | Unterhaken und von der Wand wegdrehen (`Underhook`) | +0.1 | Ecke (Schläge) (+0.3) | 90 % | 6 % |  |
| 20 | Unterarm-Rahmen gegen Hals/Schulter (`Frame`) | +0.1 | Würgen (+0.3) | 94 % | 5 % |  |
| 21 | Halbkreistritt auf den Oberschenkel (Low Kick) (`RoundKickThigh`) | +0.0 | Ecke (Schläge) (+0.0) | 47 % | 0 % |  |
| 22 | Würgegriff aufreissen und wegdrehen (`ChokeDefense`) | +0.0 | Würgen (+0.0) | 94 % | 15 % |  |
| 23 | Hüftflucht (Shrimp) (`HipEscape`) | +0.0 | Handgelenk (+0.0) | 94 % | 9 % |  |
| 24 | Ellbogen-Knie-Flucht aus dem Mount in die Guard (`ElbowKneeEscape`) | +0.0 | Handgelenk (+0.0) | 93 % | 13 % | ✓ |

