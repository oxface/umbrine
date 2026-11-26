import { Link, useLocation } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { HelpReader } from '@umbrine/ui/components/help-reader';
import { articles } from './articles';

export function HelpView({ articleId }: { articleId?: string } = {}) {
  const hash = useLocation({ select: (location) => location.hash });
  const { t } = useTranslation('common');
  const categoryLabels = {
    'getting-started': t(($) => $['help.group.getting-started']),
    organization: t(($) => $['help.group.organization']),
    personnel: t(($) => $['help.group.personnel']),
    projects: t(($) => $['help.group.projects']),
    growth: t(($) => $['help.group.growth']),
    hiring: t(($) => $['help.group.hiring']),
    employee: t(($) => $['help.group.employee']),
    'time-reporting': t(($) => $['help.group.time-reporting']),
  };
  return (
    <>
      <HelpReader
        articles={articles}
        articleId={articleId}
        hash={hash}
        categoryLabels={categoryLabels}
        renderLink={({ articleId: target, sectionId, children, className }) =>
          target ? (
            <Link
              key={`${target}#${sectionId ?? ''}`}
              to="/$module/$article"
              params={{
                module: target.split('/')[0],
                article: target.split('/').slice(1).join('/'),
              }}
              hash={sectionId ?? ''}
              className={className}
            >
              {children}
            </Link>
          ) : (
            <Link to="/" className={className}>
              {children}
            </Link>
          )
        }
      />
    </>
  );
}
