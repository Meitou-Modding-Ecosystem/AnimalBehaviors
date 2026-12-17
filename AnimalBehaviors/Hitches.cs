using GutenStructure.Localisation;
using System.Reflection;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Player;
using Meitou.Simulation.Production;

namespace AnimalBehaviors;

/// <summary>
/// One hitched animal as the checks see it: its slot, its character, the post it is hitched to.
/// </summary>
public readonly record struct Hitched(int Slot, CharacterCold Cold, BuildSite Post);

/// <summary>
/// The Hitched job (docs/animal-behaviors.md "Hitching"): which animals hold it and on which post, each post's room, and the animal facts the pen
/// and dependents (breeding) read.
/// </summary>
public static class Hitches
{
    /// <summary>
    /// The job's task type, claimed with <c>AddJobType</c> (inside the number block 4900 to 4999, README "Numbers").
    /// </summary>
    public const TaskType Type = (TaskType)4901;

    /// <summary>
    /// The job's name in the jobs list (<c>AddJobType</c>).
    /// </summary>
    public const string Name = "Hitched";

    /// <summary>
    /// The age from which an animal is an adult: the game's own "Adult" label (below 0.4 "Pup", below 0.6 "Teen"); elders count too.
    /// </summary>
    public const float AdultAge = 0.6f;

    /// <summary>
    /// The engine's offer option for any faction's buildings (<c>ModJobOffer.Owners</c>), or null on an engine without it.
    /// </summary>
    static readonly PropertyInfo? OwnersOption = typeof(ModJobOffer).GetProperty("Owners");

    /// <summary>
    /// The value of <c>ModJobOwners.Any</c>.
    /// </summary>
    const int AnyOwner = 1;

    /// <summary>
    /// The job as the engine offers it: on every marked hitching post, to animals (<c>AddJobOffer</c>), any faction's posts included where the
    /// engine has the option.
    /// </summary>
    public static ModJobOffer Offer(IReadOnlyList<string> posts)
    {
        var offer = new ModJobOffer(Type, posts, ModText.Get("Hitch here"), ModJobTakers.Animals);

        // Set by name: Owners is a MeitouClient fork option no release has yet, and a direct reference would refuse the mod on releases. Without it
        // the engine offers the job on the player's posts only.
        OwnersOption?.SetValue(offer, Enum.ToObject(OwnersOption.PropertyType, AnyOwner));
        return offer;
    }

    /// <summary>
    /// Whether the running engine offers the job on other factions' posts.
    /// </summary>
    public static bool OffersForeign => OwnersOption is not null;

    /// <summary>
    /// The post a character is hitched to, or null.
    /// </summary>
    public static string? PostOf(CharacterCold cold) => cold.Jobs.Find(j => j.Type == Type)?.Site;

    /// <summary>
    /// Whether a hitched animal keeps to its post now (AnimalBehaviors #62): its jobs switch is on (the Hitched job is work round the base, so it
    /// does not hold with the switch off, as the engine's own jobs, <c>PermaJobs.IgnoresSwitch</c>) and it stands on no other job of its list (a
    /// Bodyguard or Staying close, which run with the switch off, or a dependent's job). Otherwise the pen leaves it alone (<see cref="Pens.Tend"/>).
    /// </summary>
    public static bool Working(CharacterCold cold)
    {
        if ((cold.Orders & CharacterOrders.Jobs) == 0) return false;
        if (cold.Running is not { Source: TaskSource.Job } run || (uint)run.Job >= (uint)cold.Jobs.Count) return true;

        return cold.Jobs[run.Job].Type == Type;
    }

    /// <summary>
    /// Hitches a character to a post: a job already held moves to the new post in its place in the list, else it is added last.
    /// </summary>
    public static void Hitch(CharacterCold cold, string post)
    {
        int at = cold.Jobs.FindIndex(j => j.Type == Type);
        if (at >= 0) cold.Jobs[at] = new PermaJob(Type, post);
        else cold.Jobs.Add(new PermaJob(Type, post));
    }

    /// <summary>
    /// Unhitches a character.
    /// </summary>
    public static void Unhitch(CharacterCold cold) => cold.Jobs.RemoveAll(j => j.Type == Type);

    /// <summary>
    /// The living hitched animals whose post (any faction's) still stands finished; a hitch on a post that is gone or unfinished is taken off.
    /// </summary>
    public static List<Hitched> All(World world)
    {
        var list = new List<Hitched>();
        var table = world.Characters;
        for (int s = 0; s < table.HighWater; s++)
        {
            if (Animal(world, s) is not { } cold || PostOf(cold) is null) continue;

            if (Site(world, cold) is { } site) list.Add(new Hitched(s, cold, site));
            else Unhitch(cold);
        }

        return list;
    }

    /// <summary>
    /// The living hitched animals at one post, in slot order. Reads only: a hitch on a post that is gone stays until <see cref="All"/> takes it off.
    /// </summary>
    public static List<Hitched> At(World world, BuildSite post)
    {
        var list = new List<Hitched>();
        var table = world.Characters;
        for (int s = 0; s < table.HighWater; s++)
        {
            if (Animal(world, s) is { } cold && PostOf(cold) == post.Id && Site(world, cold) is { } site) list.Add(new Hitched(s, cold, site));
        }

        return list;
    }

    /// <summary>
    /// The finished post (any faction's) a character is hitched to, or null (not hitched, or its post is gone or unfinished). Reads only.
    /// </summary>
    public static BuildSite? Site(World world, CharacterCold cold)
    {
        if (PostOf(cold) is not { } post) return null;

        return world.Buildings.Find(post) is { Complete: true } site ? site : null;
    }

    /// <summary>
    /// The living player character in a slot, or null.
    /// </summary>
    public static CharacterCold? Animal(World world, int slot)
    {
        var table = world.Characters;
        if (slot < 0 || slot >= table.HighWater || !table.Next[slot].Alive) return null;

        return table.Cold(slot) is { IsPlayer: true, DiedTick: < 0 } cold ? cold : null;
    }

    /// <summary>
    /// Whether an animal is an adult (<see cref="AdultAge"/>).
    /// </summary>
    public static bool Adult(CharacterCold cold) => cold.Age >= AdultAge;

    /// <summary>
    /// The animal's hunger (3 full, 2 and more well fed, below 1 starving); 3 for one without a body.
    /// </summary>
    public static float Hunger(CharacterCold cold) => cold.Medical?.Hunger ?? 3;

    /// <summary>
    /// The words for a hunger level, as the breeding chance groups it.
    /// </summary>
    public static string Fed(float hunger) => hunger >= 2 ? "well fed" : hunger >= 1 ? "hungry" : "starving";

    /// <summary>
    /// Whether an animal is down (knocked out, carried, ragdolled) and so not walked anywhere.
    /// </summary>
    public static bool Down(CharacterCold cold) => CharacterFacts.Down(cold) || !cold.CarriedBy.IsNone;
}
