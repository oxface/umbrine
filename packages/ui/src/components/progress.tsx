import { Progress as Primitive } from '@base-ui/react/progress';
import { cn } from 'cn';
export function Progress({ className, value, max = 100, ...props }: Primitive.Root.Props) {
  return (
    <Primitive.Root value={value} max={max} className={cn('w-full', className)} {...props}>
      <Primitive.Track className="h-2 overflow-hidden rounded-full bg-muted">
        <Primitive.Indicator
          className="h-full rounded-full bg-primary transition-[width] motion-reduce:transition-none"
          style={{
            width: value == null ? '100%' : `${Math.max(0, Math.min(100, (value / max) * 100))}%`,
          }}
        />
      </Primitive.Track>
    </Primitive.Root>
  );
}
