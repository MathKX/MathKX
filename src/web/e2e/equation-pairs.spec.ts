// specs/092: two equations with two unknowns, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The equations on screen, and both unknowns. */
async function equations(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("begge likningene stemmer");
  const text = ((await page.getByTestId("prompt").textContent()) ?? "").replaceAll("\u00a0", " ");
  const [, first, c, second, sign, d] = /(\d*)x \+ y = (\d+) og (\d*)x ([+−]) y = (\d+)\./.exec(text) ?? [];
  const [a, b] = [Number(first || 1), Number(second || 1) * (sign === "−" ? -1 : 1)];
  const total = sign === "−" ? Number(c) + Number(d) : Number(c) - Number(d);
  const x = total / (a - b);
  return { count: a - b, total, x, y: Number(c) - a * x };
}

test("1. practice is judged by the service, and y in place of x is named", async ({ page }) => {
  await page.goto("/practice/algebra.equation-pairs");
  const { total, x, y } = await equations(page);
  await check(page, String(y));
  await expect(page.getByTestId("result")).toContainText("Det er y.");
  await check(page, String(total));
  await expect(page.getByTestId("result")).toContainText("Del på hvor mange");
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help makes y go away, and gives x on its last step only", async ({ page }) => {
  await page.goto("/practice/algebra.equation-pairs");
  const { count, total, x } = await equations(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("equation-pair-crossed")).toHaveCount(i === 0 ? 0 : 2);
    await expect(panel.getByTestId("equation-pair-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("equation-pair-row").nth(2)).toHaveText(`${count}x=${total}`);
  await expect(panel.getByTestId("equation-pair-solved")).toHaveText(`x = ${x}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "algebra.equation-pairs", 4, async () => String((await equations(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "equation-pairs", lang, 3));
