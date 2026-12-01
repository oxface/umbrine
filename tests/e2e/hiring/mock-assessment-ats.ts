import type { components } from '../../../packages/api-client/src/generated/api';
import { hiringOrigin } from '../environment';
import { expect, type Page } from '../fixtures';

export async function prepareMockAssessmentRecord(ats: Page, reference: string) {
  await ats.setContent(`
    <main>
      <h1>Local candidate application</h1>
      <p>Application <strong id="application"></strong></p>
      <form>
        <label>Assessment notes <textarea required></textarea></label>
        <button>Save assessment</button>
      </form>
      <ul aria-label="Candidate reviews"></ul>
    </main>
    <script>
      document.querySelector('form').addEventListener('submit', (event) => {
        event.preventDefault();
        const note = document.querySelector('textarea');
        const review = document.createElement('li');
        review.textContent = note.value;
        document.querySelector('ul').append(review);
        note.value = '';
      });
    </script>
  `);
  await ats.locator('#application').evaluate((label, value) => {
    label.textContent = value;
  }, reference);
  await expect(ats.getByText(reference, { exact: true })).toBeVisible();
}

export async function copyPublishedAssessment(
  source: Page,
  ats: Page,
  candidate: string,
  summary: string,
) {
  await source.context().grantPermissions(['clipboard-read', 'clipboard-write'], {
    origin: hiringOrigin,
  });
  await source.bringToFront();
  const report = source.getByRole('region', { name: 'Published assessment', exact: true });
  await report.getByRole('button', { name: 'Copy assessment', exact: true }).click();
  await expect(report.getByRole('button', { name: 'Copied', exact: true })).toBeVisible();
  const session = await source.request.get(`${hiringOrigin}/api/session`);
  await expect(session).toBeOK();
  const account: components['schemas']['SessionResponse'] = await session.json();
  const copied = await source.evaluate(() => navigator.clipboard.readText());
  expect(copied).toContain(candidate);
  expect(copied).toContain(account.user.displayName);
  expect(copied).toContain('Overall recommendation: Yes');
  expect(copied).toContain('Revision 1');
  expect(copied).toContain(summary);

  await ats.getByRole('textbox', { name: 'Assessment notes' }).fill(copied);
  await ats.getByRole('button', { name: 'Save assessment', exact: true }).click();
  await expect(ats.getByRole('listitem').last()).toContainText(summary);
}
