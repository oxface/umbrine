import { PencilIcon } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Alert, AlertDescription } from '@umbrine/ui/components/alert';
import { Button } from '@umbrine/ui/components/button';
import type { Content } from './api';
import type { AssessmentTab } from './AssessmentDetailView';

export function AssessmentReadiness({
  content,
  tab,
  selectedSkill,
  onTabChange,
  onSelectSkill,
}: {
  content: Content;
  tab: AssessmentTab;
  selectedSkill?: string;
  onTabChange: (tab: AssessmentTab) => void;
  onSelectSkill: (key?: string) => void;
}) {
  const { t } = useTranslation('assessmentHistory');
  const [target, setTarget] = useState<{ name: string }>();
  useEffect(() => {
    if (!target) return;
    const frame = requestAnimationFrame(() => {
      const field = document.getElementsByName(target.name)[0];
      if (field instanceof HTMLElement && field.getClientRects().length) {
        field.focus();
        setTarget(undefined);
      }
    });
    return () => cancelAnimationFrame(frame);
  }, [target, tab, selectedSkill]);
  const overview = [
    ...(!content.title.trim() ? ['title'] : []),
    ...(!content.sourceName.trim() ? ['sourceName'] : []),
    ...content.participants
      .filter((entry) => !entry.name.trim())
      .map((entry) => `participant.${entry.key}.name`),
  ];
  const skills = content.skills.filter((entry) => !entry.skillName.trim());
  const conclusions = content.conclusions.filter((entry) => !entry.section.trim());
  if (!overview.length && !skills.length && !conclusions.length) return null;
  return (
    <Alert role="status">
      <AlertDescription>
        <p>{t(($) => $.recordHelp)}</p>
        <div className="mt-3 flex flex-wrap gap-2">
          {overview.length > 0 && (
            <Button
              variant="outline"
              size="sm"
              onClick={() => {
                setTarget({ name: overview[0] });
                onTabChange('overview');
              }}
            >
              <PencilIcon aria-hidden="true" />
              {t(($) => $.completeSection, {
                section: t(($) => $.overviewTab),
                count: overview.length,
              })}
            </Button>
          )}
          {skills.length > 0 && (
            <Button
              variant="outline"
              size="sm"
              onClick={() => {
                setTarget({ name: `skill.${skills[0].key}.skillName` });
                onSelectSkill(skills[0].key);
              }}
            >
              <PencilIcon aria-hidden="true" />
              {t(($) => $.completeSection, {
                section: t(($) => $.skillsTab),
                count: skills.length,
              })}
            </Button>
          )}
          {conclusions.length > 0 && (
            <Button
              variant="outline"
              size="sm"
              onClick={() => {
                setTarget({ name: `conclusion.${conclusions[0].key}.section` });
                onTabChange('conclusions');
              }}
            >
              <PencilIcon aria-hidden="true" />
              {t(($) => $.completeSection, {
                section: t(($) => $.conclusionsTab),
                count: conclusions.length,
              })}
            </Button>
          )}
        </div>
      </AlertDescription>
    </Alert>
  );
}
