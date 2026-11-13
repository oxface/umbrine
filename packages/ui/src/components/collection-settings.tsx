import { useTranslation } from '@umbrine/i18n';
import type { ReactNode } from 'react';
import { ArrowUpIcon, ArrowDownIcon, RotateCcwIcon } from 'lucide-react';
import { Button } from './button';
import { Checkbox } from './checkbox';
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetDescription,
  SheetFooter,
  SheetClose,
} from './sheet';

export function CollectionSettings({
  open,
  onOpenChange,
  title,
  description,
  children,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  description: string;
  children: ReactNode;
}) {
  const { t } = useTranslation('common');

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent side="responsive" className="gap-0">
        <SheetHeader className="gap-2 p-5 pr-12">
          <SheetTitle>{title}</SheetTitle>
          <SheetDescription>{description}</SheetDescription>
        </SheetHeader>
        <div className="min-h-0 flex-1 overflow-y-auto overscroll-contain px-5 pb-5">
          {children}
        </div>
        <SheetFooter className="border-t p-5 pb-[max(1.25rem,env(safe-area-inset-bottom))]">
          <p className="m-0 text-xs text-muted-foreground">
            {t(($) => $['collection-settings.preferencesAreSavedInThisBrowser'])}
          </p>
          <SheetClose render={<Button />}>{t(($) => $['collection-settings.done'])}</SheetClose>
        </SheetFooter>
      </SheetContent>
    </Sheet>
  );
}

export function CollectionColumns({
  columns,
  onVisibleChange,
  onMove,
  onReset,
}: {
  columns: { id: string; label: string; visible: boolean; required?: boolean }[];
  onVisibleChange: (id: string, visible: boolean) => void;
  onMove: (id: string, direction: -1 | 1) => void;
  onReset: () => void;
}) {
  const { t } = useTranslation('common');

  return (
    <>
      <div className="mb-3 flex items-center justify-between gap-3">
        <span className="text-sm font-medium">
          {t(($) => $['collection-settings.fieldsAndOrder'])}
        </span>
        <Button variant="outline" onClick={onReset}>
          <RotateCcwIcon aria-hidden="true" />
          {t(($) => $['collection-settings.resetColumns'])}
        </Button>
      </div>
      <p className="text-xs">
        {t(($) => $['collection-settings.useTheArrowsToChangeOrderTheIdentifying'])}
      </p>
      <div className="divide-y divide-border">
        {columns.map((column, index) => (
          <div key={column.id} className="flex min-h-14 items-center gap-2">
            <label className="flex min-h-11 min-w-0 flex-1 items-center gap-3 text-sm">
              <Checkbox
                aria-label={t(($) => $['collection-settings.showColumn'], { column: column.label })}
                disabled={column.required}
                checked={column.visible}
                onCheckedChange={(checked) => onVisibleChange(column.id, checked)}
              />
              <span>{column.label}</span>
            </label>
            <Button
              variant="ghost"
              size="icon"
              disabled={index === 0}
              aria-label={t(($) => $['collection-settings.moveUp'], { column: column.label })}
              onClick={() => onMove(column.id, -1)}
            >
              <ArrowUpIcon aria-hidden="true" />
            </Button>
            <Button
              variant="ghost"
              size="icon"
              disabled={index === columns.length - 1}
              aria-label={t(($) => $['collection-settings.moveDown'], { column: column.label })}
              onClick={() => onMove(column.id, 1)}
            >
              <ArrowDownIcon aria-hidden="true" />
            </Button>
          </div>
        ))}
      </div>
    </>
  );
}
