import { useTranslation } from '@umbrine/i18n';
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger,
} from '@umbrine/ui/components/alert-dialog';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useCloseCustomerAccount } from './useProjectLifecycle';

export function CustomerAccountClosure({
  organizationSlug,
  accountId,
  closedAt,
  canManage,
  activeProjects,
}: {
  organizationSlug: string;
  accountId: string;
  closedAt?: string | null;
  canManage: boolean;
  activeProjects: number;
}) {
  const { t } = useTranslation('projects');
  const closeAccount = useCloseCustomerAccount(organizationSlug, accountId);

  return (
    <section
      aria-label={t(($) => $.customerAccountStatus)}
      className="grid gap-3 rounded-lg border border-border bg-card p-4"
    >
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex flex-wrap items-center gap-2">
          <span className="text-sm font-medium">{t(($) => $.customerAccountStatus)}</span>
          <Badge variant="secondary">
            {t(($) => $.lifecycleStatus[closedAt ? 'Closed' : 'Active'])}
          </Badge>
        </div>
        {canManage && !closedAt && (
          <AlertDialog
            onOpenChange={(open, event) => {
              if (!open && closeAccount.isPending) event.cancel();
              if (open) closeAccount.reset();
            }}
          >
            <AlertDialogTrigger
              render={<Button variant="outline" size="sm" disabled={activeProjects > 0} />}
            >
              {t(($) => $.closeCustomerAccount)}
            </AlertDialogTrigger>
            <AlertDialogContent>
              <AlertDialogHeader>
                <AlertDialogTitle>{t(($) => $.closeCustomerAccount)}</AlertDialogTitle>
                <AlertDialogDescription>
                  {t(($) => $.closeCustomerAccountDescription)}
                </AlertDialogDescription>
              </AlertDialogHeader>
              <ErrorMessage error={closeAccount.error} />
              <AlertDialogFooter>
                <AlertDialogCancel disabled={closeAccount.isPending}>
                  {t(($) => $.cancel)}
                </AlertDialogCancel>
                <AlertDialogAction
                  variant="destructive"
                  disabled={closeAccount.isPending}
                  onClick={() => closeAccount.mutate()}
                >
                  {t(($) => $.confirmCustomerAccountClosure)}
                </AlertDialogAction>
              </AlertDialogFooter>
            </AlertDialogContent>
          </AlertDialog>
        )}
      </div>
      {canManage && !closedAt && activeProjects > 0 && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $.activeProjectsPreventClosure, { count: activeProjects })}
        </p>
      )}
    </section>
  );
}
