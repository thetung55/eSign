using ProjectCore.Domain.Abstractions;
using ProjectCore.Domain.Exceptions;
using ProjectCore.Domain.ValueObjects.User;

namespace ProjectCore.Domain.Entities;

public class User : DomainEntity<Guid>, ITenantScoped
{
    public Guid TenantId { get; private set; }
    public UserName UserName { get; private set; }
    public Email Email { get; private set; }
    public string PasswordHash { get; private set; }

    public FullName? FullName { get; private set; }
    public PhoneNumber? PhoneNumber { get; private set; }
    public Gender? Gender { get; private set; } 
    public DateOnly? DateOfBirth { get; private set; }
    public string? Address { get; private set; }
    public Avatar? Avatar { get; private set; }

    private readonly List<UserRole> _userRoles = new();
    public IReadOnlyCollection<UserRole> UserRoles => _userRoles.AsReadOnly();

    protected User() { } 

    public User(
        Guid id,
        Guid tenantId,
        UserName userName,
        Email email,
        string passwordHash,
        Guid createdBy)
        : base(id, createdBy)
    {
        TenantId = tenantId;
        UserName = userName ?? throw new ArgumentNullException(nameof(userName));
        Email = email ?? throw new ArgumentNullException(nameof(email));
        PasswordHash = passwordHash ?? throw new ArgumentNullException(nameof(passwordHash));
    }

    internal User(Guid id, UserName userName, Email email, string passwordHash, Guid createdBy)
        : this(id, default, userName, email, passwordHash, createdBy)
    {
    }

    // ===== Behavior =====
    /// <summary>
    /// Chỉnh sửa thông tin cá nhân người dùng
    /// </summary>
    public void UpdateProfile(
    FullName? fullName,
    PhoneNumber? phoneNumber,
    Gender? gender,
    DateOnly? dateOfBirth,
    string? address,
    Avatar? avatar,
    Guid updatedBy)
    {
        FullName = fullName;
        PhoneNumber = phoneNumber;
        Gender = gender;
        DateOfBirth = dateOfBirth;
        Address = address;
        Avatar = avatar;

        MarkUpdated(updatedBy);
    }

    public void AssignRole(Guid roleId, Guid assignedBy)
    {
        if (_userRoles.Any(x => x.RoleId == roleId))
            return;

        _userRoles.Add(new UserRole(Id, TenantId, roleId, assignedBy));
    }

    public void RemoveRole(Guid roleId)
    {
        var role = _userRoles.FirstOrDefault(x => x.RoleId == roleId);
        if (role == null)
        {
            throw new UserDoesNotHaveRoleException();
        }
        if (_userRoles.Count <= 1)
        {
            throw new UserMustHaveAtLeastOneRoleException();
        }
         _userRoles.Remove(role);
    }
}
