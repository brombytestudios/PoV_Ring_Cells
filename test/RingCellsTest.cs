// Offline-Test fuer PoV Ring Cells 2.0.0: Ring-Zellen aus dem Freischalt-Stand von PoV Gem Rows 2.0
// (Player.m_customData["senfdeckel.gemrows.unlock"] = "v1|Col1,Ring3,..."). Muss zu Gem Rows' UnlockState.RingCount passen:
// 2 + die Ring-Schritte ab Ring3 ohne Luecke.
using System;
using System.Collections.Generic;
using Senfdeckel.PoVRingCells;

public static class RingCellsTest
{
    static int bad;

    static void Ok(bool c, string name)
    {
        System.Console.WriteLine((c ? "  ok   " : "  FALSCH ") + name);
        if (!c) bad++;
    }

    /// <summary>Mit Mono.Cecil (nur Metadaten): Valheim-Typen laden ausserhalb von Unity nicht.</summary>
    static void Bindings(string povPath)
    {
        Mono.Cecil.ModuleDefinition mod = Mono.Cecil.ModuleDefinition.ReadModule(povPath);
        Mono.Cecil.TypeDefinition cells = mod.GetType("PassiveTree.Gear.Cells"), slot = mod.GetType("PassiveTree.Gear.Slot"), state = mod.GetType("PassiveTree.Gear.State");
        Func<Mono.Cecil.TypeDefinition, string, string> ring = (t, n) =>
        {
            if (t == null) return null;
            foreach (Mono.Cecil.FieldDefinition f in t.Fields) if (f.Name == n && f.HasConstant) return f.Constant.ToString();
            return null;
        };
        Ok(ring(slot, "Ring0") == "48" && ring(slot, "Ring5") == "53", "PoV_RingSlots_48_53");
        Func<Mono.Cecil.TypeDefinition, string, string, string[], bool> has = (t, n, ret, ps) =>
        {
            if (t == null) return false;
            foreach (Mono.Cecil.MethodDefinition md in t.Methods)
            {
                if (md.Name != n || !md.IsStatic || md.ReturnType.FullName != ret || md.Parameters.Count != ps.Length) continue;
                bool same = true;
                for (int i = 0; i < ps.Length; i++) if (md.Parameters[i].ParameterType.FullName != ps[i]) same = false;
                if (same) return true;
            }
            return false;
        };
        Ok(has(cells, "At", "ItemDrop/ItemData", new[] { "Player", "PassiveTree.Gear.Slot" })
            && has(cells, "MoveOut", "System.Boolean", new[] { "Player", "PassiveTree.Gear.Slot" })
            && has(cells, "Owns", "System.Boolean", new[] { "Inventory" })
            && has(state, "RingCount", "System.Int32", new[] { "Player" }), "PoV_Bindungen");
    }

