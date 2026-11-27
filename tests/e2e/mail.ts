import { mailOrigin } from './environment';
import { expect, type Page } from '@playwright/test';

export async function readMail(
  page: Page,
  recipient: string,
  subject: RegExp,
  textIncludes?: string,
) {
  let found: { Text: string } | undefined;
  await expect
    .poll(
      async () => {
        const response = await page.request.get(`${mailOrigin}/api/v1/messages`);
        const mailbox: { messages: { ID: string; Subject: string; To: { Address: string }[] }[] } =
          await response.json();
        for (const entry of mailbox.messages) {
          if (!subject.test(entry.Subject) || !entry.To.some((to) => to.Address === recipient))
            continue;

          const message: { Text: string } = await (
            await page.request.get(`${mailOrigin}/api/v1/message/${entry.ID}`)
          ).json();
          if (!textIncludes || message.Text.includes(textIncludes)) {
            found = message;
            return true;
          }
        }

        return false;
      },
      { message: `Mailpit must receive ${subject} for the intended recipient`, timeout: 15_000 },
    )
    .toBe(true);
  return found!;
}
