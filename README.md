# Full Stack Drops

A LocalExile server mod. Each stackable item that drops on the ground (monsters, chests, strongboxes, league rewards) has a configurable chance to get a bigger stack: a full stack, an exact amount, or a random amount. It also lets you set the amount of gold a gold drop gives, and the Azurite you get in Delve.
The roll is per item, so out of 5 drops anywhere from 0 to 5 can be changed.

Tested on LocalExile 0.8.0-beta, 0.9.1-beta and 0.10.0-beta.

## Settings

Everything is **off by default**: *Full stack* and *Fixed* start at 0% chance. Each group has:

- **Chance (%)** - for *Full stack* and *Fixed amount* only: chance that each dropped item of that group is changed. 0 = untouched. *Random* has no chance: **every** drop gets a random amount. To turn a group off, set it to *Full stack* with 0%.
- **Stack size** - *Full stack*, *Fixed amount* or *Random between min and max*. The amount box only shows for *Fixed*, the min/max box only for *Random*. A stack is never made smaller than the game rolled it (gold excepted). Nothing goes above the item's max stack, so a max of 100000 on a Chaos Orb just means a full 20.

Groups:

- **Currency** - orbs, scrolls, shards, essences, fossils, omens...
- **Divination cards**
- **Fragments** - scarabs, Delirium orbs and Simulacrum splinters, Breach splinters/blessings/breachstones, Legion splinters/emblems/enshrouding crystals.
- **Map fragments** - map fragments and keys: Vaal, Shaper, Elder, Sirus, Maven and uber boss fragments, Allflame embers, Zorath's eyes, echoes...
- **Gold** - either a *Fixed* amount with a chance (e.g. 10000), or a *Random* range (e.g. 5000 to 50000) applied to every gold drop. A gold pile is at most 65535.
- **Azurite** (Delve) - its own group: a *Fixed* amount with a chance, or a *Random* range, applied to each azurite pickup. Never less than the game gave.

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

## Changelog

### 1.2.1

- Marked compatible with LocalExile 0.10.0-beta.

### 1.2.0
- *Random* no longer needs a chance: every drop gets a random amount. **Gold** set to *Random* now changes every gold drop.
- Chests, strongboxes and league rewards are now covered, not only monster drops.
- A stack is never made smaller than the game rolled it (gold excepted).
- New **Azurite** group for Delve (off by default).
- Fixed a crash in the drop hook when a gold amount was above 65535.
- If you used *Fixed amount* in 1.1.0, set its chance again (it has its own field now).

### 1.1.0
- Added Fragments, Map fragments and Gold groups, each with its own chance.
- Stack size can be *Full*, *Fixed* or *Random*, per group and per item.
- Settings from 1.0.0 are not carried over.

### 1.0.0
- First release: a chance for dropped currency and divination cards to be a full stack.
