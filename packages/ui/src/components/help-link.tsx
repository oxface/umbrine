import type { ReactElement } from 'react';
import { CircleHelpIcon } from 'lucide-react';
import { buttonVariants } from './button';
import { Tooltip, TooltipContent, TooltipTrigger } from './tooltip';

export function HelpLink({ label, render }: { label: string; render: ReactElement }) {
  return (
    <Tooltip>
      <TooltipTrigger
        render={render}
        className={buttonVariants({ variant: 'ghost', size: 'icon' })}
        aria-label={label}
      >
        <CircleHelpIcon aria-hidden="true" />
      </TooltipTrigger>
      <TooltipContent>{label}</TooltipContent>
    </Tooltip>
  );
}
