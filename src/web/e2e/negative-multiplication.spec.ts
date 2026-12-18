// specs/021: multiplying and dividing negative numbers, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The numbers of the question on screen, from its words alone: "minus 3" is −3. */
async function numbers(page: Page): Promise<number[]> {
  const spoken = (await page.getByTestId("prompt-spoken").textContent()) ?? "";
  return [...spoken.matchAll(/(minus |negative )?(\d+)/g)].map((m) => (m[1] ? -1 : 1) * Number(m[2]));
}

async function solve(page: Page): Promise<number> {
  const form = await page.getByTestId("prompt").getAttribute("data-form");
  const [a = 0, b = 1] = await numbers(page);
  return form === "signed-quotient" ? a / b : a * b;
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

test("1. practice is judged by the service, with a minus sign typed in the answer", async ({ page }) => {
  await page.goto("/practice/numbers.integer-operations");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "signed-product");
  await expect(page.getByTestId("answer")).toHaveAttribute("inputmode", "text");
  const answer = await solve(page);
  await check(page, String(-answer));
  await expect(page.getByTestId("result")).toContainText("Se på fortegnet.");
  await check(page, String(answer));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help counts the pattern of products down, and writes the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.integer-operations");
  const answer = await solve(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await expect(panel.getByTestId("pattern-asked").or(panel.getByTestId("signed-question"))).toContainText("?");
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
  }
  await expect(panel.getByTestId("pattern-asked")).toContainText(`= ${String(answer).replace("-", "−")}`);
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.integer-operations.check");
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av 4`);
    await page.getByTestId("answer").fill(String(await solve(page)));
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
});

test("4. the lesson's figures fit a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/multiplying-negative-numbers");
  await expect(page.getByTestId("sign-pattern").first()).toBeVisible();
  for (const next of await page.getByTestId("step-visual-next").all()) {
    await next.click();
    await next.click();
  }
  await expect(page.getByTestId("sign-rule")).toBeVisible();
  // The table fits its own column, whatever the fonts make of its words.
  expect(await page.getByTestId("sign-rule").evaluate((table) => table.getBoundingClientRect().width - (table.parentElement?.clientWidth ?? 0))).toBeLessThanOrEqual(0);
  expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
});
