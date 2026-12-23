// specs/088: expanding brackets, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The numbers in the question on screen, with their signs, and the answer. */
async function brackets(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("Gang inn i parentesen");
  const [, minus, factor, before, sign, last] = /: (−?)(\d+)\((\d*)x\s([+−])\s(\d+)\)\./.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? [];
  const [a, c] = [minus ? -Number(factor) : Number(factor), sign === "−" ? -Number(last) : Number(last)];
  return { a, b: Number(before || 1), c, x: a * c };
}

test("1. practice is judged by the service, and multiplying the first term only is named", async ({ page }) => {
  await page.goto("/practice/algebra.expanding-brackets");
  const { c, x } = await brackets(page);
  await check(page, String(c));
  await expect(page.getByTestId("result")).toContainText("Du har ikke ganget det siste leddet.");
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help multiplies one term at a time, and gives the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/algebra.expanding-brackets");
  const { a, b, c, x } = await brackets(page);
  expect([b, a > 0, c > 0]).toEqual([1, true, true]); // the first family
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("bracket-box-cell")).toHaveCount(i);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("bracket-box-solved")).toContainText(`${a}(x + ${c}) = ${a}x + ${x}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "algebra.expanding-brackets", 4, async () => String((await brackets(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "expanding-brackets", lang, 3));
