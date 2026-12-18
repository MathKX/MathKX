// specs/027: place value, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from what it writes: "Hva er sifferet 4 verdt i 347?". */
async function question(page: Page) {
  const written = (await page.getByTestId("prompt").locator(".mkx-words-question").textContent()) ?? "";
  const match = /sifferet (\d) verdt i (\d+)\?$/.exec(written);
  if (!match) throw new Error(`not a place value question: ${written}`);
  const [digit, a] = [match[1] ?? "", match[2] ?? ""];
  const place = 10 ** (a.length - 1 - a.indexOf(digit));
  return { digit: Number(digit), x: Number(digit) * place };
}

async function check(page: Page, answer: number) {
  await page.getByTestId("answer").fill(`${answer}`);
  await page.getByTestId("check").click();
}

test("1. practice is judged by the service, and the digit alone is named", async ({ page }) => {
  await page.goto("/practice/numbers.place-value");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "place-value");
  const asked = await question(page);
  await check(page, asked.digit);
  await expect(page.getByTestId("result")).toContainText("sifferet alene");
  await check(page, asked.x);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help writes the table, marks the column, and its worth on the last step only", async ({ page }) => {
  await page.goto("/practice/numbers.place-value");
  const asked = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await expect(panel.getByTestId("place-question")).toBeVisible();
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("place-table")).toBeVisible();
  await expect(panel.getByTestId("place-marked")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("place-marked")).toHaveCount(1);
  await expect(panel.getByTestId("place-worth")).toHaveCount(0);
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("place-worth")).toContainText(`${asked.x}`);
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.place-value.check");
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av 4`);
    await page.getByTestId("answer").fill(`${(await question(page)).x}`);
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
});

test("4. the lesson's tables fit a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/place-value");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    await next.click();
    await next.click();
  }
  await expect(page.getByTestId("place-worth")).toHaveCount(2);
  expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
  // No heading or table cell runs past its box: a long word on CI's wider fonts scrolled the page sideways (PR 105 CI).
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3, .mkx-place th")].filter((h) => h.scrollWidth > h.clientWidth).map((h) => h.textContent),
    ),
  ).toEqual([]);
  // Each table and calculation stays inside the lesson's text column, with room for a font 15 % wider than this machine's.
  const overhang = await page.evaluate(() => {
    const lesson = document.querySelector('[data-testid="lesson-page"]')!;
    const right = lesson.getBoundingClientRect().right - parseFloat(getComputedStyle(lesson).paddingRight);
    // A table shares its width between its columns, so a wider font wraps its headings, checked above, instead of widening it.
    const tables = [...lesson.querySelectorAll('[data-testid="place-table"]')].map((t) => t.getBoundingClientRect().right - right);
    const maths = [...lesson.querySelectorAll("math")].map((m) => {
      const box = m.getBoundingClientRect();
      return m.getAttribute("display") === "block" ? box.right - right : box.left + box.width * 1.15 - right;
    });
    return Math.max(...tables, ...maths);
  });
  expect(overhang).toBeLessThanOrEqual(0);
});
