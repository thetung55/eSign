using FluentAssertions;
using ProjectCore.Domain.ValueObjects.User;

namespace ProjectCore.Domain.UnitTests.ValueObjects.User;

public class EmailTests
{
    [Theory]
    [InlineData("user@example.com", "user@example.com")]
    [InlineData("  User@Example.COM  ", "user@example.com")]
    public void Constructor_WithValidEmail_NormalizesAndStoresValue(string input, string expected)
    {
        var email = new Email(input);

        email.Value.Should().Be(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Constructor_WithEmptyValue_ThrowsArgumentException(string? input)
    {
        var act = () => new Email(input!);

        act.Should().Throw<ArgumentException>()
            .WithMessage("Email is required.");
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("missing-at-sign.com")]
    [InlineData("@no-local-part.com")]
    public void Constructor_WithInvalidFormat_ThrowsArgumentException(string input)
    {
        var act = () => new Email(input);

        act.Should().Throw<ArgumentException>()
            .WithMessage("Invalid email format.");
    }

    [Theory]
    [InlineData("user@example.com", true)]
    [InlineData("invalid", false)]
    public void IsValid_ReturnsExpectedResult(string input, bool expected)
    {
        Email.IsValid(input).Should().Be(expected);
    }
}
