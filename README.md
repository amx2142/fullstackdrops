# Full Stack Drops

A LocalExile server mod: each dropped currency or divination card has a configurable chance to be a full stack.
The roll is per item, so out of 5 drops anywhere from 0 to 5 can be full stacks.

Tested on LocalExile 0.8.0-beta.

## Settings

All chances are 0 by default, so **set them after installing**.

- **All currency (%)** - chance for any stackable currency.
- **All divination cards (%)** - chance for any card.
- **Per-item override (%)** - item name (e.g. `Chaos Orb`) and a chance. Wins over the two above; 0 means never.

Gold, flasks and quest items are never touched. Scarabs and map fragments are not included.

## Next steps

- Look into fragments and map fragments.
- Cover anything else that can stack (e.g. resonators, scarabs).

## Manual install

Extract the release ZIP into `Mods/Binaries/fullstackdrops/` and restart the server.
