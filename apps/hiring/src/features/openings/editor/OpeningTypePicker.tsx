import { ListPlusIcon, CheckIcon } from 'lucide-react';
import { useOpeningTypePicker } from './useOpeningTypePicker';
import { useRevisionLabel } from '@/shared/revisions/useRevisionLabel';
import { useTranslation } from '@umbrine/i18n';
import {
  Combobox,
  ComboboxInput,
  ComboboxContent,
  ComboboxList,
  ComboboxItem,
  ComboboxEmpty,
} from '@umbrine/ui/components/combobox';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import type { components } from '@umbrine/api-client/schema';
type Summary = components['schemas']['OpeningTypeSummary'];
export function OpeningTypePicker({
  organizationSlug,
  onSelect,
  disabled,
}: {
  organizationSlug: string;
  disabled: boolean;
  onSelect: (value: { slug: string; revision: number }) => void;
}) {
  const { t } = useTranslation('hiring');
  const revisionLabel = useRevisionLabel();
  const {
    input,
    setInput,
    candidate,
    setCandidate,
    setRevisionNumber,
    selectedRevision,
    typesQuery,
    typeDetailsQuery,
    revisionPreviewQuery,
    revisions,
  } = useOpeningTypePicker(organizationSlug, disabled);
  return (
    <div className="grid gap-4 rounded-lg border border-border p-4">
      <Combobox
        items={typesQuery.data?.pages.flatMap((page) => page.items) ?? []}
        value={candidate}
        inputValue={input}
        filter={null}
        itemToStringValue={(item) => item.slug}
        isItemEqualToValue={(a, b) => a.slug === b.slug}
        itemToStringLabel={(item) => item.name || t(($) => $['types.untitled'])}
        onValueChange={(item) => {
          setCandidate(item);
          setInput(item?.name ?? '');
          setRevisionNumber('');
        }}
        onInputValueChange={(value, details) => {
          if (details.reason === 'input-change') {
            setInput(value);
            setCandidate(null);
            setRevisionNumber('');
          }
        }}
        disabled={disabled}
      >
        <ComboboxInput
          aria-label={t(($) => $['openings.pickType'])}
          placeholder={t(($) => $['openings.pickType'])}
        />
        <ComboboxContent>
          <ComboboxList>
            {(item: Summary) => (
              <ComboboxItem key={item.slug} value={item}>
                {item.name || t(($) => $['types.untitled'])}
              </ComboboxItem>
            )}
          </ComboboxList>
          {!typesQuery.error && (
            <ComboboxEmpty>
              {typesQuery.isFetching ? t(($) => $['types.loading']) : t(($) => $['types.empty'])}
            </ComboboxEmpty>
          )}
          {typesQuery.hasNextPage && (
            <Button
              variant="outline"
              size="sm"
              className="m-1"
              disabled={typesQuery.isFetching}
              onClick={() => void typesQuery.fetchNextPage()}
            >
              <ListPlusIcon aria-hidden="true" />
              {t(($) => $['openings.moreTypes'])}
            </Button>
          )}
          <ErrorMessage error={typesQuery.error} />
        </ComboboxContent>
      </Combobox>
      {candidate && (
        <>
          <FieldSelect
            label={t(($) => $['openings.typeRevision'])}
            value={selectedRevision}
            disabled={disabled || typeDetailsQuery.isPending}
            onChange={setRevisionNumber}
            options={revisions.map((revision) => ({
              value: String(revision.number),
              label: revisionLabel(
                revision.number,
                String(typeDetailsQuery.data?.draft?.number) === String(revision.number),
                String(typeDetailsQuery.data?.draft?.number) === String(revision.number)
                  ? typeDetailsQuery.data?.draftUpdatedAt
                  : typeDetailsQuery.data?.publishedRevisions.find(
                      (item) => String(item.number) === String(revision.number),
                    )?.publishedAt,
              ),
            }))}
          />
          <p className="m-0 text-xs text-muted-foreground">{t(($) => $['openings.typeHelp'])}</p>
          {revisionPreviewQuery.data && (
            <ul className="m-0 grid gap-2 pl-4 text-sm">
              {revisionPreviewQuery.data.criteria.map((item) => (
                <li key={item.criterionSlug}>
                  {item.content.name || t(($) => $['untitled'])} ·{' '}
                  {t(($) => $['revision'], { number: item.revision })} ·{' '}
                  {t(($) => $[item.isPublished ? 'published' : 'draft'])}
                </li>
              ))}
            </ul>
          )}
          <Button
            disabled={disabled || !selectedRevision || !revisionPreviewQuery.data}
            onClick={() => {
              onSelect({ slug: candidate.slug, revision: Number(selectedRevision) });
              setCandidate(null);
              setInput('');
            }}
          >
            <CheckIcon aria-hidden="true" />
            {t(($) => $['openings.useType'])}
          </Button>
        </>
      )}
      <ErrorMessage
        error={typesQuery.error ?? typeDetailsQuery.error ?? revisionPreviewQuery.error}
      />
    </div>
  );
}
