import { ApiError } from '@umbrine/api-client';
import { useTranslation } from '@umbrine/i18n';

type OwnershipReference = { id: string; kind: 'customer-account' | 'project'; name: string };

function isOwnershipReference(value: unknown): value is OwnershipReference {
  return (
    value !== null &&
    typeof value === 'object' &&
    'id' in value &&
    typeof value.id === 'string' &&
    'name' in value &&
    typeof value.name === 'string' &&
    'kind' in value &&
    (value.kind === 'customer-account' || value.kind === 'project')
  );
}

export function OwnershipRetirementReferences({ error }: { error: Error | null }) {
  const { t } = useTranslation('organization');
  if (!(error instanceof ApiError) || error.code !== 'organization.structure.has-project-ownership')
    return null;

  const { problem } = error;
  if (
    !problem ||
    typeof problem !== 'object' ||
    !('ownershipReferences' in problem) ||
    !Array.isArray(problem.ownershipReferences)
  )
    return null;

  const references = problem.ownershipReferences.filter(isOwnershipReference);
  if (!references.length) return null;

  return (
    <div className="space-y-2 text-sm">
      <ul className="m-0 max-h-36 list-disc space-y-1 overflow-auto pl-5">
        {references.map(({ id, kind, name }) => (
          <li key={`${kind}/${id}`} className="wrap-break-word">
            {kind === 'customer-account'
              ? t(($) => $['structure.ownershipCustomerAccount'], { name })
              : t(($) => $['structure.ownershipProject'], { name })}
          </li>
        ))}
      </ul>
      {'hasMoreOwnershipReferences' in problem && problem.hasMoreOwnershipReferences === true && (
        <p className="m-0 text-muted-foreground">
          {t(($) => $['structure.moreOwnershipReferences'])}
        </p>
      )}
    </div>
  );
}
