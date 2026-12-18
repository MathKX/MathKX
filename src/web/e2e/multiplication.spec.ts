// specs/020: multiplication and division, against the real service and the built app.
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
  return form === "quotient" ? a / b : a * b;
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

test("1. each skill's practice is judged by the service", async ({ page }) => {
  for (const [skill, form] of [["numbers.multiplication", "groups-of"], ["numbers.multiplication-tables", "times"], ["numbers.division", "quotient"]] as const) {
    await page.goto(`/practice/${skill}`);
    await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", form);
    await check(page, "999");
    await expect(page.getByTestId("result")).toHaveAttribute("data-status", "incorrect");
    await check(page, String(await solve(page)));
    await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
  }
});

test("2. the times explorer adds a row and writes the product both ways round", async ({ page }) => {
  await page.goto("/lessons/multiplication");
  const explorer = page.getByTestId("times-explorer");
  await expect(explorer).toContainText("4 × 3 = 12");
  await explorer.getByRole("button", { name: "Én rad til" }).click();
  await expect(explorer).toHaveAttribute("data-height", "5");
  await expect(explorer).toContainText("5 × 3 = 15. Snudd blir det 3 × 5 = 15.");
});

test("3. help for a product marks the rows before the answer, and writes the totals on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.multiplication-tables");
  const answer = await solve(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await expect(panel.getByTestId("row-total")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
  }
  await expect(panel.getByTestId("row-total").last()).toHaveText(String(answer));
  await expect(panel.getByTestId("help-step-text")).toContainText(`= ${answer}.`);
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
});

test("4. the self-checks can be answered from what is on the screen", async ({ page }) => {
  for (const skill of ["numbers.multiplication", "numbers.multiplication-tables", "numbers.division"]) {
    await page.goto(`/checks/${skill}.check`);
    await page.getByTestId("check-start").click();
    const total = numbers((await page.getByTestId("check-position").textContent()) ?? "")[1] ?? 0;
    expect(total).toBeGreaterThan(2);
    for (let i = 0; i < total; i++) {
      await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av ${total}`);
      await page.getByTestId("answer").fill(String(await solve(page)));
      await page.getByTestId("check-save").click();
    }
    await expect(page.getByTestId("check-summary")).toBeVisible();
    await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
  }
});

test("5. the figures fit a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  for (const [path, figure] of [
    ["/lessons/multiplication", "equal-groups"],
    ["/lessons/multiplication", "times-explorer"],
    ["/lessons/division", "grid-rectangle"],
    ["/practice/numbers.multiplication", "equal-groups"],
  ] as const) {
    await page.goto(path);
    await expect(page.getByTestId(figure).first()).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
  }
});
