using System.Text.Json.Nodes;
using GameServer.Modding;

namespace LocalExile.Mods.FullStackDrops;

public sealed class FullStackDropsMod : IMod
{
    // chance is 0..1; mode is "full", "fixed" or "random"; random max 0 = the item's max stack.
    private sealed record Rule(double Chance, string Mode, long Count, long Min, long Max);

    private static readonly string[] Categories = ["currency", "cards", "fragments", "mapfragments", "gold"];

    // Which setting group an item belongs to, or null when the mod must not touch it.
    private static string? Category(string id, string? cls)
    {
        if (id == ItemDrops.GoldId) return "gold";
        // Delirium, Breach and Legion items (some are StackableCurrency by class) and scarabs make up "fragments".
        if (id.Contains("CurrencyAffliction") || id.Contains("CurrencyBreach") || id.Contains("CurrencyLegion") || id.Contains("LegionCocoon")
            || id.Contains("Scarab"))
            return "fragments";
        return cls switch
        {
            "StackableCurrency" => "currency",
            "DivinationCard" => "cards",
            "Breachstone" => "fragments",
            "MapFragment" => "mapfragments",
            _ => null,
        };
    }

    private static double Num(JsonNode? n, double fallback) =>
        n is JsonValue v && v.TryGetValue<double>(out double d) && double.IsFinite(d) ? d : fallback;

    private static string NormMode(string? m) => m is "fixed" or "random" ? m : m == "range" ? "random" : "full";

    private static Rule ReadRule(JsonObject? g, string defaultMode)
    {
        var range = g?["range"] as JsonArray;
        return new(
            Math.Clamp(Num(g?["chance"], 0), 0, 100) / 100,
            NormMode(g?["mode"] is JsonValue mv && mv.TryGetValue<string>(out string? s) ? s : defaultMode),
            (long)Num(g?["count"], 10),
            range is { Count: 2 } ? (long)Num(range[0], 1) : 1,
            range is { Count: 2 } ? (long)Num(range[1], 0) : 0);
    }

    // "50", "100 fixed 10", "30 random 5-15", "20 full". Returns null when the text makes no sense.
    private static Rule? ParseOverride(JsonNode? value, Rule baseRule)
    {
        if (value is JsonValue nv && nv.TryGetValue<double>(out double plain) && double.IsFinite(plain))
            return baseRule with { Chance = Math.Clamp(plain, 0, 100) / 100 };
        if (value is not JsonValue sv || !sv.TryGetValue<string>(out string? text)) return null;
        var parts = text.Replace("%", " ").Replace("-", " ").Replace(",", " ")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0 || !double.TryParse(parts[0], System.Globalization.CultureInfo.InvariantCulture, out double chance)) return null;
        var rule = baseRule with { Chance = Math.Clamp(chance, 0, 100) / 100 };
        if (parts.Length == 1) return rule;
        string mode = NormMode(parts[1]);
        if (parts[1] is not ("full" or "fixed" or "random" or "range")) return null;
        long N(int i, long fallback) => parts.Length > i && long.TryParse(parts[i], out long n) ? n : fallback;
        return mode switch
        {
            "fixed" => rule with { Mode = mode, Count = N(2, rule.Count) },
            "random" => rule with { Mode = mode, Min = N(2, rule.Min), Max = N(3, 0) },
            _ => rule with { Mode = mode },
        };
    }

    private static T Like<T>(T _, long value) => (T)Convert.ChangeType(value, typeof(T));

    public void Load(IModContext mod)
    {
        var settings = mod.Settings<JsonObject>();
        var rules = new Dictionary<string, Rule>();
        foreach (string c in Categories)
            rules[c] = ReadRule(settings[c] as JsonObject, "full");
        mod.Log("Full Stack Drops: " + string.Join(", ", rules.Select(r => $"{r.Key} {r.Value.Chance:P0}")));

        var overrides = new Dictionary<string, Rule>(StringComparer.Ordinal);
        if (settings["items"] is JsonObject items)
            foreach (var (name, value) in items)
            {
                if (Program.Items.Find(name) is not { Supported: true, Stackable: true } type
                    || type.Id == ItemDrops.GoldId || type.Quest is not null || Category(type.Id, type.Class) is not { } cat)
                {
                    mod.Log($"Full Stack Drops: skipping '{name}', not a stackable item this mod covers.");
                    continue;
                }
                if (ParseOverride(value, rules[cat]) is { } rule) overrides[type.Id] = rule;
                else mod.Log($"Full Stack Drops: skipping '{name}', could not read its rule.");
            }
        mod.Log($"Full Stack Drops: {overrides.Count} per-item rule(s).");

        GameEvents.Drops.Add(mod.Manifest.Id, drops =>
            drops.Changes.Add((drop, rng) =>
            {
                var type = drop.Type;
                if (type.Quest is not null || Category(type.Id, type.Class) is not { } cat) return [drop];
                bool gold = cat == "gold";
                if (!gold && (!type.Stackable || type.MaxStack < 2)) return [drop];

                var rule = overrides.TryGetValue(type.Id, out var o) ? o : rules[cat];
                if (rule.Chance <= 0 || rng.NextDouble() >= rule.Chance) return [drop];

                long top = gold ? int.MaxValue : type.MaxStack;
                long lo = Math.Clamp(rule.Min, 1, top);
                long hi = rule.Max <= 0 ? top : Math.Clamp(rule.Max, 1, top);
                if (hi < lo) (lo, hi) = (hi, lo);
                long amount = rule.Mode switch
                {
                    "fixed" => rule.Count,
                    "random" => lo + Math.Min((long)(rng.NextDouble() * (hi - lo + 1)), hi - lo),
                    _ => top,
                };
                amount = Math.Clamp(amount, 1, top);
                return [drop with { Item = drop.Item with { StackSize = Like(type.MaxStack, amount) } }];
            }));
    }
}
