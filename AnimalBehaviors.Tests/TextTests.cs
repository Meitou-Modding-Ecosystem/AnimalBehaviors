using GutenStructure.Localisation;

namespace AnimalBehaviors.Tests;

/// <summary>
/// The texts kept in constants, which the shared translation tests cannot find in the source, are in every catalogue.
/// </summary>
public sealed class TextTests
{
    [Fact]
    public void Constant_texts_are_translated_into_every_Kenshi_language()
    {
        string[] constants = [Hitches.Name, HitchPosts.Full];

        foreach (string code in ModText.Languages)
        {
            Assert.All(constants, text => Assert.NotEqual(text, ModText.Lookup(code, text)));
        }
    }
}
