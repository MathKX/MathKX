// specs/081: the speed from a distance and a time, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The distance and the hours of the question on screen. */
async function drive(page: Page): Promise<[number, number]> {
  await expect(page.getByTestId("prompt")).toContainText("Hva er farten i gjennomsnitt?");
  const [, a, t] = /kjører (\d+) km på ([\d,]+) timer/.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? [];
  return [Number(a), Number(t?.replace(",", "."))];
}

test("1. practice is judged by the service, and a multiplication is named", async ({ page }) => {
  await page.goto("/practice/numbers.travel-speed");
  const [a, t] = await drive(page);
  await check(page, String(a * t).replace(".", ","));
  await expect(page.getByTestId("result")).toContainText("Du har ganget strekningen med timene");
  await check(page, `${a / t} km/t`);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help shows the hours, and gives the speed on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.travel-speed");
  const [a, t] = await drive(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("travel-speed-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("travel-km").first()).toHaveText(`${a / t}km`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.travel-speed", 4, async () => {
    const [a, t] = await drive(page);
    return String(a / t);
  }));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "travel-speed", lang, 2));
