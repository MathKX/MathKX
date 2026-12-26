// specs/107: the volume of a pyramid, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The pyramid on screen: the length and width of its base, its height, and its volume. */
async function pyramid(page: Page) {
  const figure = page.getByTestId("prompt").getByTestId("pyramid-figure");
  await expect(figure).toBeVisible();
  const [a, b, c] = ((await figure.getAttribute("data-sides")) ?? "").split(" ").map(Number) as [number, number, number];
  return { a, b, c, x: (a * b * c) / 3 };
}

test("1. practice is judged by the service, and the whole box is named", async ({ page }) => {
  await page.goto("/practice/geometry.pyramid-volume");
  const { a, b, c, x } = await pyramid(page);
  await check(page, String(a * b * c));
  await expect(page.getByTestId("result")).toContainText("Det er volumet av en boks med samme grunnflate og høyde.");
  await check(page, `${x} cm³`);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help draws the box, and names the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/geometry.pyramid-volume");
  const { x } = await pyramid(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.locator(".mkx-cuboid__working")).toHaveCount(i + 1);
    await expect(panel.getByTestId("pyramid-base")).toHaveCount(1);
    await expect(panel.getByTestId("pyramid-box")).toHaveCount(i === 0 ? 0 : 1);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.locator(".mkx-cuboid__working").last()).toContainText(`= ${x}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "geometry.pyramid-volume", 4, async () => String((await pyramid(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "pyramid-volume", lang, 3));
