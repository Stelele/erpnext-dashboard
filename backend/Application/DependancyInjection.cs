using Application.Auth;
using Application.Caching;
using Application.PipelineBehaviours;
using Application.Users;
using Domain.Users;
using FluentValidation;
using Shared.Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Application
{
    public static class DependancyInjection
    {
        public static WebApplication MapApplication(this WebApplication app)
        {
            return app;
        }

        public static WebApplicationBuilder AddApplication(this WebApplicationBuilder builder)
        {
            builder.Services.AddMediator(cfg =>
            {
                cfg.RegisterServicesFromAssembly(typeof(CreateUserCommand).Assembly);
                cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
                cfg.AddOpenBehavior(typeof(CachePipelineBehavior<,>));
            });
            builder.Services.AddValidatorsFromAssembly(typeof(CreateUserCommand).Assembly);

            builder.Services.AddSingleton<CategoryCacheTokenStore>();
            builder.Services.AddScoped<UserContext>();
            builder.Services.AddScoped<IUserContext>(sp => sp.GetRequiredService<UserContext>());

            builder.Services.AddScoped<IPasswordResetTokenService, PasswordResetTokenService>();
            builder.Services.AddSingleton<IPasswordHasher<User>>(new PasswordHasher<User>());

            return builder;
        }
    }
}
