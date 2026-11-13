import { TextField } from '@umbrine/ui/components/text-field';
export function SourceField({
  label,
  value,
  editable,
  onChange,
  rows,
  name,
}: {
  label: string;
  value: string;
  editable: boolean;
  onChange: (value: string) => void;
  rows?: number;
  name?: string;
}) {
  if (editable)
    return <TextField name={name} label={label} value={value} onChange={onChange} rows={rows} />;
  if (!value) return null;
  return (
    <div className="min-w-0 space-y-1">
      <p className="text-xs text-muted-foreground">{label}</p>
      <p className="whitespace-pre-wrap wrap-break-word text-sm">{value}</p>
    </div>
  );
}
