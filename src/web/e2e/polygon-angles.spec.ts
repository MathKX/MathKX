// specs/102: the angles of a polygon, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The number of sides in the question on screen, and its answer in degrees. */
async function polygon(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("Hvor mange grader");
  const text = (await page.getByTestId("prompt").textContent()) ?? "";
  const a = Number(/(\d+) side/.exec(text)?.[1]);
  const known = /unntatt én er (\d+)/.exec(text)?.[1];
  const sum = (a - 2) * 180;
  return { a, sum, x: known ? sum - Number(known) : text.includes("like store") ? sum / a : sum };
}

test("1. practice is judged by the service, and counting the sides is named", async ({ page }) => {
  await page.goto("/practice/geometry.polygon-angles");
  const { a, x } = await polygon(page);
  await check(page, String(a * 180));
  await expect(page.getByTestId("result")).toContainText(`hvis du regner med ${a} trekanter.`);
  await check(page, `${x}°`);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help splits the polygon, and gives the sum on its last step only", async ({ page }) => {
  await page.goto("/practice/geometry.polygon-angles");
  const { a, x } = await polygon(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 2; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 2`);
    await expect(panel.getByTestId("polygon-line")).toHaveCount(a - 3);
    await expect(panel.locator(".mkx-cuboid__working")).toHaveCount(i);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i);
  }
  await expect(panel.locator(".mkx-cuboid__total")).toHaveText(`${a - 2} · 180° = ${x}°`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "geometry.polygon-angles", 4, async () => String((await polygon(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "polygon-angles", lang, 3));
