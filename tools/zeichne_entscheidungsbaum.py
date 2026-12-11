"""Zeichnet den Entscheidungsbaum für RLFighting im Folienformat 16:9.

    python tools/zeichne_entscheidungsbaum.py
    -> docs/entscheidungsbaum.png (1920x1080, für Folien) und docs/entscheidungsbaum.svg
"""
from pathlib import Path
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import FancyBboxPatch, FancyArrowPatch

W, H = 16, 9
fig = plt.figure(figsize=(W, H))
ax = fig.add_axes([0, 0, 1, 1])
ax.set_xlim(0, W)
ax.set_ylim(0, H)
ax.axis("off")
fig.patch.set_facecolor("white")

FONT = "DejaVu Sans"
C = dict(pain="#c8392b", frage="#1f3a5f", weg="#dcefe2", weg_t="#14341d",
         aus="#f3f3f3", aus_t="#6b6b6b", erg="#f2a541", erg_t="#2b1a00",
         gruen="#2f8f5b", grau="#a8a8a8", text="#1f3a5f")

BW, BH = 3.2, 1.02          # Boxbreite/-höhe
COLS = [1.95, 5.65, 9.35, 13.05]   # Spaltenmitten

def box(x, y, title, body="", fill="#fff", color="#000", dashed=False, strike=False, h=BH, fs=15, bw=None, ty=0.2):
    bw = bw or BW
    p = FancyBboxPatch((x - bw / 2, y - h / 2), bw, h,
                       boxstyle="round,pad=0,rounding_size=0.16",
                       fc=fill, ec=C["grau"] if dashed else "none",
                       lw=1.4 if dashed else 0, ls=(0, (4, 3)) if dashed else "-", zorder=2)
    ax.add_patch(p)
    if body:
        tt = ax.text(x, y + ty, title, ha="center", va="center", fontsize=fs, fontweight="bold",
                color=color, family=FONT, zorder=3)
        t = ax.text(x, y + ty - 0.42 - 0.1 * body.count("\n"), body, ha="center", va="center", fontsize=fs - 3, color=color,
                    family=FONT, zorder=3, linespacing=1.15,
                    style="italic" if dashed else "normal")
    else:
        ax.text(x, y, title, ha="center", va="center", fontsize=fs, fontweight="bold",
                color=color, family=FONT, zorder=3, linespacing=1.2)
    if strike:  # Titel durchstreichen, so breit wie der Text
        r = fig.canvas.get_renderer()
        bb = tt.get_window_extent(renderer=r).transformed(ax.transData.inverted())
        ax.plot([bb.x0, bb.x1], [y + ty, y + ty], color=color, lw=1.2, zorder=4)

