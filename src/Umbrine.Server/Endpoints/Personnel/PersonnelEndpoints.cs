using Umbrine.Personnel;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class PersonnelEndpoints
{
    internal static IServiceCollection AddPersonnelHttp(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddExceptionHandler<PersonnelExceptionHandler>();
        return services.AddPersonnelModule(connectionString);
    }

    internal static void Map(RouteGroupBuilder organization)
    {
        var people = organization
            .MapGroup("/personnel/people")
            .WithTags("Personnel")
            .ProducesProblem(404);
        var writes = people.MapGroup("").AddEndpointFilter<ValidateAntiforgery>();
        PersonAccountEndpoints.Map(people, writes);
        ResponsibleHrEndpoints.Map(people, writes);
        PersonJobProfileEndpoints.Map(people, writes);
        PersonAffiliationEndpoints.Map(people, writes);
        PersonEmploymentEndpoints.Map(people, writes);
        PersonReportingLineEndpoints.Map(organization, people, writes);
        PersonReadEndpoints.Map(people);
        PersonWriteEndpoints.Map(writes);
        PeopleExportEndpoints.Map(writes);
        HireIntakeEndpoints.Map(organization);
        BaselineImportEndpoints.MapPeople(writes);
        BaselineImportEndpoints.MapEmployment(writes);
        BaselineImportEndpoints.MapAffiliations(writes);
        BaselineImportEndpoints.MapManagers(writes);
        ProbationEndpoints.Map(organization);
        OnboardingEndpoints.Map(organization, people, writes);
        OffboardingEndpoints.Map(organization, people, writes);
        AbsenceEndpoints.Map(organization, people, writes);
    }
}
