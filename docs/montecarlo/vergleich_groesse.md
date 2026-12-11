# Monte Carlo vs. Q-Learning nach Grösse des Angreifers

Fluchtquote im Test in %, Mittel über die 6 Notlagen (150 Test-Episoden pro Notlage) und 2 Seeds (± Streuung zwischen den Seeds). Je 5000 Trainings-Episoden, gleiche 648 Zustände und gleiche epsilon-greedy-Exploration. Modell: Stand Dezember 2026, kalibriert, offener Raum.

| Stil | Grösse | Zufall | Q-Learning (TD) | Monte Carlo | MC − TD |
|---|---:|---:|---:|---:|---:|
| Boxing | 1.0x | 44 | 81 ± 5 | 84 ± 4 | +3 |
| Boxing | 1.5x | 20 | 76 ± 3 | 62 ± 0 | -14 |
| Boxing | 1.8x | 9 | 57 ± 12 | 56 ± 2 | -2 |
| JuJutsu | 1.0x | 57 | 96 ± 5 | 98 ± 1 | +2 |
| JuJutsu | 1.5x | 34 | 93 ± 4 | 98 ± 0 | +5 |
| JuJutsu | 1.8x | 29 | 99 ± 1 | 99 ± 0 | -0 |
| Karate | 1.0x | 67 | 97 ± 0 | 95 ± 0 | -2 |
| Karate | 1.5x | 42 | 76 ± 2 | 77 ± 1 | +1 |
| Karate | 1.8x | 37 | 66 ± 2 | 74 ± 2 | +8 |
| KravMaga | 1.0x | 89 | 100 ± 0 | 99 ± 0 | -0 |
| KravMaga | 1.5x | 74 | 100 ± 0 | 99 ± 0 | -0 |
| KravMaga | 1.8x | 71 | 99 ± 0 | 99 ± 0 | +0 |
| MuayThai | 1.0x | 57 | 93 ± 2 | 93 ± 0 | -0 |
| MuayThai | 1.5x | 40 | 92 ± 1 | 90 ± 1 | -1 |
| MuayThai | 1.8x | 34 | 89 ± 2 | 86 ± 1 | -3 |
| WingTsun | 1.0x | 83 | 99 ± 1 | 99 ± 0 | +0 |
| WingTsun | 1.5x | 72 | 99 ± 0 | 99 ± 0 | -0 |
| WingTsun | 1.8x | 71 | 99 ± 0 | 99 ± 0 | -0 |
| **Mittel** | 1.0x | 66 | 94 | 95 | +1 |
| **Mittel** | 1.5x | 47 | 89 | 88 | -2 |
| **Mittel** | 1.8x | 42 | 85 | 86 | +1 |

Verlust von 1.0x auf 1.8x (Prozentpunkte):

| Stil | Q-Learning | Monte Carlo |
|---|---:|---:|
| Boxing | 23 | 28 |
| JuJutsu | -3 | -0 |
| Karate | 31 | 21 |
| KravMaga | 0 | 0 |
| MuayThai | 5 | 7 |
| WingTsun | -0 | 0 |
