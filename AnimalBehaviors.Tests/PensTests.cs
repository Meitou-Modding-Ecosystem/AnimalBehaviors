using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Factions;

namespace AnimalBehaviors.Tests;

/// <summary>
/// docs/animal-behaviors.md "Pen": an animal standing still for a medic is not walked back in or grazed, so it can be treated.
/// </summary>
public sealed class PensTests
{
    static CharacterCold Animal(TaskType? goal) => new()
    {
        Ai = new AiMind
        {
            Squad = new Squad { Id = 0, TemplateId = "t" },
            Goal = goal is { } type
                ? new AiGoal(new AiTask("t", "t", type, TaskPriority.Urgent, TaskTargetType.Specific, TaskEndEvent.Nothing), 0, 24, 1.4f)
                : null,
        },
    };

    [Fact]
    public void An_animal_standing_still_for_a_medic_is_left_alone()
    {
        Assert.True(Pens.StandsForMedic(Animal(TaskType.StandStill)));
    }

    [Fact]
    public void An_idle_animal_or_one_on_another_goal_is_still_penned()
    {
        Assert.False(Pens.StandsForMedic(Animal(null)));
        Assert.False(Pens.StandsForMedic(Animal(TaskType.Idle)));
        Assert.False(Pens.StandsForMedic(new CharacterCold()));
    }
}
