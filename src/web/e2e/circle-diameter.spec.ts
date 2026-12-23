// specs/078: a circle's diameter or radius from its circumference, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The length asked for on screen, worked out from the circumference written there. */
async function asked(page: Page) {
  const figure = page.getByTestId("prompt").getByTestId("circle-figure");
  await expect(figure).toBeVisible();
  const around = Number(((await figure.getAttribute("data-around")) ?? "").replace(" cm", "").replace(",", "."));
  return Math.round(around / 3.14) / ((await figure.getAttribute("data-values"))?.startsWith("radius") ? 2 : 1);
}

test("1. practice is judged by the service, and half the diameter is named", async ({ page }) => {
  await page.goto("/practice/geometry.circle-diameter");
  const length = await asked(page);
  await check(page, String(length / 2).replace(".", ","));
  await expect(page.getByTestId("result")).toContainText("blandet diameteren og radien");
  await check(page, String(length));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help divides the circumference, and gives the diameter on its last step only", async ({ page }) => {
  await page.goto("/practice/geometry.circle-diameter");
  const length = await asked(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("circle-measure-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("circle-measure-solved")).toContainText(`= ${length}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) => takeCheck(page, "geometry.circle-diameter", 4, async () => String(await asked(page))));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "circle-diameter", lang, 2));
