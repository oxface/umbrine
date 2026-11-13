import type { ReactNode } from 'react';
import { RecordPanel } from './record-panel';

/** Keep the collection in place and open its selected child in an overlay editor. */
export function RecordWorkspace({
  children,
  detail,
  title,
  onClose,
  footer,
}: {
  children: ReactNode;
  detail?: ReactNode;
  title: string;
  onClose: () => void;
  footer?: ReactNode;
}) {
  return (
    <div className="min-w-0">
      {children}
      {detail && (
        <RecordPanel title={title} onClose={onClose} footer={footer} guardClose={false}>
          {detail}
        </RecordPanel>
      )}
    </div>
  );
}
