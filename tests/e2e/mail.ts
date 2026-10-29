import { mailOrigin } from './environment';
import { expect, type Page } from '@playwright/test';

export async function readMail(page: Page, recipient: string, subject: RegExp) {
  let id: string | undefined;
  await expect
    .poll(
      async () => {
        const response = await page.request.get(`${mailOrigin}/api/v1/messages`);
        const mailbox: { messages: { ID: string; Subject: string; To: { Address: string }[] }[] } =
          await response.json();
        id = mailbox.messages.find(
          (message) =>
            subject.test(message.Subject) && message.To.some((to) => to.Address === recipient),
        )?.ID;
        return id;
      },
      { message: `Mailpit must receive ${subject} for the intended recipient`, timeout: 15_000 },
    )
    .toBeTruthy();
  const message: { Text: string } = await (
    await page.request.get(`${mailOrigin}/api/v1/message/${id}`)
  ).json();
  return message;
}
