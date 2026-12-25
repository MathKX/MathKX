import { expect, type Locator, type Page } from "@playwright/test";

/**
 * Goes one step on in the help and waits until the step has come from the service. A click made while a step is still on
 * its way does nothing, so a test that clicks twice in a row may be left a step behind.
 */
export async function nextStep(within: Page | Locator) {
  const text = within.getByTestId("help-step-text");
  const before = (await text.count()) > 0 ? ((await text.textContent()) ?? "") : null;
  await within.getByTestId("help-next").click();
  // Every step's text begins with its number, so no two are alike.
  if (before === null) await expect(text).toBeVisible();
  else await expect(text).not.toHaveText(before);
}

/** Pins the next 8-byte crypto.getRandomValues calls (the app's newSeed) to these seeds; nothing in the app changes. */
export async function pinSeeds(page: Page, seeds: string[]) {
  await page.addInitScript((queue: string[]) => {
    const original = crypto.getRandomValues.bind(crypto);
    crypto.getRandomValues = (<T extends ArrayBufferView | null>(array: T): T => {
      const next = array instanceof Uint8Array && array.length === 8 ? queue.shift() : undefined;
      if (next === undefined || !(array instanceof Uint8Array)) return original(array as never) as T;
      let value = BigInt(next);
      for (let i = 7; i >= 0; i--) {
        array[i] = Number(value & 0xffn);
        value >>= 8n;
      }
      return array;
    }) as typeof crypto.getRandomValues;
  }, seeds);
}
