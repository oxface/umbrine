import type { ReactNode } from 'react';
import { Alert, AlertDescription, AlertTitle } from './alert';

/** Presents a current workflow outcome; the owning feature supplies its permitted reason and next action. */
export function WorkflowNotice({
  title,
  children,
  attribution,
  action,
  destructive = false,
}: {
  title: string;
  children: ReactNode;
  attribution?: ReactNode;
  action?: ReactNode;
  destructive?: boolean;
}) {
  return (
    <Alert variant={destructive ? 'destructive' : 'default'}>
      <AlertTitle>{title}</AlertTitle>
      <AlertDescription className="space-y-3 text-foreground">
        <div className="whitespace-pre-wrap wrap-break-word">{children}</div>
        {attribution && <p className="text-xs text-muted-foreground">{attribution}</p>}
        {action}
      </AlertDescription>
    </Alert>
  );
}
