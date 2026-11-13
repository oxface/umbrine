import type { ReactNode } from 'react';
import { Sheet, SheetContent, SheetHeader, SheetTitle, SheetDescription } from './sheet';
import { useUnsavedChangesController } from './unsaved-changes';

/** Contextual record editor; registered unsaved work guards every dismissal path. */
export function RecordPanel({
  title,
  description,
  onClose,
  children,
  guardClose = true,
}: {
  title: string;
  description?: string;
  onClose: () => void;
  children: ReactNode;
  guardClose?: boolean;
}) {
  const { confirm } = useUnsavedChangesController();
  return (
    <Sheet
      open
      onOpenChange={(open) => {
        if (!open) {
          if (!guardClose) onClose();
          else
            void confirm().then((accepted) => {
              if (accepted) onClose();
            });
        }
      }}
    >
      <SheetContent
        side="right"
        className="data-[side=right]:w-full data-[side=right]:sm:max-w-2xl gap-0"
      >
        <SheetHeader className="shrink-0 border-b border-border pr-14">
          <SheetTitle>{title}</SheetTitle>
          {description && <SheetDescription>{description}</SheetDescription>}
        </SheetHeader>
        <div className="min-h-0 flex-1 space-y-5 overflow-y-auto overscroll-contain p-4 sm:p-6">
          {children}
        </div>
      </SheetContent>
    </Sheet>
  );
}
