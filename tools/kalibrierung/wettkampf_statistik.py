#!/usr/bin/env python3
"""
Strichliste aus Wettkampfvideos auswerten: Wie oft gelingt eine Technik, und wie lange dauert sie bis zum Treffer?
Vergleich mit den Modellannahmen in TechniqueLibrary.cs (Accuracy, Duration).

Vorbereitung:
    cp tools/kalibrierung/vorlagen/wettkampf_strichliste.csv tools/kalibrierung/daten/wettkampf_strichliste.csv
    Pro Versuch eine Zeile ausfüllen (Zeilen, deren Quelle mit "BEISPIEL" beginnt, werden übersprungen):
        quelle          Turnier, Kampf, Kanal (damit man es wiederfindet)
        zeit            Zeitpunkt im Video (mm:ss)
        stil            Name wie in Enums.cs (Judo, Taekwondo, MuayThai …)
        technik         Name wie in TechniqueLibrary.cs (SeoiNage, RoundKickHead …, siehe docs/TECHNIKEN.md)
        ergebnis        ja = Technik hat gewirkt (Wurf mit Wertung, Treffer), nein = abgewehrt/verfehlt
        bild_beginn,    optional: Bildnummern von Bewegungsbeginn und Treffer (für die Dauer),
        bild_treffer    z. B. aus einem Videoprogramm mit Einzelbild-Schritt
        fps, zeitlupe   Bilder pro Sekunde des Videos, Zeitlupen-Faktor (1 = Echtzeit)
        gewichtsklasse, bemerkung  frei

Die Datei darf mit Excel bearbeitet werden (Komma oder Semikolon, UTF-8 oder Windows-Zeichensatz).

Aufruf:  python tools/kalibrierung/wettkampf_statistik.py [CSV-Datei]
Ausgabe: Tabelle in der Konsole und tools/kalibrierung/daten/wettkampf_statistik.md (nur lokal)

Wichtig: "gelungen im Wettkampf" ist nicht dasselbe wie die Trefferquote im Modell. Im Wettkampf sind beide
gleich schwer (Gewichtsklassen) und gefährliche Techniken verboten; im Modell ist die grössere Person 1.0–1.8-mal
so schwer. Die Zahlen sind Anhaltspunkte, um Annahmen zu begründen, keine direkte Übernahme.
"""
import csv
import io
import math
import os
import sys
from collections import defaultdict
from statistics import median

sys.path.insert(0, os.path.dirname(__file__))
import video_clips as vc  # noqa: E402  (Technik- und Stilnamen aus dem C#-Code)

ROOT = vc.ROOT
DATA = os.path.join(ROOT, "tools", "kalibrierung", "daten")
DEFAULT_CSV = os.path.join(DATA, "wettkampf_strichliste.csv")
OUT_MD = os.path.join(DATA, "wettkampf_statistik.md")
MIN_SAMPLES = 10            # wie Calibration.MinMocapSamples: darunter nur als Hinweis
DEFAULT_DURATION, DEFAULT_ACCURACY = 0.4, 1.0   # Standardwerte der Klasse Technique

YES = {"ja", "j", "1", "gelungen", "yes", "y", "true", "x"}
NO = {"nein", "n", "0", "misslungen", "no", "false", ""}


def wilson(k, n, z=1.96):
    """95-%-Bereich einer Quote (Wilson), auch bei wenigen Versuchen brauchbar."""
    if n == 0:
        return 0.0, 1.0
    p = k / n
    d = 1 + z * z / n
    c = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return max(0.0, c - h), min(1.0, c + h)


def num(x):
    x = (x or "").strip().replace(",", ".")
    return float(x) if x else None


def open_table(path):
    """Text der CSV-Datei und Trennzeichen. Excel (Schweiz) speichert mit Semikolon und oft nicht als UTF-8."""
    raw = open(path, "rb").read()
    for enc in ("utf-8-sig", "cp1252"):
        try:
            text = raw.decode(enc)
            break
        except UnicodeDecodeError:
            continue
    header = text.splitlines()[0] if text else ""
    sep = ";" if header.count(";") > header.count(",") else ","
    return text, sep


