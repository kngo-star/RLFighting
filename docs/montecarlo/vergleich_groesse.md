# Monte Carlo vs. Q-Learning nach Grösse des Angreifers

Fluchtquote im Test in %, Mittel über die 6 Notlagen (150 Test-Episoden pro Notlage) und 2 Seeds (± Streuung zwischen den Seeds). Je 5000 Trainings-Episoden, gleiche 648 Zustände und gleiche epsilon-greedy-Exploration. Modell: Stand Dezember 2026, kalibriert, offener Raum.

| Stil | Grösse | Zufall | Q-Learning (TD) | Monte Carlo | MC − TD |
|---|---:|---:|---:|---:|---:|
| Boxing | 1.0x | 41 | 76 ± 9 | 87 ± 1 | +11 |
| Boxing | 1.5x | 20 | 72 ± 11 | 69 ± 8 | -3 |
| Boxing | 1.8x | 10 | 59 ± 20 | 57 ± 2 | -3 |
| JuJutsu | 1.0x | 57 | 95 ± 4 | 99 ± 1 | +4 |
| JuJutsu | 1.5x | 31 | 99 ± 0 | 98 ± 1 | -1 |
| JuJutsu | 1.8x | 29 | 99 ± 0 | 99 ± 0 | -0 |
| Karate | 1.0x | 69 | 94 ± 4 | 97 ± 1 | +3 |
| Karate | 1.5x | 43 | 77 ± 3 | 80 ± 1 | +3 |
| Karate | 1.8x | 36 | 74 ± 2 | 76 ± 2 | +2 |
| KravMaga | 1.0x | 88 | 100 ± 0 | 99 ± 0 | -0 |
| KravMaga | 1.5x | 75 | 99 ± 1 | 99 ± 0 | -0 |
| KravMaga | 1.8x | 72 | 99 ± 0 | 99 ± 1 | -1 |
| MuayThai | 1.0x | 59 | 89 ± 8 | 93 ± 0 | +4 |
| MuayThai | 1.5x | 44 | 90 ± 1 | 91 ± 1 | +0 |
| MuayThai | 1.8x | 34 | 86 ± 4 | 88 ± 1 | +2 |
| WingTsun | 1.0x | 83 | 99 ± 0 | 99 ± 1 | -0 |
| WingTsun | 1.5x | 74 | 98 ± 2 | 99 ± 0 | +1 |
| WingTsun | 1.8x | 67 | 99 ± 1 | 99 ± 0 | +1 |
| **Mittel** | 1.0x | 66 | 92 | 96 | +3 |
| **Mittel** | 1.5x | 48 | 89 | 89 | -0 |
| **Mittel** | 1.8x | 41 | 86 | 86 | +0 |

Verlust von 1.0x auf 1.8x (Prozentpunkte):

| Stil | Q-Learning | Monte Carlo |
|---|---:|---:|
| Boxing | 17 | 30 |
| JuJutsu | -3 | 0 |
| Karate | 20 | 21 |
| KravMaga | 0 | 1 |
| MuayThai | 3 | 5 |
| WingTsun | 1 | 0 |
