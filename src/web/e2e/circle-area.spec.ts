// specs/077: the area of a circle, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck, written } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The radius of the circle on screen. */
async function radius(page: Page) {
  const figure = page.getByTestId("prompt").getByTestId("circle-figure");
  await expect(figure).toBeVisible();
  const [given, length] = ((await figure.getAttribute("data-values")) ?? "").split(" ");
  return Number(length) / (given === "radius" ? 1 : 2);
}

test("1. practice is judged by the service, and the circumference is named", async ({ page }) => {
  await page.goto("/practice/geometry.circle-area");
  const r = await radius(page);
  await check(page, written(628 * r));
  await expect(page.getByTestId("result")).toContainText("centimeter omkretsen er");
  await check(page, written(314 * r * r));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help lays the pieces side by side, and gives the area on its last step only", async ({ page }) => {
  await page.goto("/practice/geometry.circle-area");
  const r = await radius(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("circle-piece")).toHaveCount(i > 0 ? 16 : 0);
    await expect(panel.getByTestId("circle-area-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("circle-area-solved")).toContainText(` · ${r} =`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "geometry.circle-area", 4, async () => written(314 * (await radius(page)) ** 2)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "circle-area", lang, 2));
