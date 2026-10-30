import {
  cloneElement,
  useState,
  type ReactElement,
  type ReactNode,
  type AnchorHTMLAttributes,
} from 'react';
import { useTranslation } from '@umbrine/i18n';
import { MenuIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import {
  Sheet,
  SheetTrigger,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetDescription,
} from '@umbrine/ui/components/sheet';

export type PortalNavigationItem = {
  id: string;
  label: string;
  icon: ReactNode;
  link: ReactElement<AnchorHTMLAttributes<HTMLAnchorElement>>;
  current: boolean;
};

// Match complete segments: /criteria does not select /criterion-defaults.
export function isPortalNavigationPath(pathname: string, href: string) {
  const path = pathname.replace(/\/+$/, '') || '/';
  const target = href.replace(/\/+$/, '') || '/';
  return path === target || (target !== '/' && path.startsWith(`${target}/`));
}

export function PortalNavigationMenu({
  title,
  items,
}: {
  title: string;
  items: PortalNavigationItem[];
}) {
  const { t } = useTranslation('common');
  const [open, setOpen] = useState(false);
  return (
    <Sheet open={open} onOpenChange={setOpen}>
      <SheetTrigger
        render={
          <Button variant="ghost" size="icon" aria-label={t(($) => $['portalNavigation.open'])} />
        }
      >
        <MenuIcon aria-hidden="true" />
      </SheetTrigger>
      <SheetContent side="left" className="w-80 max-w-[calc(100vw-3rem)] gap-6">
        <SheetHeader className="gap-2 p-5 pr-12">
          <SheetTitle>{title}</SheetTitle>
          <SheetDescription>{t(($) => $['portalNavigation.description'])}</SheetDescription>
        </SheetHeader>
        <nav aria-label={title} className="grid gap-2 px-3">
          {items.map((item) =>
            cloneElement(item.link, {
              key: item.id,
              'aria-current': item.current ? 'page' : undefined,
              onClick: (event) => {
                item.link.props.onClick?.(event);
                if (!event.defaultPrevented) setOpen(false);
              },
              className: `flex min-h-11 items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium hover:bg-accent ${item.current ? 'bg-accent text-accent-foreground' : 'text-muted-foreground'}`,
              children: (
                <>
                  {item.icon}
                  {item.label}
                </>
              ),
            }),
          )}
        </nav>
      </SheetContent>
    </Sheet>
  );
}
