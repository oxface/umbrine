using Umbrine.Projects.Contracts;

namespace Umbrine.Projects;

internal static class ProjectLabels
{
    internal static string Require(string? label, string errorCode)
    {
        var value = label?.Trim();
        if (value is null or { Length: 0 or > 200 })
            throw new ProjectValidationException(errorCode);

        return value;
    }
}
