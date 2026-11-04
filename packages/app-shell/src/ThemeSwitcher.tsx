import { useSyncExternalStore } from 'react';
import { MonitorIcon, MoonIcon, SunIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { getThemeMode, setThemeMode, subscribeTheme, type ThemeMode } from '@umbrine/ui/lib/theme';
import { Button } from '@umbrine/ui/components/button';
import {
  DropdownMenu,
  DropdownMenuTrigger,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuLabel,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
} from '@umbrine/ui/components/dropdown-menu';

const icons = { light: SunIcon, dark: MoonIcon, system: MonitorIcon };
export function ThemeSwitcher() {
  const { t } = useTranslation('common');
  const mode = useSyncExternalStore(subscribeTheme, getThemeMode, () => 'system' as const);
  const Icon = icons[mode];
  return (
    <DropdownMenu>
      <DropdownMenuTrigger
        aria-label={t(($) => $['theme.appearance'])}
        render={<Button variant="ghost" size="icon" className="size-11" />}
      >
        <Icon aria-hidden="true" />
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        <DropdownMenuGroup>
          <DropdownMenuLabel>{t(($) => $['theme.appearance'])}</DropdownMenuLabel>
          <DropdownMenuRadioGroup
            value={mode}
            onValueChange={(value) => {
              if (value === 'light' || value === 'dark' || value === 'system') setThemeMode(value);
            }}
          >
            {(['light', 'dark', 'system'] as ThemeMode[]).map((value) => {
              const ItemIcon = icons[value];
              return (
                <DropdownMenuRadioItem key={value} value={value} className="min-h-11">
                  <ItemIcon aria-hidden="true" />
                  {t(($) => $[`theme.${value}`])}
                </DropdownMenuRadioItem>
              );
            })}
          </DropdownMenuRadioGroup>
        </DropdownMenuGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
