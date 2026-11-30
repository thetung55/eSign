using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using ProjectCore.Application.Common.Security;
using ProjectCore.Application.Interfaces;
using ProjectCore.Application.UseCases.Users.Commands.CreateUser;
using ProjectCore.Domain.Entities;
using ProjectCore.Domain.Exceptions;
using ProjectCore.Domain.Interfaces.UserRepository;
using ProjectCore.Domain.ValueObjects.User;

namespace ProjectCore.Application.UnitTests.UseCases.Users.Commands.CreateUser;

public class CreateUserHandlerTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<ILogger<CreateUserHandler>> _logger = new();
    private readonly CreateUserHandler _sut;

    public CreateUserHandlerTests()
    {
        _passwordHasher
            .Setup(x => x.Hash(It.IsAny<string>()))
            .Returns("hashed-password");

        _sut = new CreateUserHandler(
            _userRepository.Object,
            _unitOfWork.Object,
            _passwordHasher.Object,
            _logger.Object);
    }

    [Fact]
    public async Task Handle_WhenEmailAlreadyExists_ThrowsUserEmailAlreadyExistsException()
    {
        var command = new CreateUserCommand
        {
            UserName = "newuser",
            Email = "exists@example.com",
            Password = "Password@123",
            CreatedBy = Guid.NewGuid()
        };

        _userRepository
            .Setup(x => x.ExistsByEmailAsync(It.IsAny<Email>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var act = () => _sut.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<UserEmailAlreadyExistsException>()
            .WithMessage("*exists@example.com*");

        _userRepository.Verify(
            x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenUserNameAlreadyExists_ThrowsUserNameAlreadyExistsException()
    {
        var command = new CreateUserCommand
        {
            UserName = "existing",
            Email = "new@example.com",
            Password = "Password@123",
            CreatedBy = Guid.NewGuid()
        };

        _userRepository
            .Setup(x => x.ExistsByEmailAsync(It.IsAny<Email>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _userRepository
            .Setup(x => x.ExistsByUserNameAsync(It.IsAny<UserName>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var act = () => _sut.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<UserNameAlreadyExistsException>()
            .WithMessage("*existing*");

        _userRepository.Verify(
            x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_WhenValid_CreatesUserAndReturnsId()
    {
        var createdBy = Guid.NewGuid();
        var command = new CreateUserCommand
        {
            UserName = "newuser",
            Email = "new@example.com",
            Password = "Password@123",
            CreatedBy = createdBy
        };

        User? capturedUser = null;

        _userRepository
            .Setup(x => x.ExistsByEmailAsync(It.IsAny<Email>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _userRepository
            .Setup(x => x.ExistsByUserNameAsync(It.IsAny<UserName>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _userRepository
            .Setup(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, _) => capturedUser = user)
            .Returns(Task.CompletedTask);

        var result = await _sut.Handle(command, CancellationToken.None);

        result.Should().NotBeEmpty();
        capturedUser.Should().NotBeNull();
        capturedUser!.Id.Should().Be(result);
        capturedUser.UserName.Value.Should().Be("newuser");
        capturedUser.Email.Value.Should().Be("new@example.com");

        _passwordHasher.Verify(x => x.Hash(command.Password), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
