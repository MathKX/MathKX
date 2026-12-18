// specs/026: rounding, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from what it writes: "Rund av 347 til nærmeste tier". */
async function question(page: Page) {
  const written = (await page.getByTestId("prompt").locator(".mkx-words-question").textContent()) ?? "";
  const match = /Rund av (\d+) til nærmeste (tier|hundrer)$/.exec(written);
  if (!match) throw new Error(`not a rounding question: ${written}`);
  const [a, b] = [Number(match[1]), match[2] === "tier" ? 10 : 100];
  const lower = Math.floor(a / b) * b;
  const x = a - lower >= b / 2 ? lower + b : lower;
  return { a, b, x, other: x === lower ? lower + b : lower };
}

async function check(page: Page, answer: number) {
  await page.getByTestId("answer").fill(`${answer}`);
  await page.getByTestId("check").click();
}

test("1. practice is judged by the service, and the other neighbour is named", async ({ page }) => {
  await page.goto("/practice/numbers.rounding");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "round");
  const asked = await question(page);
  await check(page, asked.other);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "incorrect");
  await check(page, asked.x);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help draws the line, then halfway, and marks the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.rounding");
  const asked = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await expect(panel.getByTestId("rounding-question")).toBeVisible();
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("rounding-line")).toHaveAttribute("data-lower", `${Math.floor(asked.a / asked.b) * asked.b}`);
  await expect(panel.getByTestId("rounding-half")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("rounding-half")).toHaveCount(1);
  await expect(panel.getByTestId("rounding-answer")).toHaveCount(0);
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("rounding-line")).toHaveAttribute("aria-label", new RegExp(`ringen på ${asked.x}\\.$`));
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.rounding.check");
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av 4`);
    await page.getByTestId("answer").fill(`${(await question(page)).x}`);
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
});

test("4. the lesson's lines fit a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/rounding");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(4);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    await next.click();
    await next.click();
  }
  await expect(page.getByTestId("rounding-answer")).toHaveCount(4);
  expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
  // No heading runs past its box: a long word on CI's wider fonts scrolled the page sideways (PR 105 CI).
  expect(
    await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3")].filter((h) => h.scrollWidth > h.clientWidth).map((h) => h.textContent)),
  ).toEqual([]);
  // Each line stays inside the lesson's text column.
  const overhang = await page.evaluate(() => {
    const lesson = document.querySelector('[data-testid="lesson-page"]')!;
    const right = lesson.getBoundingClientRect().right - parseFloat(getComputedStyle(lesson).paddingRight);
    return Math.max(...[...lesson.querySelectorAll('[data-testid="rounding-line"]')].map((svg) => svg.getBoundingClientRect().right - right));
  });
  expect(overhang).toBeLessThanOrEqual(0);
});
