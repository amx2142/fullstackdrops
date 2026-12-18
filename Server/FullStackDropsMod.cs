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
        string mode = NormMode(g?["mode"] is JsonValue mv && mv.TryGetValue<string>(out string? s) ? s : defaultMode);
        // Random applies to every drop; per-item text rules still carry their own chance.
        double chance = mode == "random" ? 100 : Num((mode == "fixed" ? g?["fixedChance"] : null) ?? g?["chance"], 0);
        return new(
            Math.Clamp(chance, 0, 100) / 100,
            mode,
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

        HookAzurite(mod, ReadRule(settings["azurite"] as JsonObject, "fixed"));

        // Every new loot item passes this once on its way to the ground (monsters, chests, league rewards),
        // never one a player put down. Some rewards are prepared twice, so results are remembered.
        var done = new System.Runtime.CompilerServices.ConditionalWeakTable<object, object>();
        GameEvents.GroundItemPreparing.Add(mod.Manifest.Id, (_, item) =>
        {
            if (done.TryGetValue(item, out var _prior)) return item;
            var result = item;
            if (Program.Items.ByHash(item.TypeHash) is { Quest: null } type && Category(type.Id, type.Class) is { } cat)
            {
                bool gold = cat == "gold";
                var rule = overrides.TryGetValue(type.Id, out var o) ? o : rules[cat];
                if ((gold || (type.Stackable && type.MaxStack >= 2)) && rule.Chance > 0 && Random.Shared.NextDouble() < rule.Chance)
                {
                    long top = gold ? ushort.MaxValue : type.MaxStack;
                    long lo = Math.Clamp(rule.Min, 1, top);
                    long hi = rule.Max <= 0 ? top : Math.Clamp(rule.Max, 1, top);
                    if (hi < lo) (lo, hi) = (hi, lo);
                    long amount = rule.Mode switch
                    {
                        "fixed" => rule.Count,
                        "random" => Random.Shared.NextInt64(lo, hi + 1),
                        _ => top,
                    };
                    // Never take items away from a stack (league hauls can be large); gold is set as asked.
                    amount = Math.Clamp(amount, gold ? 1 : item.StackSize, Math.Max(top, gold ? 1 : item.StackSize));
                    result = item with { StackSize = (ushort)amount };
                }
            }
            done.AddOrUpdate(result, result);
            return result;
        });
    }

    // Azurite never lies on the ground as an item and has no event, so the mod watches the Delve balance and
    // tops up each gain. Keyed by account and league, like the balance itself.
    private static void HookAzurite(IModContext mod, Rule rule)
    {
        mod.Log($"Full Stack Drops: azurite {rule.Chance:P0}");
        if (rule.Chance <= 0) return;
        var seen = new System.Collections.Concurrent.ConcurrentDictionary<string, (string? Text, long Balance)>();
        GameEvents.AreaTick.Add(mod.Manifest.Id, entered => async (player, seconds) =>
        {
            var account = Program.WorldOf(player).AccountData;
            string key = $"{player.Character.Account ?? player.Character.Name}|{player.Character.League}";
            string? text = account.Get("delve");
            bool known = seen.TryGetValue(key, out var last);
            if (known && last.Text == text) return;
            long balance = Balance(text);
            seen[key] = (text, balance);
            long gain = balance - last.Balance;
            if (!known || gain <= 0 || Random.Shared.NextDouble() >= rule.Chance) return;

            long lo = Math.Max(1, rule.Min), hi = Math.Max(lo, rule.Max);
            long amount = rule.Mode == "random" ? Random.Shared.NextInt64(lo, hi + 1) : rule.Count;
            if (amount <= gain) return;
            long total = Math.Min(uint.MaxValue, last.Balance + amount);
            bool changed = account.Change("delve", current =>
            {
                if (current != text || JsonNode.Parse(current!) is not JsonObject delve) return null;
                delve["Azurite"] = (uint)total;
                return delve.ToJsonString();
            });
            if (!changed) return;
            seen[key] = (account.Get("delve"), total);
            await Program.PlayerOf(player).Send(GameServer.Core.Protocol.Instance.InstanceDelve.AzuriteChanged((uint)total),
                $"Full Stack Drops: azurite +{total - balance}");
        });
    }

    private static long Balance(string? delve) =>
        delve is not null && JsonNode.Parse(delve) is JsonObject o ? (long)Num(o["Azurite"], 0) : 0;
}
