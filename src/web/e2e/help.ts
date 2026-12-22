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
