// specs/023: equations with negative numbers, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

const number = (text: string) => Number(text.replace("−", "-"));

/** The equation on screen, from what it writes: "2x−5=−11" is 2x − 5 = −11. */
async function question(page: Page) {
  const written = (await page.getByTestId("prompt").locator("math").first().textContent()) ?? "";
  const match = /^(−?\d*)x(?:([+−])(\d+))?=(−?\d+)$/.exec(written);
  if (!match) throw new Error(`not an equation: ${written}`);
  const [, factor = "", op, addend, right = "0"] = match;
  const a = factor === "" ? 1 : factor === "−" ? -1 : number(factor);
  const c = op === undefined ? 0 : (op === "+" ? 1 : -1) * Number(addend);
  const b = number(right);
  return { a, b, c, x: (b - c) / a };
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

test("1. practice is judged by the service, and the wrong sign is named", async ({ page }) => {
  await page.goto("/practice/algebra.linear-equations");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "signed-equation");
  const asked = await question(page);
  await check(page, `${-asked.x}`);
  await expect(page.getByTestId("result")).toContainText("Se på fortegnet");
  await check(page, `${asked.x}`.replace("-", "−"));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help writes the working line by line, and x on its last step only", async ({ page }) => {
  await page.goto("/practice/algebra.linear-equations");
  const asked = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await expect(panel.getByTestId("equation-line")).toHaveCount(1);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click(); // x + c = b takes two steps
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("equation-line").last()).toHaveAttribute("data-equation", `x = ${asked.x < 0 ? `−${-asked.x}` : asked.x}`);
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/algebra.linear-equations.check");
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av 4`);
    await page.getByTestId("answer").fill(`${(await question(page)).x}`);
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
});

test("4. the lesson's working fits a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/signed-equations");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(3);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    await next.click();
    if (await next.isEnabled()) await next.click();
  }
  await expect(page.locator('[data-equation^="x = "]')).toHaveCount(3);
  expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
  // Every equation stays inside the lesson's text column, with room for a wider font than this machine's (PR 104 CI).
  const overhang = await page.evaluate(() => {
    const column = document.querySelector('[data-testid="lesson-page"]')!.getBoundingClientRect();
    const padding = parseFloat(getComputedStyle(document.querySelector('[data-testid="lesson-page"]')!).paddingRight);
    return Math.max(...[...document.querySelectorAll('[data-testid="lesson-page"] math')].map((m) => m.getBoundingClientRect().right - (column.right - padding)));
  });
  expect(overhang).toBeLessThanOrEqual(0);
});
