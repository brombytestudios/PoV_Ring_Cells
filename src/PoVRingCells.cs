// PoV Ring Cells: oeffnet die Ring-Zellen von Path of Valheiman (3 bis 6).
// Path of Valheiman rechnet in PassiveTree.Gear.State.RingCount(Player): Clamp(2 + Stat fuer Ring-Plaetze, 2, 6).
// Dieses Plugin ersetzt das Ergebnis per Harmony-Postfix (2.0.0: PoVs Ring-Stat zaehlt nicht mehr, Entscheidung des Nutzers).
// 2.0.0 (Gem Rows 2.0, Entscheidung des Nutzers 05.12.2026): Ring-Zelle 3 bis 6 oeffnet nicht mehr nach verdienten
// Skillpunkten, sondern ueber die Freischaltung von PoV Gem Rows (Stufe und Items: 3 Swamp, 4 Plains, 5 Mistlands,
// 6 Ashlands). Gelesen wird Player.m_customData["senfdeckel.gemrows.unlock"] ("v1|Col1,Ring3,..."): 2 + die Ring-Schritte
// ab Ring3 ohne Luecke. Einmalig je Charakter (Schluessel senfdeckel.povringcells.reset2) kommen Ringe aus gesperrten
// Zellen als dieselben Items in die Tasche (PoVs Gear.Cells.MoveOut); ist kein Platz frei, bleiben sie (ohne Wirkung) und
// werden beim naechsten Mal wieder versucht. 2.0.1: ist die Tasche voll, kommen sie in den ausgeruesteten Rucksack (AdventureBackpacks). Nie
// auf den Boden.
// Path of Valheiman wird nur per Reflection angesprochen: fehlt etwas nach einem Update, patcht das Plugin nichts und
// schreibt eine Warnung ins Log.
// Gebaut mit csc (.NET Framework 4, C# 5): Tools\PoVRingCells\Build-PoVRingCells.ps1
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVRingCells
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(PovGuid, BepInDependency.DependencyFlags.HardDependency)]
    public class PoVRingCellsPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "senfdeckel.povringcells";
        public const string PluginName = "PoV Ring Cells";
        public const string PluginVersion = "2.0.1";
        const string PovGuid = "treextr.pathofvalheiman";

        public const string UnlockKey = "senfdeckel.gemrows.unlock", ResetKey = "senfdeckel.povringcells.reset2";
        const int BaseCells = 2;
        const int MaxCells = 6;
        const int FirstRingSlot = 48;   // PassiveTree.Gear.Slot.Ring0; Zelle n = Slot 47 + n
        const int CacheMs = 250;

        static ManualLogSource log;
        static ConfigEntry<bool> cfgEnabled;
        static MethodInfo mAt, mMoveOut, mOwns, mRingCount;
        static MethodInfo mBackpack;   // 2.0.1: AdventureBackpacks ABAPI.TryGetEquippedBackpackInventory, erst bei Bedarf gesucht
        static bool backpackLooked;
        static Type slotType;
        static volatile bool broken;
        static int cachedAt = int.MinValue;
        static int cachedCells = BaseCells;
        static int lastLoggedCells = -1;
        float nextTry;
        Player doneFor;

        void Awake()
        {
            log = Logger;
            cfgEnabled = Config.Bind("Ring cells", "Enabled", true,
                "An: Ring-Zellen 3 bis 6 oeffnen sich ueber die Freischaltung von PoV Gem Rows (3 Swamp, 4 Plains, 5 Mistlands, " +
                "6 Ashlands). Aus: wie Path of Valheiman (2 Zellen).");
            cfgEnabled.SettingChanged += delegate { cachedAt = int.MinValue; };

            MethodInfo target = AccessTools.Method("PassiveTree.Gear.State:RingCount");
            Type cells = AccessTools.TypeByName("PassiveTree.Gear.Cells");
            slotType = AccessTools.TypeByName("PassiveTree.Gear.Slot");
            if (cells != null && slotType != null)
            {
                mAt = AccessTools.Method(cells, "At", new[] { typeof(Player), slotType });
                mMoveOut = AccessTools.Method(cells, "MoveOut", new[] { typeof(Player), slotType });
                mOwns = AccessTools.Method(cells, "Owns", new[] { typeof(Inventory) });
            }
            if (target == null || target.ReturnType != typeof(int))
            {
                Logger.LogWarning("Path of Valheiman hat Gear.State.RingCount nicht mehr (anderes Update?). Ring-Zellen bleiben wie in Path of Valheiman.");
                return;
            }
            if (mAt == null || mMoveOut == null || mMoveOut.ReturnType != typeof(bool) || mOwns == null)
                Logger.LogWarning("Path of Valheiman hat Gear.Cells.At/MoveOut/Owns nicht mehr: Ringe in gesperrten Zellen bleiben dort (ohne Wirkung).");
            new Harmony(PluginGuid).Patch(target, null, new HarmonyMethod(typeof(PoVRingCellsPlugin), "RingCountPostfix"));
            mRingCount = target;
            Logger.LogInfo("Ring-Zellen 3-6 ueber die Freischaltung von PoV Gem Rows aktiv.");
        }

        /// <summary>Offene Ring-Zellen nach dem Freischalt-Stand von Gem Rows: 2 + Ring3, Ring4, ... ohne Luecke.</summary>
        public static int CellsFromUnlock(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return BaseCells;
            string[] parts = raw.Split('|');
            if (parts.Length < 2 || parts[0] != "v1") return BaseCells;
            var done = new HashSet<string>(StringComparer.Ordinal);
            foreach (string s in parts[1].Split(',')) done.Add(s.Trim());
            int n = BaseCells;
            while (n < MaxCells && done.Contains("Ring" + (n + 1))) n++;
            return n;
        }

        /// <summary>Ring-Zellen, die gelten: nur der Freischalt-Stand. PoVs eigener Wert (Ring-Stat, z. B. Knoten "One More
        /// Ring") oeffnet keine Zelle (Entscheidung des Nutzers 05.12.2026: jeder Ring-Slot ueber 2 nur ueber die Freischaltung).</summary>
        public static int Effective(int pov, int unlocked) { return unlocked; }

        /// <summary>PoV-Slots der gesperrten Ring-Zellen (open .. 6).</summary>
        public static int[] LockedSlots(int open)
        {
            var list = new List<int>();
            for (int cell = Math.Max(open, BaseCells) + 1; cell <= MaxCells; cell++) list.Add(FirstRingSlot + cell - 1);
            return list.ToArray();
        }

        /// <summary>Ringe aus den gesperrten Slots: zuerst in die Tasche (PoVs MoveOut), ist sie voll, in den ausgeruesteten
        /// Rucksack (2.0.1, Spieltest Befund 6); sonst bleibt der Ring in der Zelle. Nie auf den Boden.</summary>
        public static void Distribute(int[] slots, Func<int, bool> has, Func<int, bool> toBag, Func<int, bool> toPack, out int bag, out int pack, out int stuck)
        {
            bag = pack = stuck = 0;
            foreach (int s in slots)
            {
                if (!has(s)) continue;
                if (toBag(s)) bag++;
                else if (toPack(s)) pack++;
                else stuck++;
            }
        }

        /// <summary>Ausgeruesteter Rucksack von AdventureBackpacks (ABAPI.TryGetEquippedBackpackInventory, per Reflection);
        /// null = keiner oder Mod fehlt.</summary>
        static Inventory EquippedBackpack(Player p)
        {
            if (!backpackLooked)
            {
                backpackLooked = true;
                Type ab = AccessTools.TypeByName("AdventureBackpacks.API.ABAPI");
                if (ab != null) mBackpack = AccessTools.Method(ab, "TryGetEquippedBackpackInventory", new[] { typeof(Player), typeof(Inventory).MakeByRefType() });
                if (mBackpack != null && mBackpack.ReturnType != typeof(bool)) mBackpack = null;
                log.LogInfo(mBackpack != null ? "Rucksack (AdventureBackpacks) als Ausweich-Ziel bei voller Tasche" : "Kein AdventureBackpacks: Ringe nur in die Tasche");
            }
            if (mBackpack == null) return null;
            object[] args = { p, null };
            return (bool)mBackpack.Invoke(null, args) ? args[1] as Inventory : null;
        }

        /// <summary>Wie PoVs MoveOut, nur in den Rucksack: der Ring liegt als Item in PoVs Ausruestungszeilen der Tasche. Erst
        /// hinzufuegen, dann aus der Tasche nehmen; scheitert das Herausnehmen, kommt er aus dem Rucksack zurueck (nie doppelt,
        /// nie verloren).</summary>
        static bool ToBackpack(Player p, object slot)
        {
            Inventory pack = EquippedBackpack(p);
            Inventory inv = p.GetInventory();
            var item = mAt.Invoke(null, new object[] { p, slot }) as ItemDrop.ItemData;
            if (pack == null || inv == null || item == null || ReferenceEquals(pack, inv) || !inv.ContainsItem(item) || !pack.CanAddItem(item)) return false;
            Vector2i was = item.m_gridPos;
            if (!pack.AddItem(item)) { item.m_gridPos = was; return false; }
            if (inv.RemoveItem(item)) return true;
            pack.RemoveItem(item);
            item.m_gridPos = was;
            return false;
        }

        static string Raw(Player p)
        {
            string raw;
            return p != null && p.m_customData != null && p.m_customData.TryGetValue(UnlockKey, out raw) ? raw : null;
        }

        static void RingCountPostfix(Player __0, ref int __result)
        {
            if (broken || !cfgEnabled.Value) return;
            int now = Environment.TickCount;
            if (cachedAt == int.MinValue || unchecked(now - cachedAt) >= CacheMs || unchecked(now - cachedAt) < 0)
            {
                cachedCells = Compute(__0 ?? Player.m_localPlayer);
                cachedAt = now;
            }
            __result = Effective(__result, cachedCells);
        }

        static int Compute(Player p)
        {
            try
            {
                int cells = CellsFromUnlock(Raw(p));
                if (cells != lastLoggedCells)
                {
                    lastLoggedCells = cells;
                    log.LogInfo("Ring-Zellen: " + cells + " offen (Gem-Rows-Freischaltung)");
                }
                return cells;
            }
            catch (Exception e)
            {
                broken = true;
                log.LogWarning("Ring-Zellen abgeschaltet: " + e.GetType().Name + ": " + e.Message);
                return BaseCells;
            }
        }

        // ---- einmalig: Ringe aus gesperrten Zellen in die Tasche ----

        void Update()
        {
            Player p = Player.m_localPlayer;
            if (p == null || ReferenceEquals(p, doneFor) || mMoveOut == null || !cfgEnabled.Value) return;
            if (Time.unscaledTime < nextTry) return;
            nextTry = Time.unscaledTime + 3f;
            try { if (ReturnRings(p)) doneFor = p; }
            catch (Exception e)
            {
                doneFor = p;
                Exception inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                log.LogWarning("Ringe aus gesperrten Zellen: abgebrochen (" + inner.GetType().Name + ": " + inner.Message + ")");
            }
        }

        /// <summary>true = fuer diesen Charakter erledigt (auch: schon frueher erledigt).</summary>
        static bool ReturnRings(Player p)
        {
            string flag;
            if (p.m_customData.TryGetValue(ResetKey, out flag) && flag == "1") return true;
            if (!(bool)mOwns.Invoke(null, new object[] { p.GetInventory() })) return false;   // PoVs Ausruestungszeilen noch nicht da
            int moved, packed, stuck;
            // Pruefbefund 4: dieselbe Zahl wie RingCount (mit diesem Postfix)
            int open = mRingCount != null ? (int)mRingCount.Invoke(null, new object[] { p }) : CellsFromUnlock(Raw(p));
            Distribute(LockedSlots(open),
                slot => mAt.Invoke(null, new object[] { p, Enum.ToObject(slotType, slot) }) != null,
                slot => (bool)mMoveOut.Invoke(null, new object[] { p, Enum.ToObject(slotType, slot) }),
                slot => ToBackpack(p, Enum.ToObject(slotType, slot)),
                out moved, out packed, out stuck);
            if (moved + packed > 0)
            {
                log.LogInfo("Ringe aus gesperrten Zellen in die Tasche: " + moved + ", in den Rucksack: " + packed);
                string where = packed == 0 ? "your bag" : moved == 0 ? "your backpack" : "your bag and backpack";
                p.Message(MessageHud.MessageType.Center, (moved + packed) + (moved + packed == 1 ? " ring went" : " rings went") +
                    " back to " + where + ": ring cells 3-6 now open in the Skill gem window (biome unlocks).");
            }
            if (stuck > 0)
            {
                log.LogInfo("Ringe in gesperrten Zellen, Tasche und Rucksack voll: " + stuck + " (naechster Versuch beim naechsten Spawn)");
                p.Message(MessageHud.MessageType.TopLeft, stuck + " ring(s) stay in locked ring cells without effect: make room in your bag.");
                return true;   // erst beim naechsten Spawn wieder (kein Dauerversuch im Spiel)
            }
            p.m_customData[ResetKey] = "1";
            return true;
        }
    }
}
