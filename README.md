# Full Stack Drops

A LocalExile server mod. Each dropped stackable item has a configurable chance to get a bigger stack: a full stack, an exact amount, or a random amount. It also lets you set the amount of gold a gold drop gives.
The roll is per item, so out of 5 drops anywhere from 0 to 5 can be changed.

Tested on LocalExile 0.8.0-beta and 0.9.1-beta.

## Settings

Everything is **off (0%) by default, so set the chances after installing**. Each group has:

- **Chance (%)** - chance that each dropped item of that group is changed. 0 = untouched.
- **Stack size** - *Full stack*, *Fixed amount* or *Random between min and max*. The amount box only shows for *Fixed*, the min/max box only for *Random*. Nothing goes above the item's max stack, so a max of 100000 on a Chaos Orb just means a full 20.

Groups:

- **Currency** - orbs, scrolls, shards, essences, fossils, omens...
- **Divination cards**
- **Fragments** - scarabs, Delirium orbs and Simulacrum splinters, Breach splinters/blessings/breachstones, Legion splinters/emblems/enshrouding crystals.
- **Map fragments** - map fragments and keys: Vaal, Shaper, Elder, Sirus, Maven and uber boss fragments, Allflame embers, Zorath's eyes, echoes...
- **Gold** - same chance, then a *Fixed* amount (e.g. 10000) or a *Random* range (e.g. 5000 to 50000) as the gold of a gold drop.

**Per-item override** - item name (e.g. `Chaos Orb`) and a rule written as `chance [mode] [amount]`. It wins over the group:

| Rule | Meaning |
|---|---|
| `50` | 50% chance, keeps the group's stack size |
| `100 full` | always a full stack |
| `100 fixed 10` | always exactly 10 |
| `30 random 5-15` | 30% chance, random 5 to 15 |
| `0` | never changed |

Flasks and quest items are never touched.

## Manual install

Extract the release ZIP into `Mods/Binaries/fullstackdrops/` and restart the server.
