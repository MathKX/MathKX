// specs/093: subtraction within 20, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The numbers on screen. */
async function numbers(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("−");
  const [, a, b] = /(\d+)\s*−\s*(\d+)/.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? [];
  return { a: Number(a), b: Number(b), x: Number(a) - Number(b) };
}

test("1. practice is judged by the service, and adding is named", async ({ page }) => {
  await page.goto("/practice/numbers.subtraction-within-20");
  const { a, b, x } = await numbers(page);
  await check(page, String(a + b));
  await expect(page.getByTestId("result")).toContainText("Du har lagt sammen.");
  await check(page, String(x + 1));
  await expect(page.getByTestId("result")).toContainText("Du er én unna.");
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help crosses out the counters, and gives the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.subtraction-within-20");
  const { a, b, x } = await numbers(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("take-away-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("counter-gone")).toHaveCount(b);
  await expect(panel.getByTestId("counter-left")).toHaveCount(x);
  await expect(panel.getByTestId("take-away-solved")).toHaveText(`${a} − ${b} = ${x}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.subtraction-within-20", 4, async () => String((await numbers(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "subtraction-within-20", lang, 3));
