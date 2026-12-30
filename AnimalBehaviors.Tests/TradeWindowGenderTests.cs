using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Meitou.Data.Gameplay.Bodies;
using GutenStructure.Localisation;
using Meitou.Localisation;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Dialogue;

namespace AnimalBehaviors.Tests;

/// <summary>
/// The tests that switch the game's language (a global), run alone.
/// </summary>
[CollectionDefinition(nameof(GameLanguageCollection), DisableParallelization = true)]
public sealed class GameLanguageCollection;

/// <summary>
/// docs/animal-behaviors.md "Sexes": the animal buying window's "Gender:" line shows the mod's sex of each animal, in any language.
/// </summary>
[Collection(nameof(GameLanguageCollection))]
public sealed class TradeWindowGenderTests
{
    /// <summary>
    /// In a translated game the engine writes the line's label in the game's own translation; a set female's line still reads Female. Catches the
    /// line looked up by the mod's own translation of the label, which differs from the game's, so it kept the game's "Male".
    /// </summary>
    [Fact]
    public void A_set_females_line_reads_female_in_a_translated_game()
    {
        string folder = Directory.CreateTempSubdirectory("ab-locale").FullName;
        File.WriteAllText(Path.Combine(folder, "main.po"), "msgid \"Gender:\"\nmsgstr \"Género:\"\n\nmsgid \"Male\"\nmsgstr \"Macho\"\n");
        try
        {
            Loc.Use(new GameLanguage("es_ES", false, null, folder, null, null));
            using var world = new World(new WorldSettings { Seed = 3, Threads = 1, PublishSnapshots = false }, new OpenGroundWalkability((_, _) => 0));
            var sexes = new Sexes();
            sexes.Assigned[41] = true;
            var (id, label) = (Animal(world, 41), Loc.Tr("Gender:"));
            (string, string)[] panel = [(Loc.Tr("Strength:"), "10"), (label, Loc.Tr("Male"))];

            TradeWindowGender.Rewrite(world, sexes, [new CharacterTradeRow(id, "Garru", 100, panel, [])]);

            Assert.Equal((label, ModText.Get("Female")), panel[1]);
        }
        finally
        {
            Loc.Use(GameLanguage.English);
            Directory.Delete(folder, true);
        }
    }

    /// <summary>
    /// The engine the mod builds against has the window opening and the place the patch reads the opened window from, so the patch is applied.
    /// Catches an engine that renames them: the patch then turns itself off and every animal reads Male, which the other tests (calling the rewrite
    /// directly) do not see. Meitou 0.28.0 did this, moving the one window to a window per seat.
    /// </summary>
    [Fact]
    public void The_patch_finds_the_engines_trade_window()
    {
        Assert.True(TradeWindowGender.Hooked);
    }

    /// <summary>
    /// A window for buying animals opened for one seat has its set female's line rewritten to Female; the window another seat has open is left
    /// alone, and so is a window that is not for buying animals. Catches the window read from the wrong place, or a seat's window mixed up with
    /// another's.
    /// </summary>
    [Fact]
    public void The_window_opened_for_a_seat_reads_its_females()
    {
        using var world = new World(new WorldSettings { Seed = 3, Threads = 1, PublishSnapshots = false }, new OpenGroundWalkability((_, _) => 0));
        var sexes = new Sexes();
        sexes.Assigned[41] = true;
        var id = Animal(world, 41);
        string label = Loc.Tr("Gender:");
        (string, string)[] opened = [(label, Loc.Tr("Male"))], other = [(label, Loc.Tr("Male"))], slaves = [(label, Loc.Tr("Male"))];
        var trading = Trading(id,
            (2, CharacterTradeKind.AnimalBuying, opened), (1, CharacterTradeKind.AnimalBuying, other), (3, CharacterTradeKind.SlaveBuying, slaves));

        TradeWindowGender.Apply(trading, world, 2, sexes);
        TradeWindowGender.Apply(trading, world, 3, sexes);

        Assert.Equal((label, ModText.Get("Female")), opened[0]);
        Assert.Equal((label, Loc.Tr("Male")), other[0]);
        Assert.Equal((label, Loc.Tr("Male")), slaves[0]);
    }

    /// <summary>
    /// The engine's character trading with a window open for each seat given: its kind and the first panel of its one row, for
    /// <paramref name="animal"/> (built without its systems: only the open windows are read).
    /// </summary>
    static object Trading(CharacterId animal, params (int Seat, CharacterTradeKind Kind, (string, string)[] Panel)[] windows)
    {
        var type = typeof(CharacterTradeRow).Assembly.GetType("Meitou.Simulation.Dialogue.CharacterTrading", throwOnError: true)!;
        var record = type.GetNestedType("CharacterTrade", BindingFlags.NonPublic)!;
        var trading = RuntimeHelpers.GetUninitializedObject(type);
        var open = (IDictionary)Activator.CreateInstance(typeof(SortedDictionary<,>).MakeGenericType(typeof(int), record))!;
        foreach (var (seat, kind, panel) in windows)
        {
            IReadOnlyList<CharacterTradeRow> rows = [new CharacterTradeRow(animal, "Garru", 100, panel, [])];
            open[seat] = Activator.CreateInstance(record, 1L, kind, CharacterId.None, CharacterId.None, rows)!;
        }

        type.GetField("_characterTrades", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(trading, open);
        return trading;
    }

    /// <summary>
    /// An animal with portrait serial <paramref name="serial"/>.
    /// </summary>
    static CharacterId Animal(World world, uint serial)
    {
        var cold = new CharacterCold
        {
            Name = "Garru", PortraitSerial = serial, Race = new RaceData { StringId = "garru", Name = "Garru" },
            Fighter = new Fighter(null) { IsAnimal = true }, Medical = new MedicalState([]), Stats = new CharacterStats(),
        };
        return world.Characters.Spawn(new CharacterHot { Position = Vector3.Zero }, cold, world.Tick);
    }
}
