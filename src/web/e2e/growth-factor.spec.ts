// specs/090: the growth factor of a change in percent, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The change on screen, and what there is after it in percent. */
async function question(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("Hva er vekstfaktoren?");
  const [, way, digits] = /En pris går (opp|ned) med (\d+)\s%/.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? [];
  const change = Number(digits);
  return { change, after: way === "ned" ? 100 - change : 100 + change };
}
const decimal = (hundredths: number) => String(hundredths / 100).replace(".", ",");

test("1. practice is judged by the service, and the change alone is named", async ({ page }) => {
  await page.goto("/practice/numbers.growth-factors");
  const { change, after } = await question(page);
  await check(page, decimal(change));
  await expect(page.getByTestId("result")).toContainText("Det er bare endringen");
  await check(page, String(after));
  await expect(page.getByTestId("result")).toContainText("så del på 100");
  await check(page, decimal(after));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help finds the new percent, and the factor on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.growth-factors");
  const { after } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("growth-bar")).toHaveCount(i === 0 ? 1 : 2);
    await expect(panel.getByTestId("growth-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("growth-solved")).toContainText(`${after} : 100 = ${decimal(after)}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.growth-factors", 4, async () => decimal((await question(page)).after)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "growth-factors", lang, 3));
