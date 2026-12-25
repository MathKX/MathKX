// specs/098: dividing larger numbers, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The numbers on screen. */
async function numbers(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText(":");
  const [, a, b] = /(\d+)\s*:\s*(\d+)/.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? [];
  const x = Number(a) / Number(b);
  return { a: Number(a), b: Number(b), x, tens: x - (x % 10), ones: x % 10 };
}

test("1. practice is judged by the service, and multiplying is named", async ({ page }) => {
  await page.goto("/practice/numbers.dividing-larger-numbers");
  const { a, b, x, tens } = await numbers(page);
  await check(page, String(a * b));
  await expect(page.getByTestId("result")).toContainText("Du har ganget.");
  await check(page, String(tens));
  await expect(page.getByTestId("result")).toContainText("Det er bare en del av svaret.");
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help splits the number, and gives the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.dividing-larger-numbers");
  const { b, x, tens, ones } = await numbers(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 4; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 4`);
    await expect(panel.locator(".mkx-cuboid__working")).toHaveCount(i);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 3 ? 1 : 0);
  }
  await expect(panel.getByTestId("split-part")).toHaveText([String(tens * b), String(ones * b)]);
  await expect(panel.getByTestId("split-length")).toHaveText([String(tens), String(ones)]);
  await expect(panel.locator(".mkx-cuboid__total")).toHaveText(`${tens} + ${ones} = ${x}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.dividing-larger-numbers", 4, async () => String((await numbers(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "dividing-larger-numbers", lang, 3));
