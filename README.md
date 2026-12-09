![PoV Ring Cells](https://cdn.hexium.gg/upload/3534/images/85c88f381ff5702248fd69a8.png)

# PoV Ring Cells

> **Unofficial sub mod** by Valheim_Senfdeckel. It is not part of Path of Valheiman and is not made, supported or endorsed by treextr or by the authors of the other mods it works with.

> **For Path of Valheiman 7 (7.5.1).** PoV 7 is not on Hexium yet, so this package lists no PoV dependency: install **Path of Valheiman 7.5.1** yourself.
>
> **Replaces "PoV Ring Cells (PoV 7 temporary)"** (`PoV_Ring_Cells_PoV_7_temporary`, no longer listed). It is the same plugin (same ID `senfdeckel.povringcells`, same config file), so your settings carry over; your open ring cells come from the unlocks of PoV Gem Rows and stay as well. Remove the old package first; never install both.

Unofficial add-on for **Path of Valheiman 7.5.1** together with **PoV Gem Rows 2.2.1**: your ring cells open step by step.

## Features

- Two ring cells are open from the start. Cells 3 to 6 open with the ring unlocks in PoV Gem Rows (3 Swamp, 4 Plains, 5 Mistlands, 6 Ashlands; paid with level and items there).
- PoV's own "One More Ring" node no longer opens a cell; the cells come only from the unlocks.
- **One-time move:** rings in cells that are locked now go back to you as the same items: first your bag, then an equipped backpack (AdventureBackpacks). If both are full, the ring stays without effect and the next spawn tries again. Never the ground.

## Screenshots

The ring cells in the equipment panel (right column). Two are open from the start; the others open with the ring unlocks in PoV Gem Rows.

![Ring cells in the equipment panel](https://cdn.hexium.gg/upload/3534/images/df244fc1d8f00fbe1891bfcc.jpg)

## Installation

Install with a mod manager (for example Gale), or put the DLL into `BepInEx/plugins/Valheim_Senfdeckel-PoV_Ring_Cells/`.

**Client only.** Gem Rows itself also belongs on the server.

## Configuration

`BepInEx/config/senfdeckel.povringcells.cfg`:

| Section | Setting | Default | Meaning |
|---|---|---|---|
| Ring cells | Enabled | true | Ring cells follow the Gem Rows unlocks; false = as in PoV (2 cells) |

## Compatibility

- Requires Path of Valheiman **7.5.1** and PoV Gem Rows **2.2.1**, the version this package lists as its dependency. Never use Gem Rows below 2.2.1 with PoV 7.5.1. Without Gem Rows only the first two ring cells are open. AdventureBackpacks is optional.
- Version 2.0.2 has the same code as 2.0.1; only the version number differs. Everything below was checked with 2.0.1.
- Its offline tests pass against PoV 7.5.1. In use on our server since 2026-12-09 with **PoV 7.5.1** and PoV Gem Rows 2.2.1 (our Version 3.0.0, client only); before that with PoV 7.0.2, 7.2.1 and 7.3.0. In our free test on 2026-12-09 (PoV 7.5.1 with Gem Rows 2.2.0, one player for about 17 minutes, the client loaded 101 plugins, none failed) it loaded without error lines, and its log lines show the ring cells following the Gem Rows unlocks.
- Version 2.0.1 is in use by our players since 2026-12-05 (client only); the move of rings to bag and backpack was checked in our playtest.

## Credits

- [Path of Valheiman](https://valheim.hexium.gg/mods/treextr/PathOfValheiman) by treextr. This is an **unofficial add-on**, not affiliated with or endorsed by treextr. It ships no Path of Valheiman code or graphics and hooks into PoV at runtime.
- Icons and models are original work, rendered with the author's own tools.

## Building

C# 5, compiled with `csc` from .NET Framework 4 by the `Build-*.ps1` script in this repository. The script expects a
local Valheim dedicated server with BepInEx (and Path of Valheiman where needed) in a `server` folder next to the
`Tools` folder this project came from; adjust the paths to build elsewhere. Offline tests, where present, are in `test/`.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or
redistribute it. See `LICENSE`.
