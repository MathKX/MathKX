// specs/089: a number outside brackets, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The numbers in the expression on screen, with their signs, and the answer. */
async function expression(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("utenfor en parentes");
  const [, first, sign, last] = /: (\d+)x\s([+−])\s(\d+)\./.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? [];
  const [a, n] = [Number(first), Number(last)];
  let x = Math.min(a, n);
  while (a % x || n % x) x--;
  return { a, sign, n, x };
}

test("1. practice is judged by the service, and a number that goes into one term only is named", async ({ page }) => {
  await page.goto("/practice/algebra.factorizing");
  const { a, x } = await expression(page);
  await check(page, String(a));
  await expect(page.getByTestId("result")).toContainText(`${a} går bare opp i ett av tallene.`);
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help lists the factors of both numbers, and marks the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/algebra.factorizing");
  const { a, sign, n, x } = await expression(page);
  expect([2, 3]).toContain(x); // the first family
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("common-list")).toHaveCount(i === 0 ? 0 : 2);
    await expect(panel.getByTestId("common-answer")).toHaveCount(i === 2 ? 2 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("factor-box-solved")).toContainText(`${a}x ${sign} ${n} = ${x}(${a / x}x ${sign} ${n / x})`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "algebra.factorizing", 4, async () => String((await expression(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "factorizing", lang, 3));
