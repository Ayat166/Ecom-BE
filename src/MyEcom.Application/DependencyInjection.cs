using Microsoft.Extensions.DependencyInjection;

namespace MyEcom.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            // Register MediatR, FluentValidation, etc. here if needed
            return services;
        }
    }
}
