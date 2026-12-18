// specs/019: powers, square roots, and Pythagoras, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

const numbers = (text: string) => (text.match(/\d+/g) ?? []).map(Number);

/** The answer to the question on screen, worked out from its words alone. */
async function solve(page: Page): Promise<number> {
  const form = await page.getByTestId("prompt").getAttribute("data-form");
  const [a = 0, b = 0] = numbers((await page.getByTestId("prompt-spoken").textContent()) ?? "");
  if (form === "square-root") return Math.sqrt(a);
  if (form === "hypotenuse") return Math.hypot(a, b);
  if (form === "leg") return Math.sqrt(b * b - a * a);
  return a ** b;
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

test("1. each skill's practice is judged by the service", async ({ page }) => {
  for (const [skill, form] of [["numbers.powers", "square-number"], ["numbers.square-roots", "square-root"], ["geometry.pythagorean-theorem", "hypotenuse"]] as const) {
    await page.goto(`/practice/${skill}`);
    await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", form);
    await check(page, "999");
    await expect(page.getByTestId("result")).toHaveAttribute("data-status", "incorrect");
    await check(page, String(await solve(page)));
    await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
  }
});

test("2. the explorer changes the square one square at a time, and says its root", async ({ page }) => {
  await page.goto("/lessons/powers");
  const explorer = page.getByTestId("square-explorer");
  await explorer.getByTestId("square-larger").click();
  await expect(explorer).toHaveAttribute("data-side", "4");
  await expect(explorer).toContainText("4 × 4 = 16");
  await expect(explorer).toContainText("Kvadratroten av 16 er 4.");
});

test("3. help for the hypotenuse draws the squares before the answer, and the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/geometry.pythagorean-theorem");
  const answer = await solve(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 4; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 4`);
  }
  await expect(panel.getByTestId("square-long")).toBeVisible();
  await expect(panel.getByTestId("help-step-text")).toContainText(`Hypotenusen er ${answer} cm.`);
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
});

test("4. the self-checks can be answered from what is on the screen", async ({ page }) => {
  for (const skill of ["numbers.powers", "numbers.square-roots", "geometry.pythagorean-theorem"]) {
    await page.goto(`/checks/${skill}.check`);
    await page.getByTestId("check-start").click();
    const total = numbers((await page.getByTestId("check-position").textContent()) ?? "")[1] ?? 0;
    expect(total).toBeGreaterThan(2);
    for (let i = 0; i < total; i++) {
      await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av ${total}`);
      const form = await page.getByTestId("prompt").getAttribute("data-form");
      await page.getByTestId("answer").fill(`${await solve(page)}${form === "leg" ? " cm" : ""}`);
      await page.getByTestId("check-save").click();
    }
    await expect(page.getByTestId("check-summary")).toBeVisible();
    await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
  }
});

test("5. the figures fit a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  for (const [path, figure] of [
    ["/lessons/powers", "square-explorer"],
    ["/lessons/square-roots", "grid-rectangle"],
    ["/lessons/pythagoras", "right-triangle"],
    ["/practice/geometry.pythagorean-theorem", "right-triangle"],
  ] as const) {
    await page.goto(path);
    await expect(page.getByTestId(figure).first()).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
  }
});
