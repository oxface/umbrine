import { useId, useState, useSyncExternalStore, type ReactNode } from 'react';
import { Columns2Icon, SparklesIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Collapsible, CollapsibleContent } from '@umbrine/ui/components/collapsible';

const wideQuery = '(min-width: 64rem)';
const subscribe = (notify: () => void) => {
  const query = window.matchMedia(wideQuery);
  query.addEventListener('change', notify);
  return () => query.removeEventListener('change', notify);
};
const isWide = () => window.matchMedia(wideQuery).matches;

// One mounted editor and assistant: switching views or resizing retains local input/state.
export function AssistantWorkspace({
  definition,
  definitionLabel,
  assistant,
}: {
  definition: ReactNode;
  definitionLabel: string;
  assistant: ReactNode;
}) {
  const { t } = useTranslation('assistant');
  const [active, setActive] = useState('definition');
  const [desktopView, setDesktopView] = useState('definition');
  const wide = useSyncExternalStore(subscribe, isWide, () => false);
  const id = useId();
  const views = [
    { value: 'definition', label: definitionLabel, content: definition },
    { value: 'assistant', label: t(($) => $['assistant']), content: assistant },
  ];

  return (
    <div className="grid min-w-0 gap-4">
      <div
        role="group"
        aria-label={t(($) => $['workspace.layout'])}
        className="hidden flex-wrap justify-end gap-1 lg:flex"
      >
        <Button
          variant={desktopView === 'split' ? 'secondary' : 'ghost'}
          size="sm"
          aria-pressed={desktopView === 'split'}
          onClick={() => setDesktopView('split')}
        >
          <Columns2Icon aria-hidden="true" />
          {t(($) => $['workspace.split'])}
        </Button>
        {views.map((view) => (
          <Button
            key={view.value}
            variant={desktopView === view.value ? 'secondary' : 'ghost'}
            size="sm"
            aria-pressed={desktopView === view.value}
            onClick={() => setDesktopView(view.value)}
          >
            {view.value === 'assistant' && <SparklesIcon aria-hidden="true" />}
            {view.label}
          </Button>
        ))}
      </div>
      <div
        role="group"
        aria-label={t(($) => $['workspace'])}
        className="sticky top-2 z-10 grid grid-cols-2 gap-1 rounded-xl border border-border bg-background p-1 shadow-sm lg:hidden"
      >
        {views.map((view) => (
          <Button
            key={view.value}
            variant={active === view.value ? 'secondary' : 'ghost'}
            aria-pressed={active === view.value}
            aria-controls={`${id}-${view.value}`}
            onClick={() => setActive(view.value)}
          >
            {view.value === 'assistant' && <SparklesIcon aria-hidden="true" />}
            {view.label}
          </Button>
        ))}
      </div>
      <div
        className={
          wide && desktopView === 'split'
            ? 'grid min-w-0 items-start lg:grid-cols-[minmax(0,1.4fr)_minmax(20rem,1fr)] lg:gap-6'
            : 'grid min-w-0 items-start'
        }
      >
        {views.map((view) => (
          <Collapsible
            key={view.value}
            open={
              wide ? desktopView === 'split' || desktopView === view.value : active === view.value
            }
            className="min-w-0"
          >
            <CollapsibleContent id={`${id}-${view.value}`} keepMounted>
              {view.content}
            </CollapsibleContent>
          </Collapsible>
        ))}
      </div>
    </div>
  );
}