def read(path):
    techs, styles = vc.technique_table(), set(vc.style_names())
    rows, problems, skipped = [], [], 0
    text, sep = open_table(path)
    for i, r in enumerate(csv.DictReader(io.StringIO(text, newline=""), delimiter=sep), start=2):
        r = {k.strip().lower(): (v or "").strip() for k, v in r.items() if k}
        if r.get("quelle", "").upper().startswith("BEISPIEL") or not any(r.values()):
            skipped += 1
            continue
        res = r.get("ergebnis", "").lower()
        if res not in YES and res not in NO:
            problems.append(f"Zeile {i}: ergebnis '{r.get('ergebnis')}' (erwartet ja/nein)")
            continue
        if r.get("technik") not in techs:
            problems.append(f"Zeile {i}: Technik '{r.get('technik')}' unbekannt (siehe docs/TECHNIKEN.md)")
            continue
        if r.get("stil") not in styles:
            problems.append(f"Zeile {i}: Stil '{r.get('stil')}' unbekannt ({', '.join(sorted(styles))})")
            continue
        dur = None
        try:
            b, t, fps = num(r.get("bild_beginn")), num(r.get("bild_treffer")), num(r.get("fps"))
            zl = num(r.get("zeitlupe")) or 1.0
            if b is not None and t is not None:
                if not fps:
                    problems.append(f"Zeile {i}: Bildnummern ohne fps, Dauer nicht berechnet")
                elif t <= b:
                    problems.append(f"Zeile {i}: bild_treffer muss nach bild_beginn liegen")
                else:
                    dur = (t - b) / (fps * zl)
        except ValueError:
            problems.append(f"Zeile {i}: Zahl nicht lesbar (bild_beginn, bild_treffer, fps, zeitlupe)")
        rows.append({"stil": r["stil"], "technik": r["technik"], "ok": res in YES, "dauer": dur,
                     "quelle": r.get("quelle", "")})
    return rows, problems, skipped, techs


def table(groups, techs, key_label):
    lines = [f"| {key_label} | Versuche | gelungen | Quote | 95-%-Bereich | Modell Accuracy | Dauer bis Treffer (Median, n) "
             f"| Modell Duration | genug Daten |",
             "|---|---:|---:|---:|---|---:|---|---:|:---:|"]
    for key in sorted(groups, key=lambda k: (-len(groups[k]), k)):
        g = groups[key]
        tech = key[-1] if isinstance(key, tuple) else key
        n, k = len(g), sum(r["ok"] for r in g)
        lo, hi = wilson(k, n)
        durs = [r["dauer"] for r in g if r["dauer"] is not None]
        m = techs.get(tech, {})
        acc = m.get("Accuracy")
        acc_s = f"{acc:.2f}" if acc is not None else f"{DEFAULT_ACCURACY:.2f} (Standard)"
        dur_m = m.get("Duration")
        dur_s = f"{dur_m:.2f} s" if dur_m is not None else f"{DEFAULT_DURATION:.2f} s (Standard)"
        d_s = f"{median(durs):.2f} s ({len(durs)})" if durs else "–"
        label = " · ".join(key) if isinstance(key, tuple) else key
        lines.append(f"| {label} | {n} | {k} | {k / n:.0%} | {lo:.0%}–{hi:.0%} | {acc_s} | {d_s} | {dur_s} | "
                     f"{'✓' if n >= MIN_SAMPLES else '–'} |")
    return lines


def main():
    path = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_CSV
    if not os.path.exists(path):
        raise SystemExit(f"{path} fehlt. Vorlage kopieren:\n  cp tools/kalibrierung/vorlagen/wettkampf_strichliste.csv "
                         f"{os.path.relpath(DEFAULT_CSV, ROOT)}")
    rows, problems, skipped, techs = read(path)
    for p in problems:
        print("Hinweis:", p)
    if not rows:
        raise SystemExit(f"Keine auswertbaren Zeilen ({skipped} Beispiel- bzw. Leerzeilen übersprungen).")

    by_style = defaultdict(list)
    by_tech = defaultdict(list)
    for r in rows:
        by_style[(r["stil"], r["technik"])].append(r)
        by_tech[r["technik"]].append(r)
    sources = len({r["quelle"] for r in rows})

    md = ["# Strichliste aus Wettkampfvideos (nur lokal)", "",
          f"Erzeugt mit `tools/kalibrierung/wettkampf_statistik.py` aus `{os.path.basename(path)}`: "
          f"{len(rows)} Versuche aus {sources} Quellen.", "",
          "**Quote** = Anteil der Versuche, bei denen die Technik gewirkt hat (Wurf mit Wertung, Treffer). "
          "**95-%-Bereich** nach Wilson: so genau ist die Quote bei dieser Anzahl Versuche. "
          f"**Genug Daten** ab {MIN_SAMPLES} Versuchen (wie `Calibration.MinMocapSamples`).", "",
          "Nicht direkt mit `Accuracy` vergleichbar: Im Wettkampf sind beide gleich schwer und gefährliche "
          "Techniken verboten, im Modell ist die grössere Person 1.0–1.8-mal so schwer.", "",
          "## Pro Stil und Technik", ""]
    md += table(by_style, techs, "Stil · Technik")
    md += ["", "## Pro Technik (alle Stile)", ""]
    md += table(by_tech, techs, "Technik")
    if problems:
        md += ["", "## Übersprungene Zeilen", ""] + [f"- {p}" for p in problems]
    os.makedirs(os.path.dirname(OUT_MD), exist_ok=True)
    with open(OUT_MD, "w", encoding="utf-8") as fh:
        fh.write("\n".join(md) + "\n")

    print("\n".join(table(by_style, techs, "Stil · Technik")))
    print(f"\n{len(rows)} Versuche, {skipped} Beispiel-/Leerzeilen übersprungen.")
    print("geschrieben:", os.path.relpath(OUT_MD, ROOT), "(nur lokal)")


if __name__ == "__main__":
    main()
