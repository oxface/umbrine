import assert from 'node:assert/strict';
import test from 'node:test';
import { createElement, useLayoutEffect, type ComponentType, type ReactNode } from 'react';
import { portalScreen, typeInto } from './portal-screen.ts';

// Both forms take over a newer version from the server while they hold no unsaved edit. Their fields
// are usable as soon as React has drawn that version, so an edit that lands right then has to stay.
// The version can move without a change to these fields; then nothing else makes React hurry.

/** Reports the first moment after React has drawn a newer version and before it runs later effects. */
function Drawn({
  version,
  onDrawn,
  children,
}: {
  version: number;
  onDrawn: () => void;
  children?: ReactNode;
}) {
  useLayoutEffect(() => {
    if (version > 1) queueMicrotask(onDrawn);
  }, [version, onDrawn]);
  return children;
}

for (const { taken, name } of [
  { taken: 'a newer version with the same fields', name: 'Backend' },
  { taken: 'a newer version with other fields', name: 'Platform' },
]) {
  void test(`TagForm keeps an edit made right after it takes over ${taken}`, async (t) => {
    const view = await portalScreen(t, {});
    const TagForm = view.load('apps/growth/src/features/framework/TagForm')
      .TagForm as ComponentType<Record<string, unknown>>;
    const onDrawn = () => typeInto(view.field('group'), 'Typed right away');
    const show = (version: number, name: string) =>
      view.render(
        createElement(
          Drawn,
          { version, onDrawn },
          createElement(TagForm, {
            organizationSlug: 'org',
            tag: { id: 'tag', version, name, group: '' },
          }),
        ),
      );
    await show(1, 'Backend');
    await show(2, name);
    assert.equal(view.field('tagName').value, name);
    assert.equal(view.field('group').value, 'Typed right away');
  });

  void test(`useInterviewPreparationEditor keeps an edit made right after it takes over ${taken}`, async (t) => {
    const view = await portalScreen(t, {});
    const useEditor = view.load(
      'apps/hiring/src/features/considerations/preparation/useInterviewPreparationEditor',
    ).useInterviewPreparationEditor as (...args: unknown[]) => any;
    function Notes({ initial }: { initial: unknown }) {
      const editor = useEditor('org', initial, true);
      return editor.sections.map((section: any, index: number) =>
        createElement('input', {
          key: section.section.key,
          'aria-label': section.section.key,
          value: section.selection.deliveryNotes,
          onChange: (event: { target: { value: string } }) =>
            editor.update(index, {
              ...section,
              selection: { ...section.selection, deliveryNotes: event.target.value },
            }),
        }),
      );
    }
    const onDrawn = () => typeInto(view.field('closing'), 'Typed right away');
    const show = (version: number, opening: string) =>
      view.render(
        createElement(
          Drawn,
          { version, onDrawn },
          createElement(Notes, {
            initial: {
              activityKey: 0,
              considerationSlug: 'case',
              version,
              sourceVersion: 'source',
              isSourceChanged: false,
              sections: [
                { section: { key: 'opening' }, selection: { deliveryNotes: opening } },
                { section: { key: 'closing' }, selection: { deliveryNotes: '' } },
              ],
            },
          }),
        ),
      );
    await show(1, 'Backend');
    await show(2, name);
    assert.equal(view.field('opening').value, name);
    assert.equal(view.field('closing').value, 'Typed right away');
  });
}
