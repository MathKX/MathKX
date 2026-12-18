// specs/018: area and perimeter, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

const spoken = async (page: Page) => (await page.getByTestId("prompt-spoken").textContent()) ?? "";
const numbers = (text: string) => (text.match(/\d+/g) ?? []).map(Number);

/** The answer to the question on screen, worked out from its words alone. */
async function solve(page: Page): Promise<number> {
  const form = await page.getByTestId("prompt").getAttribute("data-form");
  // The side of a square is 1 is no number of the figure's.
  const [a = 0, b = 0, c = 0, d = 0] = numbers((await spoken(page)).replace(/(siden i en rute er|the side of a square is) 1/i, ""));
  if (form === "l-area") return a * b - c * d;
  if (form === "grid-area" || form === "side-area") return a * b;
  return 2 * (a + b);
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

test("1. each skill's practice is judged by the service", async ({ page }) => {
  for (const [skill, form] of [["geometry.perimeter", "grid-perimeter"], ["geometry.area", "grid-area"], ["geometry.area-perimeter", "l-area"]] as const) {
    await page.goto(`/practice/${skill}`);
    await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", form);
    await check(page, "999");
    await expect(page.getByTestId("result")).toHaveAttribute("data-status", "incorrect");
    await check(page, String(await solve(page)));
    await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
  }
});

test("2. a grid shows as many squares as the question says, and hides them from a screen reader", async ({ page }) => {
  await page.goto("/practice/geometry.area");
  const figure = page.getByTestId("prompt").getByTestId("grid-rectangle");
  await expect(figure).toHaveAttribute("aria-hidden", "true");
  await expect(figure.locator(".mkx-shape__square")).toHaveCount(await solve(page));
});

test("3. the explorers change the rectangle one square at a time, and the controls stay in place", async ({ page }) => {
  await page.goto("/lessons/perimeter");
  const explorer = page.getByTestId("perimeter-explorer");
  /** How far the controls stand below the top of the explorer, wherever the page is scrolled. */
  const offset = async () => ((await explorer.getByTestId("rectangle-wider").boundingBox())?.y ?? 0) - ((await explorer.boundingBox())?.y ?? 0);
  const before = await offset();
  await explorer.getByTestId("rectangle-wider").click();
  await explorer.getByTestId("rectangle-taller").click();
  await expect(explorer).toHaveAttribute("data-width", "5");
  await expect(explorer).toHaveAttribute("data-height", "4");
  await expect(explorer).toContainText("5 + 4 + 5 + 4 = 18");
  expect(await offset()).toBe(before);

  await page.goto("/lessons/area");
  const area = page.getByTestId("area-explorer");
  await area.getByTestId("rectangle-lower").click();
  await expect(area).toContainText("2 × 4 = 8");
});

test("4. help for an L-shape names its parts before the answer, and the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/geometry.area-perimeter");
  const answer = await solve(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 4; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 4`);
  }
  await expect(panel.getByTestId("area-bottom")).toBeVisible();
  await expect(panel.getByTestId("help-step-text")).toContainText(`= ${answer} ruter.`);
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
});

test("5. the self-checks can be answered from what is on the screen, with or without the unit", async ({ page }) => {
  for (const skill of ["geometry.perimeter", "geometry.area", "geometry.area-perimeter"]) {
    await page.goto(`/checks/${skill}.check`);
    await page.getByTestId("check-start").click();
    const total = numbers((await page.getByTestId("check-position").textContent()) ?? "")[1] ?? 0;
    expect(total).toBeGreaterThan(2);
    for (let i = 0; i < total; i++) {
      await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av ${total}`);
      const form = await page.getByTestId("prompt").getAttribute("data-form");
      const unit = form === "side-area" ? " cm²" : form === "side-perimeter" ? " cm" : "";
      await page.getByTestId("answer").fill(`${await solve(page)}${unit}`);
      await page.getByTestId("check-save").click();
    }
    await expect(page.getByTestId("check-summary")).toBeVisible();
    await expect(page.getByTestId("check-expression")).toHaveCount(total);
    await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
  }
});

test("6. the figures fit a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  for (const path of ["/lessons/perimeter", "/lessons/area", "/lessons/area-and-perimeter", "/practice/geometry.perimeter", "/practice/geometry.area-perimeter"]) {
    await page.goto(path);
    await expect(page.locator('[data-testid="grid-rectangle"], [data-testid="l-shape"]').first()).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
  }
});
