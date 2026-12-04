# Realistische Kämpfer mit MakeHuman

In der Demo-Szene sind die beiden Kämpfer echte 3D-Menschen aus MakeHuman statt Klötzchen-Figuren.
Die Klötzchen-Figur läuft unsichtbar im Hintergrund weiter: Sie macht die ganzen Bewegungen (Posen, Techniken, Mocap, Treffer-Physik),
und die MakeHuman-Figur übernimmt sie jedes Frame. Simulation und Training ändern sich dadurch nicht.

| Kämpfer | Datei | Aussehen |
|---|---|---|
| Kleinere Person (Verteidiger, blau) | `Assets/SelfDefenseRL/Characters/KleinerePerson.fbx` | junger Mann, schlank, Freizeitkleidung, kurze Haare |
| Grössere Person (Angreifer, rot) | `Assets/SelfDefenseRL/Characters/Angreifer.fbx` | Mann, kräftiger, gestreiftes Hemd, Jeans |

## Ausprobieren

`Assets/SelfDefenseRL/Scenes/Demo.unity` öffnen und auf **Play** drücken. Mehr braucht es nicht, MakeHuman muss man dafür nicht installieren.

## Menü *SelfDefenseRL → MakeHuman*

- **KleinerePerson.fbx + Angreifer.fbx auf Demo-Szene legen**: legt die beiden Figuren auf die Kämpfer und speichert die Szene.
  Nötig, nachdem die Demo-Szene mit *SelfDefenseRL → Demo-Szene erstellen* neu gebaut wurde.
- **Materialien der Figuren reparieren**: nach jedem neuen Export aus MakeHuman einmal ausführen
  (Normalen neu berechnen, Normal-Maps markieren, Hautfarbe, Haare mit Alpha-Ausschnitt).
- **Ausgewählte FBX auf … legen**: eine beliebige andere MakeHuman-FBX auf Verteidiger, Angreifer oder beide legen.
- **MakeHuman-Figuren entfernen**: zurück zu den Klötzchen.

## Figuren ändern (MakeHuman nötig)

MakeHuman 1.2 gibt es gratis auf makehumancommunity.org.

**Von Hand:** In MakeHuman die Figur bauen, unter *Pose/Animate → Skeleton* das Skelett **Game engine** wählen,
dann *Files → Export → Filmbox (fbx)* mit der Einheit **meter** in den Ordner `Assets/SelfDefenseRL/Characters`
exportieren (Dateiname `KleinerePerson` oder `Angreifer`). Danach in Unity *Materialien der Figuren reparieren* und
*KleinerePerson.fbx + Angreifer.fbx auf Demo-Szene legen* wählen.

**Per Skript:** `tools/mh_unity_export.py` baut die Figuren mit festen Werten (Geschlecht, Alter, Grösse, Kleidung, Haare)
und exportiert sie direkt. In MakeHuman unter *Utilities → Shell* ausführen:

```python
exec(open('/PFAD/ZU/RLFighting/tools/mh_unity_export.py').read())
```

Vorher im Skript die Pfade `OUT` und `LOG` an den eigenen Rechner anpassen.

## Gut zu wissen

- Die grün/gelb/roten Verletzungsfarben gehören zur Klötzchen-Figur und sind mit MakeHuman nicht sichtbar. Der Teamring am Boden bleibt.
- Die Trainings-Szene (16 Arenen) nutzt weiter die Klötzchen.
- Die MakeHuman-Figuren stehen unter der Lizenz CC0 und dürfen frei verwendet werden.

## Dateien

- `Scripts/MakeHumanSkin.cs`: überträgt jedes Frame die Gelenk-Drehungen der Klötzchen-Figur auf die MakeHuman-Knochen
- `Editor/MakeHumanMenu.cs`: die Menüpunkte unter *SelfDefenseRL → MakeHuman*
- `Characters/`: die zwei Figuren, ihre Texturen und Materialien
- `tools/mh_unity_export.py`: MakeHuman-Skript, das die Figuren baut und exportiert
