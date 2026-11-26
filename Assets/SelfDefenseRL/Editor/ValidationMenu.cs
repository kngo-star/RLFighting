using System.IO;
using UnityEditor;
using UnityEngine;

namespace SelfDefenseRL.EditorTools
{
    /// <summary>
    /// Menü "SelfDefenseRL → Validierung": prüft, ob die Simulation in dieselbe Richtung zeigt wie echte Fälle
    /// (Kleck & Tark, US-Opferbefragung NCVS 1992–2002). Läuft ohne Play-Modus, dauert einige Sekunden.
    /// Ergebnis: docs/VALIDIERUNG.md und eine Zeile in der Konsole.
    /// </summary>
    public static class ValidationMenu
    {
        const int EpisodesPerCell = 200;

        [MenuItem("SelfDefenseRL/Validierung: Gegenwehr vs. Nichtstun (docs/VALIDIERUNG.md)")]
        public static void Run()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Validierung", "Altes Modell (Annahmen) …", 0.15f);
                var legacy = SimValidation.Run(false, EpisodesPerCell);
                EditorUtility.DisplayProgressBar("Validierung", "Kalibriertes Modell (echte Daten) …", 0.6f);
                var calibrated = SimValidation.Run(true, EpisodesPerCell);

                string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "VALIDIERUNG.md"));
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, SimValidation.Report(legacy, calibrated, EpisodesPerCell));

                Debug.Log($"[SelfDefenseRL] Validierung altes Modell: {Passed(legacy)}, kalibriert: {Passed(calibrated)}. Bericht: {path}");
                EditorUtility.RevealInFinder(path);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static string Passed(SimValidation.Result[] r)
        {
            var checks = SimValidation.Checks(r);
            int ok = 0;
            foreach (var c in checks) if (c.Passed) ok++;
            return $"{ok}/{checks.Length} Prüfungen bestanden";
        }
    }
}
