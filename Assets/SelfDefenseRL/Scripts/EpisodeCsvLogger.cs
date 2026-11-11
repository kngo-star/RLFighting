using System.IO;
using System.Text;
using UnityEngine;

namespace SelfDefenseRL
{
    /// <summary>
    /// Schreibt jede Episode als Zeile in eine CSV-Datei (für die Auswertung in Python).
    /// Pfad: Application.persistentDataPath/selfdefense_episodes.csv (wird in der Konsole ausgegeben).
    /// </summary>
    public static class EpisodeCsvLogger
    {
        static string path;
        static readonly object fileLock = new object();

        public static string FilePath
        {
            get
            {
                if (path == null)
                {
                    path = Path.Combine(Application.persistentDataPath, "selfdefense_episodes.csv");
                    Debug.Log($"[SelfDefenseRL] Episoden-Log: {path}");
                }
                return path;
            }
        }

        public static void Log(CombatSimulation sim)
        {
            lock (fileLock)
            {
                bool newFile = !File.Exists(FilePath);
                var sb = new StringBuilder();
                if (newFile) sb.Append(AgentCore.CsvHeader()).Append('\n');
                sb.Append(AgentCore.CsvRow(sim)).Append('\n');
                File.AppendAllText(FilePath, sb.ToString());
            }
        }
    }
}
