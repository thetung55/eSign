using ProjectCore.Domain.ValueObjects.User;

namespace ProjectCore.Domain.Entities;

public class User : DomainEntity<Guid>
{
    public UserName UserName { get; private set; }
    public Email Email { get; private set; }
    public string PasswordHash { get; private set; }
    public bool IsSystemAdmin { get; private set; }

    public void MarkAsSystemAdmin() => IsSystemAdmin = true;

    public FullName? FullName { get; private set; }
    public PhoneNumber? PhoneNumber { get; private set; }
    public Gender? Gender { get; private set; } 
    public DateOnly? DateOfBirth { get; private set; }
    public string? Address { get; private set; }
    public Avatar? Avatar { get; private set; }

    protected User() { } 

    public User(
        Guid id,
        UserName userName,
        Email email,
        string passwordHash,
        Guid createdBy)
        : base(id, createdBy)
    {
        UserName = userName ?? throw new ArgumentNullException(nameof(userName));
        Email = email ?? throw new ArgumentNullException(nameof(email));
        PasswordHash = passwordHash ?? throw new ArgumentNullException(nameof(passwordHash));
    }

    // ===== Behavior =====
    /// <summary>
    /// Chỉnh sửa thông tin cá nhân người dùng
    /// </summary>
    /// <param name="fullName"></param>
    /// <param name="phoneNumber"></param>
    /// <param name="gender"></param>
    /// <param name="dateOfBirth"></param>
    /// <param name="address"></param>
    /// <param name="avatar"></param>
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
}
