// PoV Ring Cells: oeffnet die Ring-Zellen von Path of Valheiman (3 bis 6) nach den verdienten Skillpunkten.
// Path of Valheiman 6.0.16 rechnet in PassiveTree.Gear.State.RingCount(Player):
//   Clamp(2 + Stat "EquipmentSlots" fuer Ringe, 2, 6)
// Die Quellen fuer diesen Wert hat der Autor entfernt. Dieses Plugin hebt das Ergebnis per Harmony-Postfix an:
//   2 + Anzahl der erreichten Schwellen (Standard 50, 100, 150, 200 verdiente Punkte), hoechstens 6.
// "Verdiente Punkte" = PassiveTree.Progress.EarnedPoints (Level, Dungeon-Bosse, Monolithen, Hoehlen, Bonus;
// vergeben oder nicht). Path of Valheiman wird nur per Reflection angesprochen: fehlt etwas nach einem Update,
// patcht das Plugin nichts und schreibt eine Warnung ins Log.
// Gebaut mit csc (.NET Framework 4, C# 5): Tools\PoVRingCells\Build-PoVRingCells.ps1
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace Senfdeckel.PoVRingCells
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(PovGuid, BepInDependency.DependencyFlags.HardDependency)]
    public class PoVRingCellsPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "senfdeckel.povringcells";
        public const string PluginName = "PoV Ring Cells";
        public const string PluginVersion = "1.0.0";
        const string PovGuid = "treextr.pathofvalheiman";

        const int BaseCells = 2;
        const int MaxCells = 6;
        const int CacheMs = 250;

        static ManualLogSource log;
        static ConfigEntry<bool> cfgEnabled;
        static ConfigEntry<string> cfgThresholds;
        static int[] parsed = new int[0];
        static MethodInfo getCurrent;
        static MethodInfo getEarned;
        static volatile bool broken;
        static int cachedAt = int.MinValue;
        static int cachedCells = BaseCells;
        static int lastLoggedCells = -1;

        void Awake()
        {
            log = Logger;
            cfgEnabled = Config.Bind("Ring cells", "Enabled", true,
                "An: Ring-Zellen 3 bis 6 oeffnen sich nach den verdienten Skillpunkten. Aus: wie Path of Valheiman (2 Zellen).");
            cfgThresholds = Config.Bind("Ring cells", "Skill point thresholds", "50,100,150,200",
                "Verdiente Skillpunkte, ab denen je eine weitere Ring-Zelle aufgeht (hoechstens 4 Werte, durch Komma getrennt). " +
                "Gezaehlt wird PassiveTree.Progress.EarnedPoints: alle verdienten Punkte des Skillbaums, vergeben oder nicht.");
            Parse();
            cfgThresholds.SettingChanged += delegate { Parse(); };
            cfgEnabled.SettingChanged += delegate { cachedAt = int.MinValue; };

            Type progress = AccessTools.TypeByName("PassiveTree.Progress");
            MethodInfo target = AccessTools.Method("PassiveTree.Gear.State:RingCount");
            if (progress != null)
            {
                getCurrent = AccessTools.PropertyGetter(progress, "Current");
                getEarned = AccessTools.PropertyGetter(progress, "EarnedPoints");
            }
            if (target == null || target.ReturnType != typeof(int) || getCurrent == null || !getCurrent.IsStatic ||
                getEarned == null || getEarned.ReturnType != typeof(int))
            {
                Logger.LogWarning("Path of Valheiman hat RingCount, Progress.Current oder Progress.EarnedPoints nicht mehr " +
                                  "(anderes Update?). Ring-Zellen bleiben wie in Path of Valheiman.");
                return;
            }
            new Harmony(PluginGuid).Patch(target, null, new HarmonyMethod(typeof(PoVRingCellsPlugin), "RingCountPostfix"));
            Logger.LogInfo("Ring-Zellen nach Skillpunkten aktiv, Schwellen: " + string.Join(", ", Array.ConvertAll(parsed, x => x.ToString())));
        }

        static void Parse()
        {
            var list = new List<int>();
            string raw = cfgThresholds.Value ?? string.Empty;
            foreach (string part in raw.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int v;
                if (int.TryParse(part.Trim(), out v) && v > 0) list.Add(v);
            }
            list.Sort();
            int maxExtra = MaxCells - BaseCells;
            if (list.Count > maxExtra) list.RemoveRange(maxExtra, list.Count - maxExtra);
            parsed = list.ToArray();
            cachedAt = int.MinValue;
        }

        static void RingCountPostfix(ref int __result)
        {
            if (broken || !cfgEnabled.Value) return;
            int now = Environment.TickCount;
            if (cachedAt == int.MinValue || unchecked(now - cachedAt) >= CacheMs || unchecked(now - cachedAt) < 0)
            {
                cachedCells = Compute();
                cachedAt = now;
            }
            if (cachedCells > __result) __result = cachedCells;
        }

        static int Compute()
        {
            try
            {
                object current = getCurrent.Invoke(null, null);
                if (current == null) return BaseCells;
                int earned = (int)getEarned.Invoke(current, null);
                int cells = BaseCells;
                int[] t = parsed;
                for (int i = 0; i < t.Length; i++) if (earned >= t[i]) cells++;
                if (cells > MaxCells) cells = MaxCells;
                if (cells != lastLoggedCells)
                {
                    lastLoggedCells = cells;
                    log.LogInfo("Ring-Zellen: " + cells + " offen (verdiente Skillpunkte: " + earned + ")");
                }
                return cells;
            }
            catch (Exception e)
            {
                broken = true;
                Exception inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                log.LogWarning("Ring-Zellen abgeschaltet, Path of Valheiman antwortet anders als erwartet: " +
                               inner.GetType().Name + ": " + inner.Message);
                return BaseCells;
            }
        }
    }
}
