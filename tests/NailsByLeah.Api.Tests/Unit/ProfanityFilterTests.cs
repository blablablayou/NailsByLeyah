using NailsByLeah.Api.Validation;

namespace NailsByLeah.Api.Tests.Unit;

/// <summary>Names and usernames chosen at sign-up must not carry slurs or profanity.</summary>
public sealed class ProfanityFilterTests
{
    [Theory]
    [InlineData("nigga")]
    [InlineData("Nigga")]
    [InlineData("n*gga")]
    [InlineData("N1gga")]
    [InlineData("n-i-g-g-a")]
    [InlineData("n i g g a")]
    [InlineData("niggaaaa")]
    [InlineData("f@ck")]
    [InlineData("$hit")]
    [InlineData("PUTA")]
    [InlineData("Putang ina")]
    [InlineData("Leah Gago")]
    public void Slurs_and_profanity_are_blocked_however_they_are_typed(string text) =>
        Assert.True(ProfanityFilter.IsBlocked(text));

    [Theory]
    [InlineData("Leah")]
    [InlineData("Santos")]
    [InlineData("José-María")]
    [InlineData("class")]
    [InlineData("Assess")]
    [InlineData("computer")]
    [InlineData("O'Brien & Co.")]
    public void Ordinary_names_are_not_blocked(string text) =>
        Assert.False(ProfanityFilter.IsBlocked(text));

    [Fact]
    public void Blank_text_is_not_blocked() => Assert.False(ProfanityFilter.IsBlocked("   "));
}
