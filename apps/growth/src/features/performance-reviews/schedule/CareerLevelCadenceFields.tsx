import { PlusIcon, Trash2Icon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { TextField } from '@umbrine/ui/components/text-field';

export type CareerRuleFields = {
  id: string;
  careerLevel: string;
  enabled: boolean;
  interval: string;
  lead: string;
};

export function validCadenceTiming(interval: string, lead: string) {
  const months = Number(interval);
  const preparation = Number(lead);
  return (
    !!interval &&
    !!lead &&
    Number.isInteger(months) &&
    Number.isInteger(preparation) &&
    months >= 1 &&
    months <= 120 &&
    preparation >= 0 &&
    preparation <= months
  );
}

export function CareerLevelCadenceFields({
  rules,
  onChange,
  disabled,
}: {
  rules: CareerRuleFields[];
  onChange: (rules: CareerRuleFields[]) => void;
  disabled: boolean;
}) {
  const { t } = useTranslation('performanceReviews');
  const update = (id: string, patch: Partial<CareerRuleFields>) =>
    onChange(rules.map((rule) => (rule.id === id ? { ...rule, ...patch } : rule)));

  return (
    <fieldset disabled={disabled} className="grid min-w-0 gap-4 border-t border-border pt-3">
      <legend className="pr-2 text-sm font-semibold">{t(($) => $.careerLevelRules)}</legend>
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $.careerLevelRulesHelp)}</p>
      {rules.map((rule) => (
        <div key={rule.id} className="grid min-w-0 gap-3 rounded-lg border border-border p-3">
          <div className="grid min-w-0 grid-cols-[minmax(0,1fr)_auto] items-end gap-3">
            <TextField
              label={t(($) => $.careerLevel)}
              value={rule.careerLevel}
              maxLength={100}
              onChange={(careerLevel) => update(rule.id, { careerLevel })}
            />
            <Button
              type="button"
              size="icon-lg"
              variant="ghost"
              aria-label={t(($) => $.removeCareerRule)}
              onClick={() => onChange(rules.filter(({ id }) => id !== rule.id))}
            >
              <Trash2Icon aria-hidden="true" />
            </Button>
          </div>
          <label className="flex items-center gap-2 text-sm">
            <Checkbox
              checked={!rule.enabled}
              onCheckedChange={(value) => update(rule.id, { enabled: value !== true })}
            />
            {t(($) => $.trackingOnly)}
          </label>
          {rule.enabled && (
            <div className="grid gap-3 sm:grid-cols-2">
              <TextField
                label={t(($) => $.reviewIntervalMonths)}
                type="number"
                min="1"
                max="120"
                step="1"
                value={rule.interval}
                onChange={(interval) => update(rule.id, { interval })}
              />
              <TextField
                label={t(($) => $.preparationLeadMonths)}
                type="number"
                min="0"
                max={rule.interval}
                step="1"
                value={rule.lead}
                onChange={(lead) => update(rule.id, { lead })}
              />
            </div>
          )}
        </div>
      ))}
      <Button
        className="justify-self-start"
        type="button"
        variant="outline"
        disabled={rules.length >= 64}
        onClick={() =>
          onChange([
            ...rules,
            { id: crypto.randomUUID(), careerLevel: '', enabled: true, interval: '12', lead: '1' },
          ])
        }
      >
        <PlusIcon aria-hidden="true" />
        {t(($) => $.addCareerRule)}
      </Button>
    </fieldset>
  );
}
