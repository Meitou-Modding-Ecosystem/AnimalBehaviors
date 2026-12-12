using System.Numerics;
using Meitou.Data.Gameplay.Ai;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Player;
using Meitou.Simulation.Production;

namespace AnimalBehaviors.Tests;

/// <summary>
/// docs/animal-behaviors.md "Pen": the Hitched job is work round the base, so with an animal's Jobs switch off, or while it stands on another job
/// of its list, the pen leaves it alone and ends a walk back it started (AnimalBehaviors #62).
/// </summary>
public sealed class JobsSwitchTests
{
    /// <summary>
    /// An animal idle outside its pen is walked back with its jobs on and left where it is with them off. Catches the post pulling an animal back
    /// while its jobs are off.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_animal_outside_its_pen_is_walked_back_only_with_its_jobs_on(bool jobs)
    {
        using var world = Empty();
        var h = Hitch(world, new Vector3(500, 0, 0));
        if (!jobs) h.Cold.Orders &= ~CharacterOrders.Jobs;

        Pens.Tend(world, h, Settings(), Purpose);

        Assert.Equal(jobs, Task(world, h) == CharacterTask.GoTo);
    }

    /// <summary>
    /// A walk back the pen started ends as soon as the animal's jobs go off. Catches the animal walking on to its post before it may follow.
    /// </summary>
    [Fact]
    public void A_walk_back_ends_when_the_jobs_go_off()
    {
        using var world = Empty();
        var h = Hitch(world, new Vector3(500, 0, 0));
        Pens.Tend(world, h, Settings(), Purpose);
        Assert.Equal(CharacterTask.GoTo, Task(world, h));

        h.Cold.Orders &= ~CharacterOrders.Jobs;
        Pens.Tend(world, h, Settings(), Purpose);

        Assert.Equal(CharacterTask.Idle, Task(world, h));
        Assert.Null(h.Cold.Running);
    }

    /// <summary>
    /// The release ends only the pen's own walk: a walk of anything else is left alone. Catches a release stopping a walk the pen did not start.
    /// </summary>
    [Fact]
    public void A_release_leaves_other_walks_alone()
    {
        using var world = Empty();
        var h = Hitch(world, new Vector3(500, 0, 0));
        TaskStart.Walk(world, h.Slot, new Vector2(1600, 1000), SpeedMode.Walk, TaskType.MoveOnFreeWill, TaskSource.Npc);
        var walk = h.Cold.Running;
        h.Cold.Orders &= ~CharacterOrders.Jobs;

        Pens.Tend(world, h, Settings(), Purpose);

        Assert.Same(walk, h.Cold.Running);
        Assert.Equal(CharacterTask.GoTo, Task(world, h));
    }

    /// <summary>
    /// An animal standing on another job of its list (a Staying close, the bodyguard's follow) is not on the Hitched job, and one on no job or with
    /// only the Hitched job is. Catches the pen pulling a following animal back to its post.
    /// </summary>
    [Fact]
    public void An_animal_on_another_job_does_not_work_the_hitched_job()
    {
        var cold = new CharacterCold();
        cold.Jobs.Add(PermaJob.OfCharacter(TaskType.Unnamed289, new CharacterId(1, 0)));
        cold.Jobs.Add(new PermaJob(Hitches.Type, "post"));
        Assert.True(Hitches.Working(cold));

        cold.Running = new RunningTask(CharacterTask.Idle, TaskType.Unnamed289, TaskSource.Job, 0, new CharacterId(1, 0), null, 0);
        Assert.False(Hitches.Working(cold));

        cold.Running = new RunningTask(CharacterTask.Idle, Hitches.Type, TaskSource.Job, 1, CharacterId.None, "post", 0);
        Assert.True(Hitches.Working(cold));

        cold.Orders &= ~CharacterOrders.Jobs;
        Assert.False(Hitches.Working(cold));
    }

    /// <summary>
    /// The pen's roll purpose in these tests.
    /// </summary>
    static readonly RngPurpose Purpose = Sexes.Purpose;

    /// <summary>
    /// Pen settings without grazing, so only the walk back moves an animal.
    /// </summary>
    static AnimalSettings Settings() => new() { Grazing = false };

    /// <summary>
    /// The animal's task now.
    /// </summary>
    static CharacterTask Task(World world, Hitched h) => (CharacterTask)world.Characters.Next[h.Slot].Task;

    /// <summary>
    /// A world of dry open ground with nothing on it but movement, the player's faction 0.
    /// </summary>
    static World Empty()
    {
        var ground = new OpenGroundWalkability((_, _) => WorldWater.Height + 100);
        var world = new World(new WorldSettings { Seed = 5, Threads = 1, PublishSnapshots = false }, ground, [new MovementSystem(new PathService(ground, true))]);
        world.Player.Faction = 0;
        return world;
    }

    /// <summary>
    /// A player's animal hitched to a finished post at (1000, 0, 1000), standing idle <paramref name="offset"/> from it.
    /// </summary>
    static Hitched Hitch(World world, Vector3 offset)
    {
        var post = new BuildSite
        {
            Id = "1-test-INGAME", Record = "post", Position = new Vector3(1000, 0, 1000), Rotation = Quaternion.Identity, Owner = 0, Materials = [],
            Complete = true,
        };
        world.Buildings.Add(post);
        var cold = new CharacterCold
        {
            Name = "Garru", IsPlayer = true, Race = new RaceData { StringId = "garru", Name = "Garru" },
            Fighter = new Fighter(null) { IsAnimal = true }, Medical = new MedicalState([]), Stats = new CharacterStats(),
        };
        Hitches.Hitch(cold, post.Id);
        var id = world.Characters.Spawn(new CharacterHot { Position = post.Position + offset }, cold, world.Tick);
        Assert.True(world.Characters.TryResolveNext(id, out int slot));
        return new Hitched(slot, cold, post);
    }
}
