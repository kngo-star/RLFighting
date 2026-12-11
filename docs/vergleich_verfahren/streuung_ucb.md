# Streuung zwischen Trainingsläufen: Q-Learning ucb, kalibriert

5 Trainingsläufe pro Stil (Seeds 1, 2, 3, 4, 5), je 5000 Episoden, Test 150 Episoden pro Notlage. Fluchtquote in %, Mittel über die sechs Notlagen.

| Stil | Mittel | ± Std. | kleinster | grösster | einzelne Läufe |
|---|---:|---:|---:|---:|---|
| KravMaga | 99 | 0 | 99 | 100 | 99 / 100 / 99 / 100 / 100 |
| WingTsun | 99 | 2 | 96 | 100 | 96 / 99 / 100 / 100 / 100 |
| JuJutsu | 97 | 1 | 96 | 98 | 97 / 98 / 98 / 98 / 96 |
| Mixed | 96 | 2 | 93 | 98 | 98 / 98 / 94 / 93 / 96 |
| MMA | 94 | 2 | 90 | 96 | 95 / 94 / 90 / 96 / 93 |
| MuayThai | 91 | 1 | 90 | 92 | 91 / 92 / 91 / 91 / 90 |
| Kickboxing | 80 | 1 | 78 | 81 | 80 / 80 / 81 / 80 / 78 |
| Boxing | 76 | 2 | 72 | 78 | 72 / 78 / 78 / 76 / 77 |
| Taekwondo | 75 | 2 | 73 | 77 | 74 / 73 / 77 / 75 / 75 |
| Karate | 75 | 3 | 69 | 77 | 76 / 77 / 75 / 76 / 69 |
| Judo | 71 | 4 | 66 | 75 | 73 / 73 / 69 / 75 / 66 |
| Wrestling | 58 | 9 | 47 | 67 | 64 / 67 / 52 / 58 / 47 |
| BJJ | 57 | 10 | 39 | 66 | 58 / 59 / 39 / 66 / 61 |
| Aikido | 49 | 7 | 40 | 56 | 50 / 45 / 55 / 40 / 56 |
| Untrained | 9 | 2 | 6 | 10 | 10 / 7 / 6 / 10 / 9 |
| **Mittel** | **75** | **1** | | | |

«± Std.» in der letzten Zeile: Streuung des Mittels über alle Stile zwischen den Läufen.

