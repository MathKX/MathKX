// specs/024: the order of operations, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from what it writes: "3+4·2=?" is 3 + 4 · 2. */
async function question(page: Page) {
  const written = (await page.getByTestId("prompt").locator("math").first().textContent()) ?? "";
  const brackets = /^\((\d+)\+(\d+)\)·(\d+)=\?$/.exec(written);
  if (brackets) {
    const [, a, b, c] = brackets.map(Number);
    return { x: (a! + b!) * c!, slip: a! + b! * c! };
  }
  const match = /^(\d+)([+−])(\d+)·(\d+)=\?$/.exec(written);
  if (!match) throw new Error(`not a question on the order of operations: ${written}`);
  const [, a, op, b, c] = match;
  const [na, nb, nc] = [Number(a), Number(b), Number(c)];
  return op === "+" ? { x: na + nb * nc, slip: (na + nb) * nc } : { x: na - nb * nc, slip: (na - nb) * nc };
}

async function check(page: Page, answer: number) {
  await page.getByTestId("answer").fill(`${answer}`);
  await page.getByTestId("check").click();
}

test("1. practice is judged by the service, and working left to right is named", async ({ page }) => {
  await page.goto("/practice/numbers.order-of-operations");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "plus-times");
  const asked = await question(page);
  await check(page, asked.slip);
  await expect(page.getByTestId("result")).toContainText("fra venstre mot høyre");
  await check(page, asked.x);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help marks the part worked first, and gives the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.order-of-operations");
  const asked = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await expect(panel.getByTestId("order-line")).toHaveCount(1);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("order-first")).toHaveCount(1);
  await expect(panel.getByTestId("order-line")).toHaveCount(2);
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("order-line").last()).toHaveAttribute("data-line", `= ${asked.x}`);
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.order-of-operations.check");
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
  await page.goto("/lessons/order-of-operations");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(3);
  for (const next of await page.getByTestId("step-visual-next").all()) await next.click();
  await expect(page.getByTestId("order-line")).toHaveCount(9);
  expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
  // No heading runs past its box: a long word on CI's wider fonts scrolled the page sideways (PR 105 CI).
  expect(
    await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3")].filter((h) => h.scrollWidth > h.clientWidth).map((h) => h.textContent)),
  ).toEqual([]);
  // Every calculation stays inside the lesson's text column, with room for a font 15 % wider than this machine's: CI's
  // fonts are wider, and an inline calculation cannot wrap (PR 104 CI, PR 105 CI).
  const overhang = await page.evaluate(() => {
    const lesson = document.querySelector('[data-testid="lesson-page"]')!;
    const right = lesson.getBoundingClientRect().right - parseFloat(getComputedStyle(lesson).paddingRight);
    return Math.max(
      ...[...lesson.querySelectorAll("math")].map((m) => {
        const box = m.getBoundingClientRect();
        return m.getAttribute("display") === "block" ? box.right - right : box.left + box.width * 1.15 - right;
      }),
    );
  });
  expect(overhang).toBeLessThanOrEqual(0);
});
