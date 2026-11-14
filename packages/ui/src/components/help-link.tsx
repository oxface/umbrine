import type { ReactElement } from 'react';
import { CircleHelpIcon } from 'lucide-react';
import { Button } from './button';

export function HelpLink({ label, render }: { label: string; render: ReactElement }) {
  return (
    <Button
      variant="ghost"
      size="icon"
      nativeButton={false}
      render={render}
      aria-label={label}
      title={label}
    >
      <CircleHelpIcon aria-hidden="true" />
    </Button>
  );
}
