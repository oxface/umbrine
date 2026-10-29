import { useParams } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { ArrowUpIcon, ArrowDownIcon, PlusIcon, Trash2Icon, SaveIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useCriterionDefaultsEditor } from '../hooks/useCriterionDefaultsEditor';
import { api, type ScaleDefaults } from '../api';
import { useHiringPermissions } from '../hooks/useHiringPermissions';

export function CriterionDefaultsView() {
  const { organizationSlug } = useParams({
    from: '/organizations/$organizationSlug/settings/criteria',
  });
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const permissions = useHiringPermissions(organizationSlug);
  const query = useQuery({
    queryKey: ['criterion-defaults', account.user.id, organizationSlug],
    queryFn: () => api.defaults(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid gap-6">
      <header className="grid gap-3">
        <h1 className="m-0">{t(($) => $['defaults.title'])}</h1>
        <p className="m-0 max-w-3xl">{t(($) => $['defaults.description'])}</p>
      </header>
      <QueryContent state={query} loading={t(($) => $['defaults.loading'])}>
        {(value) => (
          <DefaultsEditor
            key={`${organizationSlug}:${value.version}`}
            initial={value}
            organizationSlug={organizationSlug}
            editable={permissions.canMaintain}
          />
        )}
      </QueryContent>
    </div>
  );
}

function DefaultsEditor({
  initial,
  organizationSlug,
  editable,
}: {
  initial: ScaleDefaults;
  organizationSlug: string;
  editable: boolean;
}) {
  const { t } = useTranslation('hiring');
  const { levels, setLevels, dirty, save, move } = useCriterionDefaultsEditor(
    organizationSlug,
    initial,
  );
  return (
    <Card>
      <CardContent className="grid gap-6">
        <ErrorMessage error={save.error} />
        {!editable && <p>{t(($) => $['defaults.readOnly'])}</p>}
        <fieldset
          disabled={!editable || save.isPending}
          className="m-0 grid min-w-0 gap-5 border-0 p-0"
        >
          {levels.map((level, index) => (
            <div
              key={level.key}
              className="flex min-w-0 flex-wrap items-end gap-2 rounded-lg border border-border p-4"
            >
              <TextField
                className="min-w-0 flex-1 basis-40"
                label={t(($) => $['defaults.level'], { number: index + 1 })}
                value={level.label}
                maxLength={100}
                onChange={(label) =>
                  setLevels((previous) =>
                    previous.map((item, position) =>
                      position === index ? { ...item, label } : item,
                    ),
                  )
                }
              />
              <Button
                variant="ghost"
                size="icon"
                aria-label={t(($) => $['defaults.up'], { number: index + 1 })}
                disabled={index === 0}
                onClick={() => move(index, -1)}
              >
                <ArrowUpIcon aria-hidden="true" />
              </Button>
              <Button
                variant="ghost"
                size="icon"
                aria-label={t(($) => $['defaults.down'], { number: index + 1 })}
                disabled={index === levels.length - 1}
                onClick={() => move(index, 1)}
              >
                <ArrowDownIcon aria-hidden="true" />
              </Button>
              <Button
                variant="ghost"
                size="icon"
                aria-label={t(($) => $['defaults.remove'], { number: index + 1 })}
                disabled={levels.length <= 2}
                onClick={() =>
                  setLevels((previous) => previous.filter((_, position) => position !== index))
                }
              >
                <Trash2Icon aria-hidden="true" />
              </Button>
            </div>
          ))}
          <div className="flex flex-wrap gap-3">
            <Button
              variant="outline"
              disabled={levels.length >= 10}
              onClick={() =>
                setLevels((previous) => [
                  ...previous,
                  {
                    key: `level-${crypto.randomUUID().slice(0, 8)}`,
                    label: t(($) => $['newLevelLabel']),
                  },
                ])
              }
            >
              <PlusIcon aria-hidden="true" />
              {t(($) => $['defaults.add'])}
            </Button>
            <Button
              disabled={!dirty || levels.some((level) => !level.label.trim())}
              onClick={() => save.mutate()}
            >
              <SaveIcon aria-hidden="true" />
              {t(($) => $['defaults.save'])}
            </Button>
          </div>
        </fieldset>
      </CardContent>
    </Card>
  );
}
