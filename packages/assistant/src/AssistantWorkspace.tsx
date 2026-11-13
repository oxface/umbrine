import {
  useId,
  useLayoutEffect,
  useRef,
  useState,
  useSyncExternalStore,
  type ReactNode,
} from 'react';
import { Columns2Icon, SparklesIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { ToggleGroup, ToggleGroupItem } from '@umbrine/ui/components/toggle-group';
import {
  ResizablePanelGroup,
  ResizablePanel,
  ResizableHandle,
  type ResizablePanelGroupHandle,
} from '@umbrine/ui/components/resizable';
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
  const definitionPanelId = `${id}-panel-definition`;
  const assistantPanelId = `${id}-panel-assistant`;
  const [initialLayout] = useState(() => ({
    [definitionPanelId]: 100,
    [assistantPanelId]: 0,
  }));
  const group = useRef<ResizablePanelGroupHandle>(null);
  const splitLayout = useRef<Record<string, number>>({
    [definitionPanelId]: 58,
    [assistantPanelId]: 42,
  });
  const mode = wide ? desktopView : active;
  useLayoutEffect(() => {
    group.current?.setLayout(
      mode === 'split'
        ? splitLayout.current
        : {
            [definitionPanelId]: mode === 'definition' ? 100 : 0,
            [assistantPanelId]: mode === 'assistant' ? 100 : 0,
          },
    );
  }, [mode, definitionPanelId, assistantPanelId]);
  const views = [
    { value: 'definition', label: definitionLabel, content: definition },
    { value: 'assistant', label: t(($) => $['assistant']), content: assistant },
  ];

  return (
    <div className="grid min-w-0 gap-4">
      <ToggleGroup
        aria-label={t(($) => $['workspace.layout'])}
        className="ml-auto hidden lg:flex"
        value={[desktopView]}
        onValueChange={(values) => {
          if (values[0]) setDesktopView(values[0]);
        }}
      >
        <ToggleGroupItem value="split">
          <Columns2Icon aria-hidden="true" />
          {t(($) => $['workspace.split'])}
        </ToggleGroupItem>
        {views.map((view) => (
          <ToggleGroupItem key={view.value} value={view.value}>
            {view.value === 'assistant' && <SparklesIcon aria-hidden="true" />}
            {view.label}
          </ToggleGroupItem>
        ))}
      </ToggleGroup>
      <ToggleGroup
        aria-label={t(($) => $['workspace'])}
        className="sticky top-2 z-10 w-full bg-background shadow-sm lg:hidden"
        value={[active]}
        onValueChange={(values) => {
          if (values[0]) setActive(values[0]);
        }}
      >
        {views.map((view) => (
          <ToggleGroupItem
            key={view.value}
            value={view.value}
            aria-controls={`${id}-${view.value}`}
            className="flex-1"
          >
            {view.value === 'assistant' && <SparklesIcon aria-hidden="true" />}
            {view.label}
          </ToggleGroupItem>
        ))}
      </ToggleGroup>
      <ResizablePanelGroup
        groupRef={group}
        defaultLayout={initialLayout}
        orientation="horizontal"
        onLayoutChanged={(layout, meta) => {
          if (mode === 'split' && meta.isUserInteraction)
            splitLayout.current = meta.requestedLayout ?? layout;
        }}
        disabled={!wide || desktopView !== 'split'}
        className="items-start"
      >
        {views
          .map((view, index) => {
            const open = wide
              ? desktopView === 'split' || desktopView === view.value
              : active === view.value;
            return (
              <ResizablePanel
                key={view.value}
                id={view.value === 'definition' ? definitionPanelId : assistantPanelId}
                defaultSize={index === 0 ? '58%' : '42%'}
                minSize={wide && desktopView === 'split' ? 280 : 0}
              >
                <Collapsible open={open} className="min-w-0">
                  <CollapsibleContent id={`${id}-${view.value}`} keepMounted>
                    {view.content}
                  </CollapsibleContent>
                </Collapsible>
                {index === 0 && wide && desktopView === 'split' && (
                  <span className="sr-only">{definitionLabel}</span>
                )}
              </ResizablePanel>
            );
          })
          .flatMap((panel, index) =>
            index === 0
              ? [
                  panel,
                  <ResizableHandle
                    key="handle"
                    aria-label={t(($) => $['workspace.resize'])}
                    disabled={!wide || desktopView !== 'split'}
                    style={wide && desktopView === 'split' ? undefined : { display: 'none' }}
                  />,
                ]
              : [panel],
          )}
      </ResizablePanelGroup>
    </div>
  );
}