def arrow(p0, p1, color, label="", lab_xy=None, dashed=False, conn="arc3", lw=2.4, ha="center"):
    a = FancyArrowPatch(p0, p1, arrowstyle="-|>", mutation_scale=17, color=color, lw=lw,
                        ls=(0, (5, 3)) if dashed else "-", connectionstyle=conn, zorder=1,
                        shrinkA=0, shrinkB=0)
    ax.add_patch(a)
    if label:
        lx, ly = lab_xy if lab_xy else ((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2 + 0.17)
        ax.text(lx, ly, label, ha=ha, va="center", fontsize=12.5, color=color, family=FONT,
                fontweight="bold", zorder=5,
                bbox=dict(fc="white", ec="none", pad=1.2))

def poly(points, color, dashed=False, label="", lab_xy=None, ha="left"):
    xs, ys = zip(*points)
    ax.plot(xs[:-1] + (xs[-1],), ys[:-1] + (ys[-1],), color=color, lw=2.4,
            ls=(0, (5, 3)) if dashed else "-", zorder=1, solid_capstyle="round")
    arrow(points[-2], points[-1], color, dashed=dashed)
    if label:
        ax.text(*lab_xy, label, ha=ha, va="center", fontsize=12.5, color=color, family=FONT,
                fontweight="bold", zorder=5, bbox=dict(fc="white", ec="none", pad=1.2))

# ---------------------------------------------------------------- Inhalt
FRAGEN = [
    ("1", "Gibt es Daten mit\n«richtigen Antworten»?", "Nein",
     ("Reinforcement Learning", "Lernen durch Ausprobieren,\nBelohnung für Flucht"),
     ("Supervised Learning", "keine Daten zu echten Notlagen"), "Ja"),
    ("2", "Darf man es real\nausprobieren?", "Nein",
     ("Eigene Simulation", "kalibriert mit Studien,\nUFC-Daten, Motion Capture"),
     ("Feldexperiment", "ethisch unmöglich"), "Ja"),
    ("3", "Gibt es P(s′|s,a)\nals vollständige Tabelle?", "Nein",
     ("Modellfrei", "Agent lernt nur\naus Erfahrung"),
     ("Value / Policy Iteration", "bräuchte die ganze Tabelle"), "Ja"),
    ("4", "Sind die Aktionen\ndiskret oder stetig?", "diskret",
     ("Diskrete Verfahren", "59 Techniken,\nMaske pro Kampfstil"),
     ("SAC, DDPG", "nur für stetige Aktionen"), "stetig"),
    ("5", "Soll der Angreifer\nmitlernen?", "Nein",
     ("Angreifer = Skript", "Ziel ist Flucht,\nnicht Gewalt"),
     ("Multi-Agent RL", "würde Gewalt optimieren"), "Ja"),
]

Y_Q = [7.95, 3.7]      # Zeile der Fragen pro Band
DY1, DY2 = 1.5, 2.8   # Abstand Frage -> gewählter Weg / verworfen

# Band A: Pain, Fragen 1–3 ; Band B: Fragen 4–6 und Ergebnisse
pos = {}
box(COLS[0], Y_Q[0], "PAIN", "Welche Techniken gehören\nin einen kurzen Selbstschutz-Kurs?",
    fill=C["pain"], color="white", h=1.25)
ax.text(COLS[0], Y_Q[0] - 1.25, "Kunde: Arbeitgeber mit\nAggressionsrisiko (Pflege, ÖV …)",
        ha="center", va="center", fontsize=12, color="#7a2a20", family=FONT, style="italic")

layout = [(0, 1), (0, 2), (0, 3), (1, 0), (1, 1)]   # (Band, Spalte) der Fragen 1–5
for (nr, frage, ja_lab, weg, aus, aus_lab), (band, col) in zip(FRAGEN, layout):
    x, y = COLS[col], Y_Q[band]
    pos[nr] = (x, y)
    box(x, y, f"{nr}   {frage}", fill=C["frage"], color="white", fs=14.5)
    box(x, y - DY1, weg[0], weg[1], fill=C["weg"], color=C["weg_t"])
    box(x, y - DY2, aus[0], aus[1], fill=C["aus"], color=C["aus_t"], dashed=True, strike=True, h=0.85, fs=14, ty=0.16)
    # Frage -> gewählter Weg
    arrow((x, y - BH / 2), (x, y - DY1 + BH / 2), C["gruen"])
    # Frage -> verworfen (rechts an der Box vorbei)
    xr = x + BW / 2 + 0.22
    poly([(x + BW / 2 - 0.25, y - BH / 2), (xr, y - BH / 2 - 0.25), (xr, y - DY2),
          (x + BW / 2 + 0.02, y - DY2)], C["grau"], dashed=True,
         label=aus_lab, lab_xy=(xr + 0.08, y - DY1), ha="left")

# Frage 6 und Ergebnisse
x6, y6 = COLS[2], Y_Q[1]
pos["6"] = (x6, y6)
box(x6, y6, "6   Wofür brauchen wir\ndas Ergebnis?", fill=C["frage"], color="white", fs=14.5)
RW = 3.0
xe = W - 0.25 - RW / 2
box(xe, y6, "Q-Tabelle", "Q-Learning, Monte Carlo\nε-greedy · Softmax · UCB\n→  Kursplaner",
    fill=C["erg"], color=C["erg_t"], h=1.4, bw=RW, ty=0.4)
yn = y6 - 1.9
box(xe, yn, "Neuronales Netz", "DQN · A2C · PPO\n→  Endmodell, Unity-Demo",
    fill=C["erg"], color=C["erg_t"], h=1.2, bw=RW, ty=0.28)
arrow((x6 + BW / 2, y6), (xe - RW / 2, y6), C["gruen"], "lesbar für\nTrainer",
      lab_xy=((x6 + BW / 2 + xe - RW / 2) / 2, y6 + 0.4))
xk = x6 + BW / 2 - 0.45
poly([(xk, y6 - BH / 2), (xk, yn), (xe - RW / 2, yn)], C["gruen"],
     label="beste Leistung,\nDemo", lab_xy=((xk + xe - RW / 2) / 2 + 0.05, yn + 0.42), ha="center")

# Kette der Fragen (horizontal, mit Antwort)
def kette(a, b, lab):
    (xa, ya), (xb, yb) = pos[a], pos[b]
    arrow((xa + BW / 2, ya), (xb - BW / 2, yb), C["frage"], lab)

arrow((COLS[0] + BW / 2, Y_Q[0]), (COLS[1] - BW / 2, Y_Q[0]), C["frage"])
kette("1", "2", "Nein"); kette("2", "3", "Nein")
kette("4", "5", "diskret"); kette("5", "6", "Nein")
# Übergang Band A -> Band B: von Frage 3 nach rechts, hinunter, nach links, zu Frage 4
x3, y3 = pos["3"]
xg = COLS[3] + BW / 2 + 0.5
yg = (Y_Q[0] - DY2 - 0.45 + Y_Q[1] + BH / 2) / 2 + 0.05
x4, y4 = pos["4"]
poly([(x3 + BW / 2, y3), (xg, y3), (xg, yg), (x4, yg), (x4, y4 + BH / 2)], C["frage"],
     label="Nein", lab_xy=(x3 + BW / 2 + 0.06, y3 + 0.25), ha="left")

# Legende (2 x 2, unten rechts)
items = [(C["frage"], "Entscheidung"), (C["weg"], "gewählter Weg"),
         (C["aus"], "verworfen (mit Grund)"), (C["erg"], "Ergebnis")]
for i, (col, lab) in enumerate(items):
    lx = 10.7 + (i % 2) * 2.85
    ly = 0.95 - (i // 2) * 0.45
    ax.add_patch(FancyBboxPatch((lx, ly - 0.13), 0.42, 0.26, boxstyle="round,pad=0,rounding_size=0.06",
                                fc=col, ec=C["grau"] if col == C["aus"] else "none", lw=1))
    ax.text(lx + 0.55, ly, lab, va="center", fontsize=12.5, color="#444", family=FONT)

ZIEL = Path(__file__).resolve().parent.parent / "docs"
fig.savefig(ZIEL / "entscheidungsbaum.png", dpi=120, facecolor="white")
fig.savefig(ZIEL / "entscheidungsbaum.svg", facecolor="white")
print(f"gespeichert: {ZIEL}/entscheidungsbaum.png (1920x1080) und .svg")
