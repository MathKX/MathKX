// specs/094: adding two-digit numbers, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The numbers on screen. */
async function numbers(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("+");
  const [, a, b] = /(\d+)\s*\+\s*(\d+)/.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? [];
  const ones = (Number(a) % 10) + (Number(b) % 10);
  return { a: Number(a), b: Number(b), x: Number(a) + Number(b), ones, tens: Number(a) + Number(b) - ones };
}

test("1. practice is judged by the service, and leaving out the ones is named", async ({ page }) => {
  await page.goto("/practice/numbers.adding-two-digit-numbers");
  const { x, ones } = await numbers(page);
  await check(page, String(ones));
  await expect(page.getByTestId("result")).toContainText("Du har ikke fått med alt.");
  await check(page, String(x + 1));
  await expect(page.getByTestId("result")).toContainText("Du er én unna.");
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help adds the tens and the ones, and gives the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.adding-two-digit-numbers");
  const { a, b, x, tens, ones } = await numbers(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.locator(".mkx-cuboid__working")).toHaveCount(i + 1);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.locator(".mkx-cuboid__total")).toHaveText(`${tens} + ${ones} = ${x}`);
  await expect(panel.getByTestId("blocks-ten")).toHaveCount(tens / 10);
  await expect(panel.getByTestId("blocks-one")).toHaveCount((a % 10) + (b % 10));
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.adding-two-digit-numbers", 4, async () => String((await numbers(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "adding-two-digit-numbers", lang, 3));
