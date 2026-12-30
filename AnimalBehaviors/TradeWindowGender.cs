using GutenStructure.Localisation;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using Meitou.Localisation;
using Meitou.Simulation;
using Meitou.Simulation.Dialogue;

namespace AnimalBehaviors;

/// <summary>
/// The animal buying window's "Gender:" line shows the mod's sex of each animal (<see cref="Sexes"/>), so a set female (Husbandry's Beastmaster stock) reads Female.
/// The game takes the line from the look's <c>sex female</c>, which no animal has (docs/animal-behaviors.md "Sexes"). A postfix on the window's
/// opening (<c>CharacterTrading.OpenCharacterTrade</c>, an engine class the mod cannot name) rewrites the line in the rows it just made; display
/// only.
/// </summary>
[HarmonyPatch]
static class TradeWindowGender
{
    /// <summary>
    /// The sexes of the latest world (set by its system).
    /// </summary>
    public static Sexes? Sexes { get; set; }

    /// <summary>
    /// The label of the line rewritten, as the engine writes it before translating it.
    /// </summary>
    const string GenderLabel = "Gender:";

    /// <summary>
    /// The engine's character trading class.
    /// </summary>
    static readonly Type? TradingType = AccessTools.TypeByName("Meitou.Simulation.Dialogue.CharacterTrading");

    /// <summary>
    /// The open windows by player seat (Meitou 0.28.0 on: each private record holds the kind and rows); null in an older game.
    /// </summary>
    static readonly FieldInfo? WindowsField = TradingType is null ? null : AccessTools.Field(TradingType, "_characterTrades");

    /// <summary>
    /// The one open window of a game before Meitou 0.28.0; null in a newer game.
    /// </summary>
    static readonly FieldInfo? WindowField = TradingType is null || WindowsField is not null ? null : AccessTools.Field(TradingType, "_characterTrade");

    /// <summary>
    /// The method patched; null in a game without it.
    /// </summary>
    static readonly MethodInfo? Opening = TradingType is null ? null : AccessTools.Method(TradingType, "OpenCharacterTrade");

    /// <summary>
    /// Whether the running game has the window opening and a place to read the window it opened: without both the line stays as the game shows it.
    /// </summary>
    internal static bool Hooked => Opening is not null && (WindowsField is not null || WindowField is not null);

    /// <summary>
    /// Whether to patch (<see cref="Hooked"/>).
    /// </summary>
    static bool Prepare() => Hooked;

    /// <summary>
    /// The method patched.
    /// </summary>
    static MethodBase TargetMethod() => Opening!;

#pragma warning disable IDE1006 // Harmony passes the patched object and the arguments only to parameters named __instance and __args.
    /// <summary>
    /// Rewrites the gender line of each animal row of a window just opened for buying animals. The arguments are the world and, from Meitou
    /// 0.28.0, the seat the window opened for.
    /// </summary>
    static void Postfix(object __instance, object[] __args)
#pragma warning restore IDE1006
    {
        if (Sexes is not { } sexes || __args is not [World world, ..]) return;

        Apply(__instance, world, __args is [_, int seat, ..] ? seat : 0, sexes);
    }

    /// <summary>
    /// Rewrites the gender lines of the window that <paramref name="trading"/> (the engine's <c>CharacterTrading</c>) holds open for
    /// <paramref name="seat"/>, when it is a window for buying animals.
    /// </summary>
    internal static void Apply(object trading, World world, int seat, Sexes sexes)
    {
        if (Window(trading, seat) is not { } window) return;
        if (Traverse.Create(window).Property("Kind").GetValue<CharacterTradeKind>() != CharacterTradeKind.AnimalBuying) return;

        Rewrite(world, sexes, Traverse.Create(window).Property("Rows").GetValue<IReadOnlyList<CharacterTradeRow>>());
    }

    /// <summary>
    /// The window <paramref name="trading"/> holds open for <paramref name="seat"/>; in a game before Meitou 0.28.0, its one window.
    /// </summary>
    static object? Window(object trading, int seat)
    {
        if (WindowsField?.GetValue(trading) is IDictionary windows) return windows.Contains(seat) ? windows[seat] : null;

        return WindowField?.GetValue(trading);
    }

    /// <summary>
    /// Rewrites the gender line of each row's first panel with the mod's sex of its animal. The line is found by its label as the engine writes it,
    /// in the game's own translation (<c>Loc.Tr</c>), which need not match the mod's catalogue.
    /// </summary>
    internal static void Rewrite(World world, Sexes sexes, IReadOnlyList<CharacterTradeRow> rows)
    {
        string label = Loc.Tr(GenderLabel);
        foreach (var row in rows)
        {
            if (row.Panel1 is not ValueTuple<string, string>[] panel || !world.Characters.TryResolveNext(row.Character, out int slot)) continue;
            if (world.Characters.Cold(slot) is not { } cold) continue;

            int line = Array.FindIndex(panel, p => p.Item1 == label);
            if (line >= 0) panel[line] = (label, ModText.Get(sexes.Female(cold) ? "Female" : "Male"));
        }
    }
}
