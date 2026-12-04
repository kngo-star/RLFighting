# Test: Wie sehr hängen die Ergebnisse an Augen, Leiste und Kehlkopf?

*Automatisch erzeugt mit `mono simcheck.exe massfloor 500 docs/EMPFINDLICHE_ZIELE.md` (SimCheck.cs). Nicht von Hand ändern.*

Krav Maga und Wing Tsun liegen in allen Auswertungen vorne. Beide haben viele Techniken gegen empfindliche Ziele. Im Modell gelten für diese Techniken zwei Annahmen: (1) Sie wirken fast unabhängig von der Grösse des Angreifers (`MassScaling` unter 0.2) und (2) sie betäuben stark (`StunFactor` 1.2–1.6, eine Gerade 0.4). Hier wird jede Annahme einzeln abgeschwächt. Politik *flee*: zufällige erlaubte Technik, solange festgehalten, sonst wegrennen (500 Episoden je Szenario und Stil, Ø über alle 6 Szenarien). Alle Realismus-Erweiterungen (MODELL.md 3c) sind an. Rang in Klammern.

Betroffene Techniken: `KneeGroin` (MassScaling 0.15, StunFactor 1.5), `FaceStrike` (MassScaling 0.00, StunFactor 1.2), `Bite` (MassScaling 0.00, StunFactor 1.2), `EyePoke` (MassScaling 0.00, StunFactor 1.6), `GroinKick` (MassScaling 0.10, StunFactor 1.6), `ThroatStrike` (MassScaling 0.10, StunFactor 1.4).

## A. Annahme 1: kraftunabhängig

Jede Technik verliert mit der Grösse des Angreifers mindestens so viel Wirkung wie mit `MassScaling` (und `StrengthScaling`) = x. «alle voll kraftabhängig» = auch ein Stoss in die Augen wirkt gegen einen 1.5-mal so schweren Angreifer nur noch zu 2/3. Grösse 1.5×.

| Stil | wie im Modell | mind. 0.5 | alle voll kraftabhängig |
|---|---:|---:|---:|
| Wing Tsun | 97 % (1) | 96 % (1) | 93 % (1) |
| Krav Maga | 96 % (2) | 94 % (2) | 90 % (2) |
| Ju-Jutsu | 75 % (3) | 73 % (3) | 58 % (4) |
| Muay Thai | 69 % (4) | 67 % (4) | 60 % (3) |
| Alle Techniken | 64 % (5) | 59 % (6) | 44 % (7) |
| Karate | 63 % (6) | 64 % (5) | 52 % (6) |
| MMA | 60 % (7) | 58 % (8) | 42 % (8) |
| Kickboxen | 60 % (8) | 59 % (7) | 55 % (5) |
| Judo | 52 % (9) | 50 % (9) | 37 % (10) |
| Boxen | 44 % (10) | 44 % (10) | 38 % (9) |
| Ringen | 43 % (11) | 41 % (11) | 30 % (12) |
| Taekwondo | 41 % (12) | 41 % (12) | 32 % (11) |
| BJJ | 38 % (13) | 37 % (13) | 27 % (13) |
| Aikido | 16 % (14) | 15 % (14) | 8 % (14) |
| Untrainiert | 5 % (15) | 5 % (15) | 4 % (15) |

## B. Annahme 2: starke Wirkung

Schaden und Betäubung dieser Techniken werden verkleinert (× 0.5 = halb so wirksam wie angenommen). Grösse 1.5×.

| Stil | wie im Modell | Wirkung × 0.5 | Wirkung × 0.33 | Wirkung × 0.25 |
|---|---:|---:|---:|---:|
| Wing Tsun | 97 % (1) | 87 % (1) | 73 % (1) | 62 % (2) |
| Krav Maga | 96 % (2) | 81 % (2) | 65 % (2) | 59 % (4) |
| Ju-Jutsu | 75 % (3) | 56 % (6) | 50 % (8) | 51 % (8) |
| Muay Thai | 69 % (4) | 62 % (4) | 59 % (5) | 57 % (5) |
| Alle Techniken | 64 % (5) | 47 % (9) | 44 % (10) | 41 % (12) |
| Karate | 63 % (6) | 63 % (3) | 63 % (3) | 63 % (1) |
| MMA | 60 % (7) | 60 % (5) | 60 % (4) | 60 % (3) |
| Kickboxen | 60 % (8) | 56 % (7) | 54 % (6) | 52 % (6) |
| Judo | 52 % (9) | 52 % (8) | 52 % (7) | 52 % (7) |
| Boxen | 44 % (10) | 44 % (10) | 44 % (9) | 44 % (9) |
| Ringen | 43 % (11) | 43 % (11) | 43 % (11) | 43 % (10) |
| Taekwondo | 41 % (12) | 41 % (12) | 41 % (12) | 41 % (11) |
| BJJ | 38 % (13) | 38 % (13) | 38 % (13) | 38 % (13) |
| Aikido | 16 % (14) | 16 % (14) | 16 % (14) | 16 % (14) |
| Untrainiert | 5 % (15) | 5 % (15) | 5 % (15) | 5 % (15) |

## Fazit

- **Kraftunabhängigkeit ist nicht der Grund.** Selbst wenn jede Technik voll von der Grösse des Angreifers abhängt, bleiben Wing Tsun (93 %) und Krav Maga (90 %) klar vorne.
- **Der Grund ist die angenommene Wirkung.** Wirken Treffer an Augen, Leiste und Kehlkopf nur halb so stark wie angenommen, bleiben die beiden zwar vorne, aber nur noch knapp vor Karate und Muay Thai. Bei einem Drittel teilen sich vier Stile die Spitze. Ab einem Viertel liegt Karate vorne.
- **Robust sind:** die Reihenfolge der Stile ohne solche Techniken (Karate, MMA, Judo, Boxen, Ringen, Taekwondo, BJJ, Aikido bleiben gleich) und dass jeder Stil viel besser ist als kein Training.
- **Für den Expertencheck** (`docs/EXPERTENCHECK.md`, Teil E) ist darum die wichtigste Frage nicht «hängt es von der Grösse ab?», sondern **«wie zuverlässig setzt ein Treffer in Augen oder Leiste einen Angreifer kurz ausser Gefecht?»**. Liegt die Antwort unter der Hälfte unserer Annahme, ändert sich die Empfehlung.
