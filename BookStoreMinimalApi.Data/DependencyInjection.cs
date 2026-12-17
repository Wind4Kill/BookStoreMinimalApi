using System.Collections.Immutable;

using System.Diagnostics;
using BookStoreMinimalApi.Application.Interfaces.Repositories;
using BookStoreMinimalApi.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BookStoreMinimalApi.Application.Interfaces.Services;
using BookStoreMinimalApi.Data.Services;
using BookStoreMinimalApi.Application.Interfaces.Abstractions.Authorization;
using BookStoreMinimalApi.Application.Interfaces.Abstractions;
using BookStoreMinimalApi.Data.Persistency;
using BookStoreMinimalApi.Data.Caching;
using BookStoreMinimalApi.Domain.Entities.User;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace BookStoreMinimalApi.Data
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddData(this IServiceCollection services, string? connectionString, IWebHostEnvironment environment)
        {
            if (connectionString is null)
            {
                throw new ArgumentNullException("Connection string is not provided");
            }
            services.AddDbContext<ApplicationContext>(options =>
               {
                   options.UseNpgsql(connectionString, options => options.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null));

                   if (environment.IsDevelopment())
                   {
                       options.EnableDetailedErrors().EnableSensitiveDataLogging();
                   }
               });
            services.AddIdentityCore<User>(options =>
            {
                options.Password.RequiredLength = 8; ;
                options.Password.RequireDigit = true;
                options.User.RequireUniqueEmail = true;
            }).AddEntityFrameworkStores<ApplicationContext>();

            services.AddScoped<IBookRepository, BookRepository>();
            services.AddScoped<IReviewRepository, ReviewRepository>();
            services.AddScoped<IAuthorRepository, AuthorRepository>();
            services.AddScoped<ICategoryRepository, CategoryRepository>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<ITokenProvider, JwtTokenProvider>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddSingleton(typeof(ICacheService<>), typeof(CacheService<>));

            return services;
        }
    }
}