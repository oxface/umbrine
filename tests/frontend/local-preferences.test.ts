import assert from 'node:assert/strict';
import { test, type TestContext } from 'node:test';
import {
  act,
  createElement,
  StrictMode,
  useLayoutEffect,
  type Dispatch,
  type SetStateAction,
} from 'react';
import { createRoot } from 'react-dom/client';
import { Window } from 'happy-dom';
import { useLocalPreferences } from '../../packages/ui/src/hooks/use-local-preferences.ts';

type Preferences = { column: string };
const defaults: Preferences = { column: 'name' };
const organizationA = 'alice:organization-a';
const organizationB = 'alice:organization-b';

function parse(value: unknown): Preferences {
  if (
    !value ||
    typeof value !== 'object' ||
    !('column' in value) ||
    typeof value.column !== 'string'
  )
    throw new Error('Invalid preferences');
  return { column: value.column };
}

function preferences(t: TestContext) {
  const window = new Window({ url: 'https://preferences.example.test' });
  const originalGlobals = new Map<string, PropertyDescriptor | undefined>();
  for (const [key, value] of Object.entries({
    window,
    document: window.document,
    navigator: window.navigator,
    IS_REACT_ACT_ENVIRONMENT: true,
  })) {
    originalGlobals.set(key, Object.getOwnPropertyDescriptor(globalThis, key));
    Object.defineProperty(globalThis, key, { configurable: true, writable: true, value });
  }
  const container = window.document.createElement('div');
  window.document.body.append(container);
  const root = createRoot(container as unknown as HTMLElement);
  let current: [Preferences, Dispatch<SetStateAction<Preferences>>];
  function View({ scope }: { scope: string | null }) {
    const value = useLocalPreferences(scope, defaults, parse);
    useLayoutEffect(() => {
      current = value;
    }, [value]);
    return createElement('output', null, value[0].column);
  }
  t.after(async () => {
    await act(() => Promise.resolve(root.unmount()));
    await window.happyDOM.close();
    for (const [key, descriptor] of originalGlobals) {
      if (descriptor) Object.defineProperty(globalThis, key, descriptor);
      else Reflect.deleteProperty(globalThis, key);
    }
  });
  return {
    storage: window.localStorage,
    render: (scope: string | null) =>
      act(() =>
        Promise.resolve(
          root.render(createElement(StrictMode, null, createElement(View, { scope }))),
        ),
      ),
    update: (value: SetStateAction<Preferences>) => act(() => Promise.resolve(current[1](value))),
    get value() {
      return current[0];
    },
    get setter() {
      return current[1];
    },
    get text() {
      return container.textContent;
    },
  };
}

void test('preferences follow organization and account scopes without copying state between keys', async (t) => {
  const view = preferences(t);
  view.storage.setItem(organizationA, JSON.stringify({ column: 'first' }));
  view.storage.setItem(organizationB, JSON.stringify({ column: 'second' }));
  const persist = view.storage.setItem.bind(view.storage);
  const writes = t.mock.method(view.storage, 'setItem', (key: string, value: string) =>
    persist(key, value),
  );

  await view.render(organizationA);
  assert.equal(view.text, 'first');
  await view.update({ column: 'first edited' });
  await view.render(organizationB);
  assert.equal(view.text, 'second');
  assert(
    writes.mock.calls
      .filter(({ arguments: [key] }) => key === organizationB)
      .every(({ arguments: [, value] }) => JSON.parse(value).column === 'second'),
  );
  await view.update((previous) => ({ column: `${previous.column} edited` }));
  await view.render(organizationA);
  assert.deepEqual(view.value, { column: 'first edited' });
  await view.render(organizationB);
  assert.deepEqual(view.value, { column: 'second edited' });
  await view.render('bob:organization-a');
  assert.deepEqual(view.value, defaults);
  assert.deepEqual(JSON.parse(view.storage.getItem(organizationA)!), { column: 'first edited' });
  assert.deepEqual(JSON.parse(view.storage.getItem(organizationB)!), { column: 'second edited' });
});

void test('an updater captured by an old scope cannot modify the current scope', async (t) => {
  const view = preferences(t);
  await view.render(organizationA);
  const updatePreviousOrganization = view.setter;
  await view.render(organizationB);
  await view.update({ column: 'current organization' });
  await act(() =>
    Promise.resolve(
      updatePreviousOrganization({ column: 'late update from previous organization' }),
    ),
  );
  assert.equal(view.text, 'current organization');
  assert.deepEqual(JSON.parse(view.storage.getItem(organizationB)!), {
    column: 'current organization',
  });
  assert.deepEqual(JSON.parse(view.storage.getItem(organizationA)!), defaults);
});

void test('unresolved scopes stay in memory and do not read or write local storage', async (t) => {
  const view = preferences(t);
  view.storage.setItem(organizationA, JSON.stringify({ column: 'saved organization' }));
  const read = t.mock.method(view.storage, 'getItem');
  const write = t.mock.method(view.storage, 'setItem');
  await view.render(null);
  await view.update({ column: 'temporary view' });
  assert.equal(view.text, 'temporary view');
  assert.equal(read.mock.callCount(), 0);
  assert.equal(write.mock.callCount(), 0);
  await view.render(organizationA);
  assert.equal(view.text, 'saved organization');
  const reads = read.mock.callCount();
  const writes = write.mock.callCount();
  await view.render(null);
  assert.deepEqual(view.value, defaults);
  assert.equal(read.mock.callCount(), reads);
  assert.equal(write.mock.callCount(), writes);
});

void test('corrupted JSON and rejected schemas restore usable defaults in each scope', async (t) => {
  const view = preferences(t);
  view.storage.setItem(organizationA, '{broken');
  view.storage.setItem(organizationB, JSON.stringify({ column: 42 }));
  for (const scope of [organizationA, organizationB]) {
    await view.render(scope);
    assert.deepEqual(view.value, defaults);
    assert.deepEqual(JSON.parse(view.storage.getItem(scope)!), defaults);
    await view.update({ column: 'usable after recovery' });
    assert.equal(view.text, 'usable after recovery');
  }
});

void test('disabled storage permits visit-only changes while keeping scopes separate', async (t) => {
  const view = preferences(t);
  for (const method of ['getItem', 'setItem'] as const)
    t.mock.method(view.storage, method, () => {
      throw new Error('Storage disabled');
    });
  await view.render(organizationA);
  await view.update({ column: 'visit-only organization A' });
  assert.equal(view.text, 'visit-only organization A');
  await view.render(organizationB);
  assert.deepEqual(view.value, defaults);
  await view.update({ column: 'visit-only organization B' });
  assert.equal(view.text, 'visit-only organization B');
});
