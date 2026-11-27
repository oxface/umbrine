import type { CalendarDayKind } from './calendar-dates';
import './calendar-colors.css';

export const dayStyles: Record<CalendarDayKind, string> = {
  working: 'bg-background text-foreground ring-1 ring-border ring-inset',
  off: 'bg-secondary text-secondary-foreground ring-1 ring-muted-foreground/60 ring-inset',
  holiday: 'bg-primary font-semibold text-primary-foreground',
  holidayOnDayOff:
    'bg-(--calendar-holiday-on-day-off) font-semibold text-[color:var(--calendar-holiday-on-day-off-text)]',
  observedHoliday:
    'bg-(--calendar-observed-holiday) font-semibold text-[color:var(--calendar-observed-holiday-text)] outline-1 -outline-offset-3 outline-dashed outline-current',
};
