// specs/106: units of area, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

const SIDES = ["mm", "cm", "dm", "m"];

/** The area on screen: how many, how many steps down to the unit asked for, and the answer. */
async function area(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("Gjør om");
  const [, amount, from, to] = /Gjør om ([\d\s]+)\s([mcd]?m)² til ([mcd]?m)²/.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? [];
  const a = Number(amount?.replace(/\s/g, ""));
  const steps = SIDES.indexOf(from ?? "") - SIDES.indexOf(to ?? "");
  return { a, steps, x: Math.round(a * 100 ** steps) };
}

test("1. practice is judged by the service, and the factor for lengths is named", async ({ page }) => {
  await page.goto("/practice/geometry.area-units");
  const { a, steps, x } = await area(page);
  await check(page, String(Math.round(a * 10 ** steps)));
  await expect(page.getByTestId("result")).toContainText("Slik regner du om lengder.");
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help splits the square, and names the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/geometry.area-units");
  const { x } = await area(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.locator(".mkx-cuboid__working")).toHaveCount([0, 1, 3][i] ?? 0);
    await expect(panel.getByTestId("area-unit-grid")).toHaveCount(i === 0 ? 0 : 1);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.locator(".mkx-cuboid__working").last()).toContainText(`= ${x}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "geometry.area-units", 4, async () => String((await area(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "area-units", lang, 3));
