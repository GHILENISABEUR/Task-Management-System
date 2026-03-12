using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using TaskManager.Application.Mappings;
using TaskManager.Application.Validators;
using TaskManager.Domain.Interfaces;
using TaskManager.Infrastructure.Persistence;
using TaskManager.Infrastructure.Repositories;
using TaskManager.Infrastructure.Services;
using FluentValidation;
using MediatR;

namespace TaskManager.API.Extensions;

/// <summary>
/// Extension methods for service registration in the DI container
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds application services to the DI container
    /// </summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Add DbContext
        services.AddDbContext<TaskManagerDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            options.UseSqlServer(connectionString, b => b.MigrationsAssembly("TaskManager.Infrastructure"));
        });

        // Add repositories and unit of work
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Add AutoMapper
        services.AddAutoMapper(typeof(MappingProfile));

        // Add FluentValidation
        services.AddValidatorsFromAssemblyContaining(typeof(RegisterUserValidator));

        // Add MediatR
        services.AddMediatR(typeof(CreateTaskValidator).Assembly);

        // Add Authentication Service
        var jwtSettings = configuration.GetSection("JwtSettings");
        var jwtSecret = jwtSettings.GetValue<string>("Secret") ?? throw new InvalidOperationException("JWT Secret is not configured");
        var jwtIssuer = jwtSettings.GetValue<string>("Issuer") ?? "TaskManager";
        var jwtAudience = jwtSettings.GetValue<string>("Audience") ?? "TaskManagerAPI";
        var jwtExpirationMinutes = jwtSettings.GetValue<int>("ExpirationMinutes") ?? 60;

        services.AddScoped<IAuthenticationService>(_ => 
            new AuthenticationService(jwtSecret, jwtIssuer, jwtAudience, jwtExpirationMinutes));

        // Add current user context
        services.AddScoped<ICurrentUserContext, CurrentUserContext>();
        services.AddHttpContextAccessor();

        return services;
    }

    /// <summary>
    /// Adds JWT authentication to the service collection
    /// </summary>
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection("JwtSettings");
        var key = Encoding.ASCII.GetBytes(jwtSettings.GetValue<string>("Secret") ?? throw new InvalidOperationException("JWT Secret is not configured"));

        services.AddAuthentication(x =>
        {
            x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(x =>
        {
            x.RequireHttpsMetadata = false;
            x.SaveToken = true;
            x.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.GetValue<string>("Issuer") ?? "TaskManager",
                ValidateAudience = true,
                ValidAudience = jwtSettings.GetValue<string>("Audience") ?? "TaskManagerAPI",
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
        });

        services.AddAuthorizationBuilder()
            .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"))
            .AddPolicy("ManagerOrAdmin", policy => policy.RequireRole("Manager", "Admin"));

        return services;
    }

    /// <summary>
    /// Adds Swagger/OpenAPI documentation with JWT support
    /// </summary>
    public static IServiceCollection AddSwaggerWithJwt(this IServiceCollection services)
    {
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Task Manager API",
                Version = "v1",
                Description = "A clean architecture-based Task Management System API",
                Contact = new OpenApiContact
                {
                    Name = "Task Manager API"
                }
            });

            // Add JWT Bearer authentication to Swagger
            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                In = ParameterLocation.Header,
                Description = "Please enter a valid token",
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                BearerFormat = "JWT",
                Scheme = "Bearer"
            });

            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    new string[] { }
                }
            });

            // Include XML comments if available
            var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                c.IncludeXmlComments(xmlPath);
            }
        });

        return services;
    }
}
