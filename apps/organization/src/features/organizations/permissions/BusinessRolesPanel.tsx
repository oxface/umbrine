import { PlusIcon, PencilIcon } from 'lucide-react';
import { useState } from 'react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { permissionLabel } from '@umbrine/api-client';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { Badge } from '@umbrine/ui/components/badge';
import { Card, CardHeader, CardContent, CardDescription } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import type { Role } from '../api';
import { RoleMembers } from './RoleMembers';
import { useBusinessAdministration } from './useBusinessAdministration';
import { BusinessRoleEditor } from './BusinessRoleEditor';

export function BusinessRolesPanel({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('organization');
  const locale = useLocale();
  const { query, invalidate } = useBusinessAdministration(organizationSlug);
  const [search, setSearch] = useState('');
  const [selected, setSelected] = useState('');
  const [editing, setEditing] = useState<{ role: Role | null } | null>(null);
  const data = query.error ? undefined : query.data;
  const role = data?.roles.find((x) => x.id === selected) ?? data?.roles[0];
  const visible =
    data?.roles.filter((x) =>
      x.name.toLocaleLowerCase(locale).includes(search.toLocaleLowerCase(locale)),
    ) ?? [];
  return (
    <div className="flex flex-col gap-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <p className="m-0 max-w-2xl text-sm text-muted-foreground">
          {t(($) => $['roles.description'])}
        </p>
        <Button onClick={() => setEditing({ role: null })} disabled={!data}>
          <PlusIcon aria-hidden="true" />
          {t(($) => $['roles.new'])}
        </Button>
      </div>
      <ErrorMessage error={query.error} />
      {query.isPending && <p role="status">{t(($) => $['roles.loading'])}</p>}
      {data &&
        (data.roles.length === 0 ? (
          <Card>
            <CardContent className="py-6 text-sm text-muted-foreground">
              {t(($) => $['roles.empty'])}
            </CardContent>
          </Card>
        ) : (
          <div className="grid items-start gap-5 lg:grid-cols-[minmax(14rem,1fr)_minmax(0,2fr)]">
            <div className="min-w-0 space-y-3">
              <Input
                aria-label={t(($) => $['roles.search'])}
                placeholder={t(($) => $['roles.search'])}
                value={search}
                onChange={(e) => setSearch(e.currentTarget.value)}
              />
              <div
                className="flex flex-col gap-2"
                role="group"
                aria-label={t(($) => $['roles.title'])}
              >
                {visible.map((item) => (
                  <Button
                    key={item.id}
                    variant={item.id === role?.id ? 'secondary' : 'outline'}
                    aria-pressed={item.id === role?.id}
                    className="h-auto min-h-11 justify-between gap-3 whitespace-normal py-3 text-left"
                    onClick={() => setSelected(item.id)}
                  >
                    <span className="min-w-0 wrap-break-word">{item.name}</span>
                    {!item.isActive && (
                      <Badge variant="outline">{t(($) => $['roles.inactive'])}</Badge>
                    )}
                  </Button>
                ))}
                {visible.length === 0 && (
                  <p className="text-sm text-muted-foreground">{t(($) => $['roles.noMatches'])}</p>
                )}
              </div>
            </div>
            {role && (
              <Card role="region" aria-label={t(($) => $['roles.details'])}>
                <CardHeader>
                  <div className="flex items-start justify-between gap-3">
                    <h2 className="m-0 wrap-break-word text-base font-semibold">{role.name}</h2>
                    <Button variant="outline" size="sm" onClick={() => setEditing({ role })}>
                      <PencilIcon aria-hidden="true" />
                      {t(($) => $['roles.edit'])}
                    </Button>
                  </div>
                  <CardDescription>{t(($) => $['roles.effectiveDescription'])}</CardDescription>
                </CardHeader>
                <CardContent className="flex flex-col gap-6">
                  <div className="flex flex-wrap gap-2">
                    {role.permissions.map((key) => (
                      <Badge key={key} variant="secondary" className="max-w-full whitespace-normal">
                        {permissionLabel(key, locale)}
                      </Badge>
                    ))}
                    {role.permissions.length === 0 && (
                      <p className="m-0 text-sm text-muted-foreground">
                        {t(($) => $['roles.noPermissions'])}
                      </p>
                    )}
                  </div>
                  <RoleMembers
                    key={role.id}
                    organizationSlug={organizationSlug}
                    role={role}
                    data={data}
                    invalidate={invalidate}
                  />
                </CardContent>
              </Card>
            )}
          </div>
        ))}
      {editing && data && (
        <BusinessRoleEditor
          organizationSlug={organizationSlug}
          role={editing.role}
          definitions={data.permissions}
          onClose={() => setEditing(null)}
          onSaved={async (result) => {
            setSelected(result.id);
            setEditing(null);
            await invalidate();
          }}
        />
      )}
    </div>
  );
}
