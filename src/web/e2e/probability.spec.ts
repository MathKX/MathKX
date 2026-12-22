// specs/057: the probability of one draw, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from the words a sighted learner reads: a red and b blue balls. */
async function question(page: Page) {
  const text = (await page.getByTestId("prompt").locator(".mkx-words-question").textContent()) ?? "";
  const numbers = (text.match(/\d+/g) ?? []).map(Number);
  expect(numbers).toHaveLength(2);
  const [a = 0, b = 0] = numbers;
  return { a, b, total: a + b };
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

const noSidewaysScrolling = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

test("1. practice is judged by the service, and red against blue is named", async ({ page }) => {
  await page.goto("/practice/statistics.probability");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "probability");
  const { a, b, total } = await question(page);
  await check(page, `${a}/${b}`);
  await expect(page.getByTestId("result")).toContainText("Det er de røde kulene mot de blå.");
  await check(page, `${a}/${total}`);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help draws the balls, and gives the probability on the last step only", async ({ page }) => {
  await page.goto("/practice/statistics.probability");
  const { a, b, total } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  // The balls draw the question before the first step comes: wait for the step itself.
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 1 av 3");
  await expect(panel.getByTestId("probability-red")).toHaveCount(a);
  await expect(panel.getByTestId("probability-blue")).toHaveCount(b);
  for (let i = 1; i < 3; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await expect(panel.getByTestId("probability-solved")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
  }
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("probability-solved")).toContainText(`${a}/${total}`);
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/statistics.probability.check");
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av 4`);
    const { a, total } = await question(page);
    await page.getByTestId("answer").fill(`${a}/${total}`);
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
});

// Whatever the draw, ask the most balls and the widest labels: 15 of 20 and 14 of 16, seeds 6 and 3 of the largest family.
for (const [seed, words, red, blue, solved] of [
  ["6", "15 røde og 5 blå kuler", 15, 5, "15/20"],
  ["3", "14 røde og 2 blå kuler", 14, 2, "14/16"],
] as const) {
  test(`4. the help's last step for seed ${seed} fits a phone without sideways scrolling`, async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.route(/\/api\/instances\/statistics\.probability\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/, async (route) => {
      const url = new URL(route.request().url());
      url.pathname = url.pathname.replace(/statistics\.probability\.[a-z-]+\/1\/\d+/, `statistics.probability.probability-large/1/${seed}`);
      await route.continue({ url: url.toString() });
    });
    await page.goto("/practice/statistics.probability");
    await expect(page.getByTestId("prompt")).toContainText(words);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 3; i++) {
      await panel.getByTestId("help-next").click();
      await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    }
    await expect(panel.getByTestId("probability-solved")).toContainText(solved);
    await expect(panel.getByTestId("probability-red")).toHaveCount(red);
    await expect(panel.getByTestId("probability-blue")).toHaveCount(blue);
    // Every ball and label stays inside the figure, and no two balls touch.
    const figure = (await panel.getByTestId("probability-balls").boundingBox())!;
    const balls: { x: number; y: number; width: number; height: number }[] = [];
    for (const ball of await panel.getByTestId("probability-balls").locator("circle").all()) balls.push((await ball.boundingBox())!);
    for (const box of [...balls, (await panel.getByTestId("probability-count").boundingBox())!]) {
      expect(box.x).toBeGreaterThanOrEqual(figure.x);
      expect(box.x + box.width).toBeLessThanOrEqual(figure.x + figure.width);
      expect(box.y + box.height).toBeLessThanOrEqual(figure.y + figure.height + 1);
    }
    balls.forEach((p, i) => balls.slice(i + 1).forEach((q) => expect(Math.hypot(p.x - q.x, p.y - q.y)).toBeGreaterThan(p.width)));
    for (const part of ["probability-balls", "probability-working"]) {
      const box = (await panel.getByTestId(part).boundingBox())!;
      expect(box.x).toBeGreaterThanOrEqual(0);
      expect(box.x + box.width).toBeLessThanOrEqual(320);
    }
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  });
}

test("5. the lesson's bags fit a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/probability");
  const nexts = page.getByTestId("step-visual-next");
  await expect(nexts).toHaveCount(2);
  for (const next of await nexts.all()) while (await next.isEnabled()) await next.click();
  await expect(page.getByTestId("probability-solved").first()).toContainText("3/7");
  await expect(page.getByTestId("probability-solved").last()).toContainText("6/10");
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3")].filter((h) => h.scrollWidth > h.clientWidth).map((h) => h.textContent)),
  ).toEqual([]);
});
