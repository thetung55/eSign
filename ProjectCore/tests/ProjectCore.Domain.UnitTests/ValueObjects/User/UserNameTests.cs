using FluentAssertions;
using ProjectCore.Domain.ValueObjects.User;

namespace ProjectCore.Domain.UnitTests.ValueObjects.User;

public class UserNameTests
{
    [Theory]
    [InlineData("admin", "admin")]
    [InlineData("  john  ", "john")]
    public void Constructor_WithValidUserName_TrimsAndStoresValue(string input, string expected)
    {
        var userName = new UserName(input);

        userName.Value.Should().Be(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_WithEmptyValue_ThrowsArgumentException(string? input)
    {
        var act = () => new UserName(input!);

        act.Should().Throw<ArgumentException>()
            .WithMessage("Username is required.");
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("a")]
    public void Constructor_WhenTooShort_ThrowsArgumentException(string input)
    {
        var act = () => new UserName(input);

        act.Should().Throw<ArgumentException>()
            .WithMessage("Username must be 3–50 characters.");
    }

    [Fact]
    public void Constructor_WhenTooLong_ThrowsArgumentException()
    {
        var input = new string('a', 51);

        var act = () => new UserName(input);

        act.Should().Throw<ArgumentException>()
            .WithMessage("Username must be 3–50 characters.");
    }
}
