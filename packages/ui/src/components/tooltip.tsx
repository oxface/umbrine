import { Tooltip as Primitive } from '@base-ui/react/tooltip';
import { cn } from 'cn';
export function TooltipProvider({ delay = 400, ...props }: Primitive.Provider.Props) {
  return <Primitive.Provider delay={delay} {...props} />;
}
export function Tooltip(props: Primitive.Root.Props) {
  return <Primitive.Root {...props} />;
}
export function TooltipTrigger(props: Primitive.Trigger.Props) {
  return <Primitive.Trigger {...props} />;
}
export function TooltipContent({
  className,
  side = 'top',
  sideOffset = 6,
  ...props
}: Primitive.Popup.Props & Pick<Primitive.Positioner.Props, 'side' | 'sideOffset'>) {
  return (
    <Primitive.Portal>
      <Primitive.Positioner side={side} sideOffset={sideOffset} className="z-60">
        <Primitive.Popup
          className={cn(
            'max-w-xs rounded-md bg-foreground px-3 py-2 text-xs text-background shadow-md',
            className,
          )}
          {...props}
        />
      </Primitive.Positioner>
    </Primitive.Portal>
  );
}
