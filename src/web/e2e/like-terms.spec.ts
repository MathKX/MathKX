// specs/087: collecting like terms, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The numbers in the question on screen, with the last negative when it is subtracted, and the answer. */
async function terms(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("Trekk sammen");
  const [, first, constant, sign, last] = /(\d+)x \+ (\d+) ([+−]) (\d+)x = /.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? [];
  const [a, b, c] = [Number(first), Number(constant), sign === "−" ? -Number(last) : Number(last)];
  return { a, b, c, x: a + c };
}

test("1. practice is judged by the service, and counting the number without x is named", async ({ page }) => {
  await page.goto("/practice/algebra.like-terms");
  const { b, c, x } = await terms(page);
  expect(c).toBeGreaterThan(0); // the first family adds
  await check(page, String(x + b));
  await expect(page.getByTestId("result")).toContainText("Du har regnet med tallet uten x også.");
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help puts the terms with x together, and gives the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/algebra.like-terms");
  const { a, b, c, x } = await terms(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("like-terms-row").nth(1)).toHaveAttribute("data-row", i === 0 ? "constant" : "last");
    await expect(panel.getByTestId("like-terms-kept")).toHaveCount(i === 2 ? x : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("like-terms-solved")).toContainText(`${a}x + ${b} + ${c}x = ${x}x + ${b}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "algebra.like-terms", 4, async () => String((await terms(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "like-terms", lang, 3));
