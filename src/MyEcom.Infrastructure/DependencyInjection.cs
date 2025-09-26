using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyEcom.Application.Interfaces;
using MyEcom.Infrastructure.Services;

namespace MyEcom.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            // Example: register ProductService
            services.AddScoped<IProductService, ProductService>();

            // Example: register UserService
            services.AddScoped<IAuthService, AuthService>();


            services.AddScoped<IJwtService, JwtService>();

            return services;
        }
    }
}
