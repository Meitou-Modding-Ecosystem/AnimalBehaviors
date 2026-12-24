using System.Numerics;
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
