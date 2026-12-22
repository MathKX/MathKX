// specs/038: sharing in a ratio, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from the words a sighted learner reads: c kr shared in the ratio a : b. */
async function question(page: Page) {
  const text =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const numbers = (text.match(/\d+/g) ?? []).map(Number);
  expect(numbers).toHaveLength(3);
  const [c = 0, a = 0, b = 0] = numbers;
  const part = c / (a + b);
  return { a, b, c, part, x: a * part };
}

async function check(page: Page, answer: number) {
  await page.getByTestId("answer").fill(`${answer}`);
  await page.getByTestId("check").click();
}

const noSidewaysScrolling = (page: Page) =>
  page.evaluate(
    () =>
      document.documentElement.scrollWidth -
      document.documentElement.clientWidth,
  );

test("1. practice is judged by the service, and Ben's share is named", async ({
  page,
}) => {
  await page.goto("/practice/numbers.ratio");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "ratio-share",
  );
  await expect(page.getByLabel("Svar i kr")).toBeVisible();
  const { b, part, x } = await question(page);
  await check(page, b * part);
  await expect(page.getByTestId("result")).toContainText("Det er det Ben får.");
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help draws the parts, then their size, and Ada's share on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/numbers.ratio");
  const { a, b, c, part, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("ratio-strip")).toHaveAttribute(
    "data-shares",
    `${a} ${b} ${c}`,
  );
  await expect(panel.getByTestId("ratio-part-first")).toHaveCount(a);
  await expect(panel.getByTestId("ratio-part-second")).toHaveCount(b);
  await expect(panel.getByTestId("ratio-part-value")).toHaveCount(0);
  const steps = a === 1 ? 2 : 3;
  for (let i = 1; i < steps; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
  }
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("ratio-part-value")).toHaveCount(a + b);
  await expect(panel.getByTestId("ratio-x")).toHaveText(`${x} kr`);
  await expect(panel.getByTestId("ratio-working")).toContainText(
    `${c} : ${a + b} = ${part}`,
  );
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/numbers.ratio.check");
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toContainText(
      `${i + 1} av 4`,
    );
    await page.getByTestId("answer").fill(`${(await question(page)).x}`);
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(
    page.getByTestId("check-group-revisit").getByTestId("check-question"),
  ).toHaveCount(0);
});

// Whatever the draw, ask the longest strip, 650 kr as 6 : 7, seed 470 of the largest family, and one where Ada has
// one part, 350 kr as 1 : 6, seed 156: the instance and its steps both come from the service.
for (const [seed, words, steps, x] of [
  ["470", "Ada og Ben deler 650 kr i forholdet 6 : 7.", 3, "300 kr"],
  ["156", "Ada og Ben deler 350 kr i forholdet 1 : 6.", 2, "50 kr"],
] as const) {
  test(`4. the help's last step for seed ${seed} fits a phone without sideways scrolling`, async ({
    page,
  }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.route(
      /\/api\/instances\/numbers\.ratio\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
      async (route) => {
        const url = new URL(route.request().url());
        url.pathname = url.pathname.replace(
          /numbers\.ratio\.[a-z-]+\/1\/\d+/,
          `numbers.ratio.ratio-large/1/${seed}`,
        );
        await route.continue({ url: url.toString() });
      },
    );
    await page.goto("/practice/numbers.ratio");
    await expect(page.getByTestId("prompt")).toContainText(words);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < steps; i++) {
      await panel.getByTestId("help-next").click();
      // A click while a step loads asks for the same step again: wait for each.
      await expect(panel.getByTestId("help-step-text")).toContainText(new RegExp(`(Steg|Step) ${i + 1} `));
    }
    await expect(panel.getByTestId("ratio-x")).toHaveText(x);
    for (const part of [
      panel.getByTestId("ratio-strip"),
      panel.getByTestId("ratio-working"),
      panel.getByTestId("ratio-x"),
    ]) {
      const box = await part.boundingBox();
      expect(box!.x).toBeGreaterThanOrEqual(0);
      expect(box!.x + box!.width).toBeLessThanOrEqual(320);
    }
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  });
}

test("5. the lesson's strips fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/ratio");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("ratio-x")).toHaveText(["12 kr", "15 kr"]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
