// specs/079: the volume of a cylinder, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck, written } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The radius and the height of the cylinder on screen. */
async function sizes(page: Page): Promise<[number, number]> {
  const figure = page.getByTestId("prompt").getByTestId("cylinder-figure");
  await expect(figure).toBeVisible();
  const [given, length, height] = ((await figure.getAttribute("data-values")) ?? "").split(" ");
  return [Number(length) / (given === "radius" ? 1 : 2), Number(height)];
}

test("1. practice is judged by the service, and the area of the bottom is named", async ({ page }) => {
  await page.goto("/practice/geometry.cylinder-volume");
  const [r, h] = await sizes(page);
  await check(page, written(314 * r * r));
  await expect(page.getByTestId("result")).toContainText("er arealet av bunnen");
  await check(page, written(314 * r * r * h));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help marks the bottom layer, and gives the volume on its last step only", async ({ page }) => {
  await page.goto("/practice/geometry.cylinder-volume");
  const [, h] = await sizes(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("cylinder-layer")).toHaveCount(i > 0 ? 1 : 0);
    await expect(panel.getByTestId("cylinder-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("cylinder-solved")).toContainText(` · ${h} =`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "geometry.cylinder-volume", 4, async () => {
    const [r, h] = await sizes(page);
    return written(314 * r * r * h);
  }));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "cylinder-volume", lang, 2));
