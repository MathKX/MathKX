// specs/100: multiplying two two-digit numbers, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The numbers on screen, and the four parts they make. */
async function numbers(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("·");
  const [, a, b] = (/(\d+)\s*·\s*(\d+)/.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? []).map(Number) as [number, number, number];
  const [m, n, k, l] = [a - (a % 10), a % 10, b - (b % 10), b % 10];
  return { x: a * b, parts: [m * k, n * k, m * l, n * l] as const };
}

test("1. practice is judged by the service, and leaving out two parts is named", async ({ page }) => {
  await page.goto("/practice/numbers.two-digit-times-two-digit");
  const { x, parts } = await numbers(page);
  await check(page, String(parts[0] + parts[3]));
  await expect(page.getByTestId("result")).toContainText("Du har ganget tierne med tierne og enerne med enerne.");
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help fills in the four parts, and gives the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.two-digit-times-two-digit");
  const { x, parts } = await numbers(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 4; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 4`);
    await expect(panel.getByTestId("grid-part")).toHaveCount(Math.min(2 * i, 4));
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 3 ? 1 : 0);
  }
  await expect(panel.getByTestId("grid-part")).toHaveText(parts.map(String));
  await expect(panel.getByTestId("four-parts-sum")).toHaveText(`${parts.join(" + ")} = ${x}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.two-digit-times-two-digit", 4, async () => String((await numbers(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "two-digit-times-two-digit", lang, 2));
