import { Trash2Icon, PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import type { SkillContent } from './api';
import { ExperienceThreshold } from './ExperienceThreshold';
export function SkillLevelEditor({
  levels,
  update,
  editable,
  levelKey,
  onClose,
}: {
  levels: SkillContent['levels'];
  update: (levels: SkillContent['levels']) => void;
  editable: boolean;
  levelKey: string;
  onClose: () => void;
}) {
  const { t } = useTranslation('growth');
  const index = levels.findIndex((level) => level.key === levelKey);
  const level = levels[index];
  if (!level) return null;
  return (
    <fieldset
      disabled={!editable}
      className="grid min-w-0 gap-4 rounded-lg border border-border p-4 pt-5 sm:p-5"
    >
      <legend className="max-w-full px-2 text-sm font-medium wrap-break-word">
        {level.label || t(($) => $.level)}
      </legend>
      <TextField
        label={t(($) => $.level)}
        value={level.label}
        maxLength={100}
        disabled={!editable}
        onChange={(label) =>
          update(levels.map((item, i) => (i === index ? { ...item, label } : item)))
        }
      />
      <TextField
        label={t(($) => $.levelDescription)}
        value={level.description}
        maxLength={16000}
        rows={4}
        disabled={!editable}
        onChange={(description) =>
          update(levels.map((item, i) => (i === index ? { ...item, description } : item)))
        }
      />
      {index > 0 && (
        <label className="flex min-h-11 items-center gap-3 text-sm">
          <Checkbox
            checked={level.includesLowerLevels}
            disabled={!editable}
            onCheckedChange={(includesLowerLevels) =>
              update(
                levels.map((item, i) => (i === index ? { ...item, includesLowerLevels } : item)),
              )
            }
          />
          {t(($) => $.cumulative)}
        </label>
      )}
      {!level.includesLowerLevels && (
        <TextField
          label={t(($) => $.exceptions)}
          value={level.lowerLevelExceptions}
          maxLength={8000}
          rows={3}
          disabled={!editable}
          onChange={(lowerLevelExceptions) =>
            update(
              levels.map((item, i) => (i === index ? { ...item, lowerLevelExceptions } : item)),
            )
          }
        />
      )}
      <div className="space-y-4">
        <h4 className="text-sm font-medium">{t(($) => $.points)}</h4>
        {level.points.map((point, position) => (
          <div key={point.key} className="grid gap-3 rounded-lg border border-border p-3">
            <TextField
              label={t(($) => $.pointDescription, { number: position + 1 })}
              value={point.description}
              rows={3}
              maxLength={16000}
              disabled={!editable}
              onChange={(description) =>
                update(
                  levels.map((item, i) =>
                    i === index
                      ? {
                          ...item,
                          points: item.points.map((p, j) =>
                            j === position ? { ...p, description } : p,
                          ),
                        }
                      : item,
                  ),
                )
              }
            />
            <ExperienceThreshold
              value={point.requiredXp}
              disabled={!editable}
              onChange={(requiredXp) =>
                update(
                  levels.map((item, i) =>
                    i === index
                      ? {
                          ...item,
                          points: item.points.map((p, j) =>
                            j === position ? { ...p, requiredXp } : p,
                          ),
                        }
                      : item,
                  ),
                )
              }
            />
            {editable && (
              <Button
                variant="outline"
                className="justify-self-start"
                onClick={() =>
                  update(
                    levels.map((item, i) =>
                      i === index
                        ? { ...item, points: item.points.filter((_, j) => j !== position) }
                        : item,
                    ),
                  )
                }
              >
                <Trash2Icon aria-hidden="true" />
                {t(($) => $.removePoint)}
              </Button>
            )}
          </div>
        ))}
      </div>
      {editable && (
        <div className="flex flex-wrap gap-3">
          <Button
            variant="outline"
            disabled={level.points.length >= 100}
            onClick={() =>
              update(
                levels.map((item, i) =>
                  i === index
                    ? {
                        ...item,
                        points: [
                          ...item.points,
                          { key: crypto.randomUUID(), description: '', requiredXp: null },
                        ],
                      }
                    : item,
                ),
              )
            }
          >
            <PlusIcon aria-hidden="true" />
            {t(($) => $.addPoint)}
          </Button>
          <Button
            variant="outline"
            disabled={levels.length <= 1}
            onClick={() => {
              update(levels.filter((_, i) => i !== index));
              onClose();
            }}
          >
            <Trash2Icon aria-hidden="true" />
            {t(($) => $.removeLevel)}
          </Button>
        </div>
      )}
    </fieldset>
  );
}
