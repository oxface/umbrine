import * as Primitive from 'react-resizable-panels';
import { GripVerticalIcon } from 'lucide-react';
import { cn } from 'cn';

export type ResizablePanelGroupHandle = Primitive.GroupImperativeHandle;

export function ResizablePanelGroup({ className, ...props }: Primitive.GroupProps) {
  return <Primitive.Group className={cn('flex min-h-0 min-w-0', className)} {...props} />;
}
export function ResizablePanel(props: Primitive.PanelProps) {
  return <Primitive.Panel {...props} />;
}
export function ResizableHandle({ className, ...props }: Primitive.SeparatorProps) {
  return (
    <Primitive.Separator
      className={cn(
        'relative flex w-4 shrink-0 items-center justify-center rounded-md text-muted-foreground hover:bg-muted focus-visible:outline-2 focus-visible:outline-ring',
        className,
      )}
      {...props}
    >
      <GripVerticalIcon aria-hidden="true" className="size-4" />
    </Primitive.Separator>
  );
}
