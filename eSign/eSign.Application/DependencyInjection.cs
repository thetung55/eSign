using System.Reflection;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using eSign.Application.Pipeline;
using eSign.Application.UseCases.SeedData;

namespace eSign.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<SeedDataHandler>();
        // Register all IRequestHandler<,> implementations in this assembly automatically.
        // No more manual handler registrations — MediatR scans the assembly.
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());

            // Pipeline behaviors (executed in registration order for each request):
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        });

        return services;
    }
}
