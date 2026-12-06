using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using eSign.Application.Common.Configuration;
using eSign.Application.Common.Security;
using eSign.Application.Interfaces;
using eSign.Domain.Interfaces.PermissionRepository;
using eSign.Domain.Interfaces.UserRepository;
using eSign.Infrastructure.Configuration;
using eSign.Infrastructure.Persistence;
using eSign.Infrastructure.Repositories;
using eSign.Infrastructure.Security;

namespace eSign.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection"),
                    b => b.MigrationsAssembly("eSign.Infrastructure")
                    ));

            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<TenantDatabaseRouter>();
            services.AddScoped<IPermissionRepository, PermissionRepository>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();
            // Đăng ký configuration từ appsettings/.env
            // Đọc từ environment variables (ưu tiên) hoặc appsettings
            services.AddSingleton<IAdminSeedConfig>(sp =>
            {
                var config = new AdminSeedConfig
                {
                    UserName = Environment.GetEnvironmentVariable("ADMIN_USERNAME") 
                        ?? configuration["AdminSeed:UserName"] 
                        ?? throw new InvalidOperationException("AdminSeed:UserName is required"),
                    Email = Environment.GetEnvironmentVariable("ADMIN_EMAIL") 
                        ?? configuration["AdminSeed:Email"] 
                        ?? throw new InvalidOperationException("AdminSeed:Email is required"),
                    Password = Environment.GetEnvironmentVariable("ADMIN_PASSWORD") 
                        ?? configuration["AdminSeed:Password"] 
                        ?? throw new InvalidOperationException("AdminSeed:Password is required"),
                    FullName = Environment.GetEnvironmentVariable("ADMIN_FULLNAME") 
                        ?? configuration["AdminSeed:FullName"]
                };
                return config;
            });

            return services;
        }
    }
}
