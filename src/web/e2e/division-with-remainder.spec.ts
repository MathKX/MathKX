// specs/097: division with a remainder, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The numbers on screen. */
async function numbers(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("resten");
  const [, a, b] = /(\d+)\s*:\s*(\d+)/.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? [];
  const x = Number(a) % Number(b);
  return { a: Number(a), b: Number(b), x, used: Number(a) - x, groups: (Number(a) - x) / Number(b) };
}

test("1. practice is judged by the service, and the number of groups is named", async ({ page }) => {
  await page.goto("/practice/numbers.division-with-remainder");
  const { a, x, groups } = await numbers(page);
  await check(page, String(groups));
  await expect(page.getByTestId("result")).toContainText("Det er hvor mange hele grupper du får.");
  await check(page, String(a));
  await expect(page.getByTestId("result")).toContainText("Så mye kan ikke være til overs.");
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help marks off the groups, and gives the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.division-with-remainder");
  const { a, x, used, groups } = await numbers(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("remainder-group")).toHaveCount(i === 0 ? 0 : groups);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.locator(".mkx-cuboid__total")).toHaveText(`${a} − ${used} = ${x}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.division-with-remainder", 4, async () => String((await numbers(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "division-with-remainder", lang, 3));
