using Infrastructure.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Missing connection string");

            var imirsConnectionString = configuration.GetConnectionString("ImirsReadConnection")
                ?? throw new InvalidOperationException("Missing IMIRS read connection string");

            // Registering them exactly where the assembly context can resolve them natively
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            services.AddDbContext<ImirsDbContext>(options =>
                options.UseSqlServer(imirsConnectionString));

            return services;
        }
    }
}
