using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Directory;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel;

public static class PersonnelRegistration
{
    public static IServiceCollection AddPersonnelModule(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddSingleton(new BusinessPermissionDefinition(PersonnelPermissions.View));
        services.AddSingleton(new BusinessPermissionDefinition(PersonnelPermissions.Manage));
        services.AddSingleton(new BusinessPermissionDefinition(PersonnelPermissions.LinkAccounts));
        services.AddSingleton(new BusinessPermissionDefinition(PersonnelPermissions.AssignHr));
        services.AddDbContext<PersonnelDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                postgres => postgres.MigrationsHistoryTable("__migrations", "personnel")
            )
        );
        services.AddScoped<IPeople, People>();
        services.AddScoped<IPersonnelDirectory, PersonnelDirectory>();
        return services;
    }
}
