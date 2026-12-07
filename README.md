![PoV Ring Cells](https://cdn.hexium.gg/upload/3534/images/85c88f381ff5702248fd69a8.png)

# PoV Ring Cells (PoV 7 temporary)

> **Unofficial sub mod** by Valheim_Senfdeckel. It is not part of Path of Valheiman and is not made, supported or endorsed by treextr or by the authors of the other mods it works with.

> **Temporary package for Path of Valheiman 7 (beta).** PoV 7 is not on Hexium yet: install **Path of Valheiman 7** (7.2.1 or 7.3.0) yourself. This package exists until PoV 7 is released.

Unofficial add-on for **Path of Valheiman 7** (7.2.1 and 7.3.0) together with **PoV Gem Rows 2.x**: your ring cells open step by step.

## Features

- Two ring cells are open from the start. Cells 3 to 6 open with the ring unlocks in PoV Gem Rows (3 Swamp, 4 Plains, 5 Mistlands, 6 Ashlands; paid with level and items there).
- PoV's own "One More Ring" node no longer opens a cell; the cells come only from the unlocks.
- **One-time move:** rings in cells that are locked now go back to you as the same items: first your bag, then an equipped backpack (AdventureBackpacks). If both are full, the ring stays without effect and the next spawn tries again. Never the ground.

## Screenshots

The ring cells in the equipment panel (right column). Two are open from the start; the others open with the ring unlocks in PoV Gem Rows.

![Ring cells in the equipment panel](https://cdn.hexium.gg/upload/3534/images/df244fc1d8f00fbe1891bfcc.jpg)

## Installation

Install with a mod manager (for example Gale), or put the DLL into `BepInEx/plugins/Valheim_Senfdeckel-PoV_Ring_Cells_PoV_7_temporary/`.

**Client only.** Gem Rows itself also belongs on the server.

## Configuration

`BepInEx/config/senfdeckel.povringcells.cfg`:

| Section | Setting | Default | Meaning |
|---|---|---|---|
| Ring cells | Enabled | true | Ring cells follow the Gem Rows unlocks; false = as in PoV (2 cells) |

## Compatibility

- Requires Path of Valheiman **7 (beta)**. In use on our server with PoV 7.0.2, with PoV 7.2.1 (2026-12-07, together with PoV Gem Rows 2.1.2) and, since the evening of 2026-12-07, with **PoV 7.3.0** (together with PoV Gem Rows 2.1.3). Gem Rows 2.0.4, the version this package lists as its dependency, switches itself off under PoV 7.2.1: install the current Gem Rows version there. Made for PoV Gem Rows 2.x; without it only the first two ring cells are open. AdventureBackpacks is optional.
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
