using System.Text.Json.Nodes;
using GameServer.Modding;

namespace LocalExile.Mods.FullStackDrops;

public sealed class FullStackDropsMod : IMod
{
    public void Load(IModContext mod)
    {
        var settings = mod.Settings<JsonObject>();
        double Pct(string key) => settings[key] is JsonValue v && v.TryGetValue<double>(out double d) && double.IsFinite(d)
            ? Math.Clamp(d, 0, 100) / 100 : 0;
        double allCurrency = Pct("allCurrency"), allCards = Pct("allCards");

        var overrides = new Dictionary<string, double>(StringComparer.Ordinal);
        if (settings["items"] is JsonObject items)
            foreach (var (name, value) in items)
            {
                if (value is not JsonValue v || !v.TryGetValue<double>(out double pct) || !double.IsFinite(pct)) continue;
                if (Program.Items.Find(name) is not { Supported: true, Stackable: true } type
                    || type.Class is not ("StackableCurrency" or "DivinationCard") || type.Id == ItemDrops.GoldId || type.Quest is not null)
                {
                    mod.Log($"Full Stack Drops: skipping '{name}', not a stackable currency or card the server knows.");
                    continue;
                }
                overrides[type.Id] = Math.Clamp(pct, 0, 100) / 100;
            }
        mod.Log($"Full Stack Drops: all currency {allCurrency:P0}, all cards {allCards:P0}, {overrides.Count} override(s).");

        GameEvents.Drops.Add(mod.Manifest.Id, drops =>
            drops.Changes.Add((drop, rng) =>
            {
                var type = drop.Type;
                if (!type.Stackable || type.MaxStack < 2 || type.Id == ItemDrops.GoldId || type.Quest is not null) return [drop];
                double chance = overrides.TryGetValue(type.Id, out double o) ? o
                    : type.Class == "StackableCurrency" ? allCurrency
                    : type.Class == "DivinationCard" ? allCards : 0;
                return chance > 0 && rng.NextDouble() < chance
                    ? [drop with { Item = drop.Item with { StackSize = type.MaxStack } }]
                    : [drop];
            }));
    }
}
