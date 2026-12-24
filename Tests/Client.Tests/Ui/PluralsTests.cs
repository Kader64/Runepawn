using Runepawn.Client.Ui;
using Xunit;

namespace Runepawn.Client.Tests;

public sealed class PluralsTests
{
    [Theory]
    [InlineData(1, "turns_one")]
    [InlineData(2, "turns_few")]
    [InlineData(4, "turns_few")]
    [InlineData(5, "turns_many")]
    [InlineData(12, "turns_many")]
    [InlineData(22, "turns_few")]
    public void Number_chooses_the_form(int count, string key) => Assert.Equal(key, Plurals.Key("turns", count));
}
