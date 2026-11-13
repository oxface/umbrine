import { CheckIcon } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { candidatesApi } from './api';

type Identity = { email: string; externalSystem: string; externalReference: string };
export function CandidateIdentityMatches({
  organizationSlug,
  identity,
  excludeSlug,
  onReuse,
  disabled,
}: {
  organizationSlug: string;
  identity: Identity;
  excludeSlug?: string;
  onReuse?: (slug: string) => void;
  disabled?: boolean;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const { email, externalSystem, externalReference } = identity;
  const [search, setSearch] = useState({ email, externalSystem, externalReference });
  useEffect(() => {
    const timeout = window.setTimeout(
      () => setSearch({ email, externalSystem, externalReference }),
      500,
    );
    return () => window.clearTimeout(timeout);
  }, [email, externalSystem, externalReference]);
  const query = useQuery({
    queryKey: ['candidate-matches', account.user.id, organizationSlug, search],
    queryFn: () => candidatesApi.matches(organizationSlug, search),
    enabled:
      !!search.email.trim() || !!(search.externalSystem.trim() && search.externalReference.trim()),
    meta: { errorDisplay: 'inline' },
  });
  const identityPending =
    search.email !== email ||
    search.externalSystem !== externalSystem ||
    search.externalReference !== externalReference;
  const matches = identityPending
    ? []
    : (query.data?.filter((match) => match.candidate.slug !== excludeSlug) ?? []);
  return (
    <>
      <ErrorMessage error={query.error} />
      {matches.length > 0 && (
        <section
          className="grid gap-3 rounded-lg border border-border p-3"
          aria-label={t(($) => $['candidate.matches'])}
        >
          <h3 className="m-0 text-sm font-semibold">{t(($) => $['candidate.matches'])}</h3>
          <p className="m-0 text-xs text-muted-foreground">
            {t(($) => $['candidate.matchesHelp'])}
          </p>
          {matches.map((match) => (
            <div
              key={match.candidate.slug}
              className="flex flex-wrap items-center justify-between gap-2"
            >
              <div className="grid min-w-0 gap-1">
                <span className="wrap-break-word">
                  {match.candidate.name} · {match.candidate.email}
                </span>
                <span className="flex flex-wrap gap-2">
                  {match.emailMatches && (
                    <Badge variant="secondary">{t(($) => $['candidate.emailMatch'])}</Badge>
                  )}
                  {match.externalIdentityMatches && (
                    <Badge variant="secondary">{t(($) => $['candidate.externalMatch'])}</Badge>
                  )}
                  {match.candidate.isArchived && <Badge>{t(($) => $['record.archived'])}</Badge>}
                </span>
              </div>
              {onReuse ? (
                <Button
                  type="button"
                  variant="outline"
                  disabled={disabled || match.candidate.isArchived}
                  onClick={() => onReuse(match.candidate.slug)}
                >
                  <CheckIcon aria-hidden="true" />
                  {t(($) => $['candidate.useExisting'])}
                </Button>
              ) : (
                <Link
                  className={buttonVariants({ variant: 'outline' })}
                  to="/organizations/$organizationSlug/candidates/$candidateSlug"
                  params={{ organizationSlug, candidateSlug: match.candidate.slug }}
                >
                  {t(($) => $['candidate.openProfile'])}
                </Link>
              )}
            </div>
          ))}
        </section>
      )}
    </>
  );
}
