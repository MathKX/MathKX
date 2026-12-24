// specs/103: a speed in another unit, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The speed on screen, and the answer. */
async function speed(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("Farten er");
  const [, a, unit] = /Farten er (\d+) (m\/s|km\/t)/.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? [];
  const x = unit === "km/t" ? (Number(a) * 10) / 36 : (Number(a) * 36) / 10;
  return { a: Number(a), x: String(x).replace(".", ",") };
}

test("1. practice is judged by the service, and using 3 for 3.6 is named", async ({ page }) => {
  await page.goto("/practice/numbers.speed-units");
  const { a, x } = await speed(page);
  await check(page, String(a * 3));
  await expect(page.getByTestId("result")).toContainText("hvis du regner med 3 eller 4.");
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help finds the metres in an hour, and the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.speed-units");
  const { x } = await speed(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.locator(".mkx-cuboid__working")).toHaveCount(i + 1);
    await expect(panel.getByTestId("speed-row-asked")).toContainText(i === 2 ? `${x} km` : "? km");
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.speed-units", 4, async () => (await speed(page)).x));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "speed-units", lang, 2));
