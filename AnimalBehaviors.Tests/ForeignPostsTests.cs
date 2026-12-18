using System.Numerics;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Construction;

namespace AnimalBehaviors.Tests;

/// <summary>
/// docs/animal-behaviors.md "Other factions' posts" in a clans game (AnimalBehaviors #95): an animal is at home at its own faction's post, so a
/// clan's animals at the clan's post are never asked the rules, while any faction's animals at another's post are.
/// </summary>
public sealed class ForeignPostsTests
{
    /// <summary>
    /// The host's faction, a clan's and a faction no human plays.
    /// </summary>
    const int Host = 2, Clan = 5, Stranger = 9;

    /// <summary>
    /// Whether the rules are asked for an animal of <paramref name="animal"/> at a post of <paramref name="owner"/>. Catches a clan's own post
    /// treating its animals as visitors (only the host's faction was checked).
    /// </summary>
    [Theory]
    [InlineData(Host, Host, false)]
    [InlineData(Clan, Clan, false)]
    [InlineData(Clan, Host, true)]
    [InlineData(Host, Clan, true)]
    [InlineData(Clan, Stranger, true)]
    public void The_rules_are_asked_only_away_from_the_animals_own_faction(int animal, int owner, bool asked)
    {
        using var world = World();
        var h = Hitch(world, animal, owner);
        var askedFor = new List<int>();
        var rules = new HitchRules();
        rules.Add("dependent", use => { askedFor.Add(use.Owner); return null; });

        var left = new ForeignPosts(rules, _ => { }).Check(world, [h]);

        int[] expected = asked ? [owner] : [];
        Assert.Single(left);
        Assert.Equal(expected, askedFor);
    }

    /// <summary>
    /// A refusing rule leaves a clan's animal hitched at the clan's own post and unhitches it at another's. Catches a dependent's fee or refusal
    /// unhitching a clan's animals at home.
    /// </summary>
    [Theory]
    [InlineData(Clan, true)]
    [InlineData(Host, false)]
    public void A_refusal_unhitches_a_clans_animal_only_away_from_home(int owner, bool stays)
    {
        using var world = World();
        var h = Hitch(world, Clan, owner);
        var rules = new HitchRules();
        rules.Add("dependent", _ => "Pay 50 cats");

        var left = new ForeignPosts(rules, _ => { }).Check(world, [h]);

        Assert.Equal(stays, left.Count == 1);
        Assert.Equal(stays ? h.Post.Id : null, Hitches.PostOf(h.Cold));
    }

    /// <summary>
    /// A world the host plays at <see cref="Host"/>.
    /// </summary>
    static World World()
    {
        var world = new World(new WorldSettings { Seed = 7, Threads = 1, PublishSnapshots = false }, new OpenGroundWalkability((_, _) => 0));
        world.Player.Faction = Host;
        return world;
    }

    /// <summary>
    /// A played animal of faction <paramref name="animal"/> hitched to a finished post of faction <paramref name="owner"/>.
    /// </summary>
    static Hitched Hitch(World world, int animal, int owner)
    {
        var post = new BuildSite
        {
            Id = $"{owner}-post-INGAME", Record = "post", Position = new Vector3(1000, 0, 1000), Rotation = Quaternion.Identity, Owner = owner,
            Materials = [], Complete = true,
        };
        world.Buildings.Add(post);
        var cold = new CharacterCold
        {
            Name = "Garru", IsPlayer = true, Faction = animal, PortraitSerial = 41, Race = new RaceData { StringId = "garru", Name = "Garru" },
            Fighter = new Fighter(null) { IsAnimal = true }, Medical = new MedicalState([]), Stats = new CharacterStats(),
        };
        Hitches.Hitch(cold, post.Id);
        var id = world.Characters.Spawn(new CharacterHot { Position = post.Position }, cold, world.Tick);
        Assert.True(world.Characters.TryResolveNext(id, out int slot));
        return new Hitched(slot, cold, post);
    }
}
