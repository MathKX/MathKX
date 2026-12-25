// specs/099: sides of similar triangles, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep, pinSeeds } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The sides on screen: two of the first triangle, and the one of the second that matches the first of them. */
async function sides(page: Page) {
  const figure = page.getByTestId("prompt").getByTestId("similar-figure");
  await expect(figure).toBeVisible();
  const [a, b, c] = ((await figure.getAttribute("data-values")) ?? "").split(" ").map(Number) as [number, number, number];
  return { a, b, c, x: (b * c) / a };
}

test("1. practice is judged by the service, and adding is named", async ({ page }) => {
  // 3, 5, and 12: in some questions the copied side is also what dividing gives, and that is named first.
  await pinSeeds(page, ["9"]);
  await page.goto("/practice/geometry.similar-triangles");
  const { a, b, c, x } = await sides(page);
  expect([a, b, c]).toEqual([3, 5, 12]);
  await check(page, String(b + c - a));
  await expect(page.getByTestId("result")).toContainText("forskjellen er like stor");
  await check(page, String(c));
  await expect(page.getByTestId("result")).toContainText("Den siden er allerede oppgitt.");
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help marks the pair, and gives the side on its last step only", async ({ page }) => {
  await page.goto("/practice/geometry.similar-triangles");
  const { b, x } = await sides(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("similar-marked")).toHaveCount(2);
    await expect(panel.locator(".mkx-cuboid__working")).toHaveCount(i);
    await expect(panel.getByTestId("similar-length").last()).toHaveText(i === 2 ? `${x} cm` : "?");
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.locator(".mkx-cuboid__total")).toHaveText(`${b} · ${x / b} = ${x}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "geometry.similar-triangles", 4, async () => String((await sides(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "similar-triangles", lang, 3));
