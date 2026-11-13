import { useRef, useState, type ReactNode } from 'react';
import { Sheet, SheetContent, SheetHeader, SheetTitle, SheetDescription } from './sheet';
import { useUnsavedChangesController } from './unsaved-changes';
import { useElementWidth } from '../hooks/use-element-width';

/** Contextual record editor; registered unsaved work guards every dismissal path. */
export function RecordPanel({
  title,
  description,
  onClose,
  children,
  guardClose = true,
  footer,
  busy = false,
}: {
  title: string;
  description?: string;
  onClose: () => void;
  children: ReactNode;
  guardClose?: boolean;
  footer?: ReactNode;
  busy?: boolean;
}) {
  const heading = useRef<HTMLHeadingElement>(null);
  const { confirm } = useUnsavedChangesController();
  const { ref, width } = useElementWidth();
  const visible = width === undefined || width > 0;
  const [invoker] = useState(() =>
    document.activeElement instanceof HTMLElement ? document.activeElement : null,
  );
  return (
    <div ref={ref} className="h-0 min-w-0">
      <Sheet
        open={visible}
        onOpenChange={(open) => {
          if (!open) {
            if (busy) return;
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
          closeDisabled={busy}
          keepMounted
          aria-busy={busy}
          initialFocus={heading}
          finalFocus={() =>
            !visible
              ? false
              : invoker?.isConnected && invoker.getClientRects().length > 0
                ? invoker
                : (Array.from(
                    document.querySelectorAll<HTMLElement>(
                      '[data-collection-record-link][aria-current=true], [data-collection-record-link], main button:not([disabled]), main a[href]',
                    ),
                  )
                    .filter((element) => element.getClientRects().length > 0)
                    .sort(
                      (a, b) =>
                        Number(b.getAttribute('aria-current') === 'true') -
                        Number(a.getAttribute('aria-current') === 'true'),
                    )[0] ?? true)
          }
          className="data-[side=right]:w-full data-[side=right]:sm:max-w-2xl gap-0"
        >
          <SheetHeader className="shrink-0 border-b border-border pr-14">
            <SheetTitle ref={heading} tabIndex={-1} className="m-0 outline-none">
              {title}
            </SheetTitle>
            {description && <SheetDescription>{description}</SheetDescription>}
          </SheetHeader>
          <div className="min-h-0 flex-1 space-y-5 overflow-y-auto overscroll-contain p-4 sm:p-6">
            {children}
          </div>
          {footer && <div className="shrink-0 border-t border-border p-4 sm:px-6">{footer}</div>}
        </SheetContent>
      </Sheet>
    </div>
  );
}
