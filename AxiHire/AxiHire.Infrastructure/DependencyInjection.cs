using AxiHire.Application.Interfaces;
using AxiHire.Infrastructure.Data;
using AxiHire.Infrastructure.Services;
using AxiForge.Infrastructure.Data;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AxiHire.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAxiHireInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        Console.WriteLine("Entering -> AxiHire.Infrastructure -> DependencyInjection.cs -> AddAxiHireInfrastructure");
        try
        {
            services.AddDbContext<AxiHireDbContext>(options =>
                options.UseNpgsql(configuration.GetConnectionString("AxiHireDb")));

            var axiPlusConnectionString = configuration.GetConnectionString("DefaultConnection") ??
                configuration.GetConnectionString("AxiPlusDb");
            if (!string.IsNullOrWhiteSpace(axiPlusConnectionString))
            {
                services.AddDbContext<AppDbContext>(options =>
                    options.UseNpgsql(axiPlusConnectionString));
            }

            var axiForgeConnectionString = configuration.GetConnectionString("AxiForgeDb");
            if (!string.IsNullOrWhiteSpace(axiForgeConnectionString))
            {
                services.AddDbContext<AxiForgeDbContext>(options =>
                    options.UseNpgsql(axiForgeConnectionString));
            }

            services.AddScoped<ICandidateVerificationService, CandidateVerificationService>();
            services.AddScoped<IAxiPassportService, AxiPassportService>();
            services.AddScoped<IAxiPassportAnalyticsService, AxiPassportAnalyticsService>();

            return services;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception -> AxiHire.Infrastructure -> DependencyInjection.cs -> AddAxiHireInfrastructure -> {ex.Message}");
            throw;
        }
        finally
        {
            Console.WriteLine("Exiting -> AxiHire.Infrastructure -> DependencyInjection.cs -> AddAxiHireInfrastructure");
        }
    }
}
