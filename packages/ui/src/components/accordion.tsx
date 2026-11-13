import { Accordion as Primitive } from '@base-ui/react/accordion';
import { ChevronDownIcon } from 'lucide-react';
import { cn } from 'cn';
export function Accordion({ className, ...props }: Primitive.Root.Props) {
  return (
    <Primitive.Root
      data-slot="accordion"
      className={cn('min-w-0 divide-y divide-border rounded-lg border border-border', className)}
      {...props}
    />
  );
}
export function AccordionItem(props: Primitive.Item.Props) {
  return <Primitive.Item {...props} />;
}
export function AccordionTrigger({ className, children, ...props }: Primitive.Trigger.Props) {
  return (
    <Primitive.Header className="m-0">
      <Primitive.Trigger
        data-slot="accordion-trigger"
        className={cn(
          'group flex w-full items-start justify-between gap-3 p-4 text-left text-sm font-medium outline-none focus-visible:ring-2 focus-visible:ring-ring',
          className,
        )}
        {...props}
      >
        {children}
        <ChevronDownIcon
          aria-hidden="true"
          className="size-4 shrink-0 transition-transform group-aria-expanded:rotate-180 motion-reduce:transition-none"
        />
      </Primitive.Trigger>
    </Primitive.Header>
  );
}
export function AccordionContent({ className, ...props }: Primitive.Panel.Props) {
  return <Primitive.Panel className={cn('min-w-0 px-4 pb-4', className)} {...props} />;
}
