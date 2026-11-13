import { ToggleGroup as Primitive } from '@base-ui/react/toggle-group';
import { Toggle } from '@base-ui/react/toggle';
import { cn } from 'cn';
export function ToggleGroup({ className, ...props }: Primitive.Props) {
  return (
    <Primitive
      className={cn(
        'flex w-fit flex-wrap items-center gap-1 rounded-lg border border-border p-1',
        className,
      )}
      {...props}
    />
  );
}
export function ToggleGroupItem({ className, ...props }: Toggle.Props) {
  return (
    <Toggle
      className={cn(
        'inline-flex min-h-9 items-center justify-center gap-2 rounded-md px-3 text-sm text-muted-foreground hover:bg-muted focus-visible:outline-2 focus-visible:outline-ring data-pressed:bg-secondary data-pressed:text-foreground disabled:opacity-50 [&_svg]:size-4',
        className,
      )}
      {...props}
    />
  );
}