    public static int Main(string[] args)
    {
        Ok(PoVRingCellsPlugin.CellsFromUnlock(null) == 2 && PoVRingCellsPlugin.CellsFromUnlock("") == 2, "Ohne_Stand_2");
        Ok(PoVRingCellsPlugin.CellsFromUnlock("v1|Col1,Col2") == 2, "Nur_Spalten_2");
        Ok(PoVRingCellsPlugin.CellsFromUnlock("v1|Col1,Ring3") == 3, "Ring3_3");
        Ok(PoVRingCellsPlugin.CellsFromUnlock("v1|Ring3,Ring4,Ring5,Ring6,Rows78") == 6, "Alle_6");
        Ok(PoVRingCellsPlugin.CellsFromUnlock("v1|Ring3,Ring5") == 3, "Luecke_zaehlt_nicht");
        Ok(PoVRingCellsPlugin.CellsFromUnlock("v1| Ring3 , Ring4 ") == 4, "Leerzeichen");
        Ok(PoVRingCellsPlugin.CellsFromUnlock("v2|Ring3") == 2 && PoVRingCellsPlugin.CellsFromUnlock("Ring3") == 2, "Fremdes_Format_2");
        // Zellen 3-6 (PoV Slot Ring2..Ring5 = 50..53), die zurueck in die Tasche muessen: alle ab der offenen Zahl
        Ok(string.Join(",", Array.ConvertAll(PoVRingCellsPlugin.LockedSlots(2), x => x.ToString())) == "50,51,52,53", "Gesperrt_bei_2");
        Ok(string.Join(",", Array.ConvertAll(PoVRingCellsPlugin.LockedSlots(4), x => x.ToString())) == "52,53", "Gesperrt_bei_4");
        Ok(PoVRingCellsPlugin.LockedSlots(6).Length == 0, "Gesperrt_bei_6");
        // Entscheidung des Nutzers 05.12.: Ring-Zellen ueber 2 nur per Freischaltung; PoVs eigener Ring-Stat (Knoten
        // "One More Ring", Stat 908) oeffnet keine Zelle mehr
        Ok(PoVRingCellsPlugin.Effective(3, 2) == 2 && PoVRingCellsPlugin.Effective(6, 3) == 3 && PoVRingCellsPlugin.Effective(2, 5) == 5,
            "Nur_Freischaltung_zaehlt");

        // 2.0.1 (Spieltest, Befund 6): Tasche voll -> ausgeruesteter Rucksack, sonst bleibt der Ring (nie Boden)
        var full = new HashSet<int> { 50, 51, 52, 53 };
        int bag, pack, stuck, room = 0;
        PoVRingCellsPlugin.Distribute(new[] { 50, 51, 52, 53 }, s => full.Contains(s), s => room++ < 3, s => false, out bag, out pack, out stuck);
        Ok(bag == 3 && pack == 0 && stuck == 1, "Ohne_Rucksack_bleibt_einer (" + bag + "/" + pack + "/" + stuck + ")");
        int tries = 0;
        PoVRingCellsPlugin.Distribute(new[] { 50, 51, 52, 53 }, s => full.Contains(s), s => tries++ < 3, s => true, out bag, out pack, out stuck);
        Ok(bag == 3 && pack == 1 && stuck == 0, "Tasche_voll_in_den_Rucksack (" + bag + "/" + pack + "/" + stuck + ")");
        PoVRingCellsPlugin.Distribute(new[] { 50, 51, 52, 53 }, s => s == 52, s => true, s => true, out bag, out pack, out stuck);
        Ok(bag == 1 && pack == 0 && stuck == 0, "Leere_Zellen_zaehlen_nicht");

        // PoV-Bindungen (Pfad der PoV-DLL als Argument): dieselben Signaturen, die das Plugin per Reflection sucht
        string povPath = args.Length > 0 ? args[0] : null;
        if (povPath != null) Bindings(povPath);
        // 2.0.1: weitere Argumente = AdventureBackpacks-DLLs; dieselbe Signatur, die das Plugin per Reflection sucht
        for (int i = 1; i < args.Length; i++)
        {
            Mono.Cecil.TypeDefinition ab = Mono.Cecil.ModuleDefinition.ReadModule(args[i]).GetType("AdventureBackpacks.API.ABAPI");
            bool found = false;
            if (ab != null)
                foreach (Mono.Cecil.MethodDefinition md in ab.Methods)
                    if (md.Name == "TryGetEquippedBackpackInventory" && md.IsStatic && md.IsPublic && md.ReturnType.FullName == "System.Boolean"
                        && md.Parameters.Count == 2 && md.Parameters[0].ParameterType.FullName == "Player" && md.Parameters[1].ParameterType.FullName == "Inventory&")
                        found = true;
            Ok(found, "AB_Rucksack_API (" + System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(args[i])))) + ")");
        }
        System.Console.WriteLine(bad == 0 ? "alles ok" : bad + " FALSCH");
        return bad == 0 ? 0 : 1;
    }
}
