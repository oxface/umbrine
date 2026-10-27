using Umbrine.Access.Contracts;

namespace Umbrine.Access;

// Composed from module definitions, not persisted grants or identity-provider claims.
internal sealed class BusinessPermissionCatalog
{
    public BusinessPermissionDefinition[] Definitions { get; set; } = [];
}
