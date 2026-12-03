import { expect, test, type Locator, type Page } from '@playwright/test';
import { transitionTimeout } from './timeouts';

/** Hold a transport response until the test has observed the intermediate state. */
export function deferred() {
  let resolve!: () => void;
  const promise = new Promise<void>((done) => {
    resolve = done;
  });
  return { promise, resolve };
}

/** Use for journeys that need the screen's initial reads to finish. */
export async function expectScreen(page: Page, url: string | RegExp, landmark: Locator) {
  await expectRouteContent(page, url, landmark, 'screen');
}

/** Use when only this content is needed; unrelated panels may still be loading. */
export async function expectDestination(page: Page, url: string | RegExp, landmark: Locator) {
  await expectRouteContent(page, url, landmark, 'destination');
}

async function expectRouteContent(
  page: Page,
  url: string | RegExp,
  landmark: Locator,
  scope: 'screen' | 'destination',
) {
  await test.step(`${scope === 'screen' ? 'Screen ready' : 'Destination content'}: ${url}`, async () => {
    const deadline = Date.now() + transitionTimeout;
    const remaining = () => Math.max(1, deadline - Date.now());
    await expect(page).toHaveURL(url, { timeout: remaining() });
    const destination = new URL(page.url());
    const main = page.getByRole('main');
    await expect(main).toHaveAttribute('data-route', destination.pathname + destination.search, {
      timeout: remaining(),
    });
    await expect(main).toHaveAttribute('data-route-state', 'settled', { timeout: remaining() });
    if (scope === 'screen')
      await expect(main).toHaveAttribute('aria-busy', 'false', { timeout: remaining() });
    await expect(landmark).toBeVisible({ timeout: remaining() });
  });
}

/** For address-only behavior: external identity pages, anchors and prevented navigation. */
export async function expectAddress(page: Page, url: string | RegExp) {
  await expect(page).toHaveURL(url, { timeout: transitionTimeout });
}

/** Scope this to the editor whose acknowledged save permits the next action. */
export async function expectSaved(editor: Locator | Page) {
  await test.step('Editor save acknowledged', async () => {
    await expect
      .poll(
        () =>
          editor
            .locator('[data-save-state]:visible')
            .evaluateAll(
              (elements) =>
                elements.length > 0 &&
                elements.every((element) => element.getAttribute('data-save-state') === 'saved'),
            ),
        {
          timeout: transitionTimeout,
          message: 'Every visible editor in this scope must acknowledge its latest changes',
        },
      )
      .toBe(true);
  });
}

export async function openPopup(trigger: Locator, popup: Locator) {
  await trigger.click();
  await expect(trigger).toHaveAttribute('aria-expanded', 'true', { timeout: transitionTimeout });
  await expect(await controlledPopup(trigger, popup)).toBeVisible({ timeout: transitionTimeout });
}

export async function closePopup(trigger: Locator, popup: Locator) {
  const controlled = await controlledPopup(trigger, popup);
  await controlled.press('Escape');
  await expect(controlled).toBeHidden({ timeout: transitionTimeout });
  await expect(trigger).toHaveAttribute('aria-expanded', 'false', { timeout: transitionTimeout });
}

/** Wait for selection and popup dismissal before another overlay handles input. */
export async function chooseOption(trigger: Locator, option: Locator) {
  const controlled = await controlledPopup(trigger);
  await controlled.getByRole('option').and(option).click();
  await expect(controlled).toBeHidden({ timeout: transitionTimeout });
  await expect(trigger).toHaveAttribute('aria-expanded', 'false', { timeout: transitionTimeout });
}

async function controlledPopup(trigger: Locator, popup?: Locator) {
  await expect(trigger).toHaveAttribute('aria-controls', /\S+/, { timeout: transitionTimeout });
  const id = await trigger.getAttribute('aria-controls');
  // A previous popup can remain visible during its exit animation.
  const controlled = trigger.page().locator(`[id=${JSON.stringify(id)}]`);
  return popup ? popup.and(controlled) : controlled;
}
