import { useId } from 'react';
import { cn } from 'cn';
import { Select, SelectTrigger, SelectValue, SelectContent, SelectItem } from './select';

export function FieldSelect({
  label,
  value,
  options,
  onChange,
  className,
  compact = false,
  disabled = false,
}: {
  label: string;
  value: string;
  options: { value: string; label: string }[];
  onChange: (value: string) => void;
  className?: string;
  compact?: boolean;
  disabled?: boolean;
}) {
  const id = useId();

  return (
    <div className={cn('grid min-w-0 gap-1.5', compact && 'flex items-center gap-2', className)}>
      <label htmlFor={id} className="text-xs font-medium text-muted-foreground">
        {label}
      </label>
      <Select
        disabled={disabled}
        value={value}
        items={options}
        onValueChange={(next) => {
          if (next !== null) onChange(next);
        }}
      >
        <SelectTrigger id={id} className={cn('w-full min-w-0', compact && 'w-20 shrink-0')}>
          <SelectValue />
        </SelectTrigger>
        <SelectContent alignItemWithTrigger={false}>
          {options.map((option) => (
            <SelectItem key={option.value} value={option.value}>
              {option.label}
            </SelectItem>
          ))}
        </SelectContent>
      </Select>
    </div>
  );
}
