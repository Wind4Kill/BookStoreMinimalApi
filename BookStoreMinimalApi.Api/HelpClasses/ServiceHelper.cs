using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace BookStoreMinimalApi.Api.HelpClasses
{
    public static class ServiceHelper
    {
        public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
        {

            services.AddExceptionHandler<CustomExceptionHandler>();
            services.AddValidatorsFromAssembly(typeof(Program).Assembly, includeInternalTypes: true);
            services.AddProblemDetails();
            services.AddHttpContextAccessor();
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:SecretKey"]!)),
                    ClockSkew = TimeSpan.Zero
                };
            });
            services.AddAuthorization(policy =>
            {
                policy.AddPolicy("IsAdmin", opts => opts.RequireClaim("Role", ["Admin"]).RequireClaim("nickname", ["Admin"]));
            });
            if (environment.IsProduction())
            {
                services.AddStackExchangeRedisOutputCache((options) =>
                {
                    options.Configuration = configuration.GetConnectionString("UpstashRedisConnection");
                    options.InstanceName = "bookstore-api-cache";

                });
            }

            services.AddOutputCache();
            services.AddAutoMapper(cfg =>
            {
                cfg.AddMaps(Assembly.Load("BookStoreMinimalApi.Application"));
            });

            if (environment.IsDevelopment() || environment.IsProduction())
            {
                services.AddEndpointsApiExplorer();
                services.AddSwaggerGen();
            }
            return services;
        }
    }
}