using eSign.Application.Common.Configuration;

namespace eSign.Infrastructure.Configuration
{
    public sealed class AdminSeedConfig : IAdminSeedConfig
    {
        public string UserName { get; init; } = default!;
        public string Email { get; init; } = default!;
        public string Password { get; init; } = default!;
        public string? FullName { get; init; }
    }
}
