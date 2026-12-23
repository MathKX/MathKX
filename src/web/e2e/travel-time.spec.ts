// specs/080: the time from a distance and a speed, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The distance and the speed of the question on screen. */
async function drive(page: Page): Promise<[number, number]> {
  await expect(page.getByTestId("prompt")).toContainText("Hvor mange timer");
  const [, a, b] = /skal kjøre (\d+) km\. Farten er (\d+) km\/t/.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? [];
  return [Number(a), Number(b)];
}

test("1. practice is judged by the service, and a multiplication is named", async ({ page }) => {
  await page.goto("/practice/numbers.travel-time");
  const [a, b] = await drive(page);
  await check(page, String(a * b));
  await expect(page.getByTestId("result")).toContainText("Du har ganget strekningen med farten");
  await check(page, String(a / b).replace(".", ","));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help marks the first hour, and gives the time on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.travel-time");
  const [a, b] = await drive(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("travel-hour")).toHaveCount([0, 1, Math.floor(a / b)][i] ?? 0);
    await expect(panel.getByTestId("travel-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.travel-time", 4, async () => {
    const [a, b] = await drive(page);
    return String(a / b).replace(".", ",");
  }));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "travel-time", lang, 2));
