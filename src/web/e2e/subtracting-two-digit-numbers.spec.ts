// specs/095: subtracting two-digit numbers, against the real service and the built app.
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
  return { a: Number(a), b: Number(b), x: Number(a) - Number(b), ones: Number(b) % 10 };
}

test("1. practice is judged by the service, and forgetting the ones is named", async ({ page }) => {
  await page.goto("/practice/numbers.subtracting-two-digit-numbers");
  const { b, x, ones } = await numbers(page);
  await check(page, String(x + ones));
  await expect(page.getByTestId("result")).toContainText(`Ta bort både tierne og enerne i ${b}.`);
  await check(page, String(x + 10));
  await expect(page.getByTestId("result")).toContainText("Du er 10 unna.");
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help jumps back, and gives the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.subtracting-two-digit-numbers");
  const { a, b, x, ones } = await numbers(page); // the first family always has enough ones, so there are two jumps
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 2; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 2`);
    await expect(panel.getByTestId("jump-by")).toHaveCount(i + 1);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 1 ? 1 : 0);
  }
  await expect(panel.locator(".mkx-cuboid__working")).toHaveText([`${a} − ${b - ones} = ${x + ones}`, `${x + ones} − ${ones} = ${x}`]);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.subtracting-two-digit-numbers", 4, async () => String((await numbers(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "subtracting-two-digit-numbers", lang, 3));
