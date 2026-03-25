using HelsiTask.Api.CurrentUser;
using HelsiTask.Core.Context;
using HelsiTask.Core.Repositories;
using HelsiTask.Core.Services;

namespace HelsiTask.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCurrentUser(this IServiceCollection services)
    {
        services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();
        return services;
    }

    public static IServiceCollection AddMongo(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection("MongoDb").Get<MongoDbSettings>()
            ?? throw new InvalidOperationException("MongoDb configuration section is missing.");

        services.AddSingleton(settings);
        services.AddSingleton<MongoDbContext>();

        return services;
    }

    public static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<ITaskListRepository, MongoTaskListRepository>();
        services.AddScoped<ITaskListShareRepository, MongoTaskListShareRepository>();
        return services;
    }

    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<ITaskListService, TaskListService>();
        return services;
    }
}
