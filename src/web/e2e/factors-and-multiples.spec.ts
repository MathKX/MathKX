// specs/025: common factors and multiples, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

const gcd = (a: number, b: number): number => (b === 0 ? a : gcd(b, a % b));

/** The question on screen, from what it writes: "Største felles faktor av 12 og 18". */
async function question(page: Page) {
  const prompt = page.getByTestId("prompt");
  const form = await prompt.getAttribute("data-form");
  const written = (await prompt.locator(".mkx-words-question").textContent()) ?? "";
  const match = /(\d+) og (\d+)$/.exec(written);
  if (!match) throw new Error(`not a question on common factors or multiples: ${written}`);
  const [a, b] = [Number(match[1]), Number(match[2])];
  return form === "common-factor" ? { x: gcd(a, b), slip: (a * b) / gcd(a, b) } : { x: (a * b) / gcd(a, b), slip: gcd(a, b) };
}

async function check(page: Page, answer: number) {
  await page.getByTestId("answer").fill(`${answer}`);
  await page.getByTestId("check").click();
}

test("1. practice is judged by the service, and the other one of the two is named", async ({ page }) => {
  await page.goto("/practice/numbers.factors-and-multiples");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "common-multiple");
  const asked = await question(page);
  await check(page, asked.slip);
  await expect(page.getByTestId("result")).toContainText("største felles faktor");
  await check(page, asked.x);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help lists both numbers, and marks the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.factors-and-multiples");
  const asked = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await expect(panel.getByTestId("common-question")).toBeVisible();
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("common-list")).toHaveCount(1);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("common-list")).toHaveCount(2);
  await expect(panel.getByTestId("common-answer")).toHaveCount(0);
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("common-answer").first()).toContainText(`${asked.x}`);
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.factors-and-multiples.check");
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av 4`);
    await page.getByTestId("answer").fill(`${(await question(page)).x}`);
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
});

test("4. the lesson's lists fit a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/factors-and-multiples");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    await next.click();
    await next.click();
  }
  await expect(page.getByTestId("common-list")).toHaveCount(4);
  await expect(page.getByTestId("common-answer")).toHaveCount(4); // the answer marked in both lists of each visual
  expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
  // No heading runs past its box: a long word on CI's wider fonts scrolled the page sideways (PR 105 CI).
  expect(
    await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3")].filter((h) => h.scrollWidth > h.clientWidth).map((h) => h.textContent)),
  ).toEqual([]);
  // Every calculation stays inside the lesson's text column, with room for a font 15 % wider than this machine's (PR 105 CI).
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
