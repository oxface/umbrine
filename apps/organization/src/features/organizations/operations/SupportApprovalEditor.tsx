import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import {
  usePublishedSupportPages,
  type CustomerSupportSession,
  type useCustomerSupport,
} from './useCustomerOperations';

type State = ReturnType<typeof useCustomerSupport>;

export function SupportApprovalEditor({
  organizationSlug,
  session,
  members,
  approve,
  onClose,
  onSaved,
}: {
  organizationSlug: string;
  session: CustomerSupportSession;
  members: State['members'];
  approve: State['approve'];
  onClose: () => void;
  onSaved: () => void;
}) {
  const { t } = useTranslation('organization');
  const pages = usePublishedSupportPages(organizationSlug);
  const [effectiveUserId, setMember] = useState('');
  const [pageSlug, setPageSlug] = useState('');
  const [duration, setDuration] = useState('30');
  const canSave = Boolean(effectiveUserId && pageSlug && duration) && !approve.isPending;
  useUnsavedChanges(Boolean(effectiveUserId || pageSlug || duration !== '30') || approve.isPending);
  return (
    <RecordPanel
      title={t(($) => $['support.approve'])}
      description={t(($) => $['support.approvalDescription'])}
      busy={approve.isPending}
      onClose={onClose}
      footer={
        <Button
          disabled={!canSave}
          onClick={() =>
            approve.mutate(
              {
                sessionId: session.id,
                body: {
                  effectiveUserId,
                  pageSlug,
                  durationMinutes: Number(duration),
                  expectedVersion: session.version,
                },
              },
              { onSuccess: onSaved },
            )
          }
        >
          {t(($) => $['support.approve'])}
        </Button>
      }
    >
      <p className="m-0 text-sm">
        <strong>{session.operatorName}</strong>
      </p>
      <p className="m-0 wrap-break-word text-sm text-muted-foreground">{session.reason}</p>
      <FieldSelect
        label={t(($) => $['support.effectiveMember'])}
        labelSize="sm"
        value={effectiveUserId}
        onChange={setMember}
        loading={members.isPending}
        error={members.error}
        options={(members.data ?? []).map((member) => ({
          value: member.userId,
          label: member.name,
        }))}
        disabled={approve.isPending}
      />
      <FieldSelect
        label={t(($) => $['support.page'])}
        labelSize="sm"
        value={pageSlug}
        onChange={setPageSlug}
        loading={pages.isPending}
        error={pages.error}
        options={(pages.data ?? []).map((page) => ({ value: page.slug, label: page.title }))}
        disabled={approve.isPending}
      />
      <FieldSelect
        label={t(($) => $['support.duration'])}
        labelSize="sm"
        value={duration}
        onChange={setDuration}
        disabled={approve.isPending}
        options={['15', '30', '60'].map((value) => ({
          value,
          label: t(($) => $['support.minutes'], { count: Number(value) }),
        }))}
      />
      <ErrorMessage error={approve.error} />
    </RecordPanel>
  );
}
