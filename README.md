# PoV Ring Cells

BepInEx plugin that opens the ring cells of Path of Valheiman (3 to 6) as you earn skill points.

## Features

- Raises the result of PoV's ring cell count (`PassiveTree.Gear.State.RingCount`) with a Harmony postfix: 2 cells plus one for each reached threshold, at most 6.
- Default thresholds are 50, 100, 150 and 200 earned skill points. They can be changed (up to 4 values).
- Counts PoV's earned points (level, dungeon bosses, monoliths, caves, bonus), whether they are spent or not.
- Talks to PoV only through reflection. If something is missing after a PoV update, it patches nothing and writes a warning to the log.
- Result cached for a short time; changes of the cell count are logged.

## Requirements

- Valheim with BepInEx.
- Path of Valheiman 6.0.16 (hard dependency).

Unofficial add-on for Path of Valheiman by treextr, not affiliated with or endorsed by treextr. It ships no Path of Valheiman code or graphics and hooks into PoV at runtime.

## Installation

Put the DLL into `BepInEx/plugins/PoV_Ring_Cells/`.

Client only. The config is local to each player and is not synced from the server.

## Configuration

`BepInEx/config/senfdeckel.povringcells.cfg` (descriptions in the file are in German):

| Section | Setting | Default | Meaning |
|---|---|---|---|
| Ring cells | Enabled | true | Ring cells 3 to 6 open by earned points; off = PoV's 2 cells |
| Ring cells | Skill point thresholds | 50,100,150,200 | Earned points at which one more ring cell opens |

## Building

C# 5, compiled with `csc` from .NET Framework 4 via `Build-PoVRingCells.ps1`. The script expects a local Valheim dedicated server with BepInEx and PoV next to the Tools folder; adjust the paths to build elsewhere.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or redistribute it.
