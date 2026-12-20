// specs/046: the whole from a part and its percent, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from the words a sighted learner reads: b % of the pupils are a pupils. */
async function question(page: Page) {
  const text =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const numbers = (text.match(/\d+/g) ?? []).map(Number);
  expect(numbers).toHaveLength(2);
  const [b = 1, a = 0] = numbers;
  return { a, b, x: (a * 100) / b };
}

async function check(page: Page, answer: number | string) {
  await page.getByTestId("answer").fill(`${answer}`);
  await page.getByTestId("check").click();
}

const noSidewaysScrolling = (page: Page) =>
  page.evaluate(
    () =>
      document.documentElement.scrollWidth -
      document.documentElement.clientWidth,
  );

test("1. practice is judged by the service, and the pupils who cycle are named", async ({
  page,
}) => {
  await page.goto("/practice/numbers.whole-from-percent");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "percent-whole",
  );
  const { a, x } = await question(page);
  await check(page, a);
  await expect(page.getByTestId("result")).toContainText(
    "Det er elevene som sykler.",
  );
  await check(page, `${x} elever`);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help cuts the strip into equal parts, and gives all the pupils on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/numbers.whole-from-percent");
  const { a, b, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  // The strip draws the question before the first step comes: wait for the step itself.
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 1 av 3");
  await expect(panel.getByTestId("percent-whole-strip")).toHaveAttribute(
    "data-values",
    `${a} ${b}`,
  );
  await expect(panel.getByTestId("percent-whole-cut")).toHaveCount(0);
  await expect(panel.getByTestId("percent-whole-all")).toHaveText(
    "? elever = 100\u00a0%",
  );
  for (let i = 1; i < 3; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
    // Each step comes from the service: wait for it before looking.
    await expect(panel.getByTestId("help-step-text")).toContainText(
      `Steg ${i + 1} av 3`,
    );
  }
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("percent-whole-all")).toHaveText(
    `${x} elever = 100\u00a0%`,
  );
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/numbers.whole-from-percent.check");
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

// Whatever the draw, ask the most parts with the widest labels, at both ends of the strip: 96 % are 192, 8 % are 20,
// and 36 % are 144, seeds 179, 730, and 816 of the largest family. The instance and its steps both come from the service.
for (const [seed, words, part, all, cuts] of [
  ["179", "96\u00a0% av elevene sykler til skolen. Det er 192 elever.", "192 elever = 96\u00a0%", "200 elever = 100\u00a0%", 24],
  ["730", "8\u00a0% av elevene sykler til skolen. Det er 20 elever.", "20 elever = 8\u00a0%", "250 elever = 100\u00a0%", 24],
  ["816", "36\u00a0% av elevene sykler til skolen. Det er 144 elever.", "144 elever = 36\u00a0%", "400 elever = 100\u00a0%", 24],
] as const) {
  test(`4. the help's last step for seed ${seed} fits a phone without sideways scrolling`, async ({
    page,
  }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.route(
      /\/api\/instances\/numbers\.whole-from-percent\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
      async (route) => {
        const url = new URL(route.request().url());
        url.pathname = url.pathname.replace(
          /numbers\.whole-from-percent\.[a-z-]+\/1\/\d+/,
          `numbers.whole-from-percent.whole-from-percent-large/1/${seed}`,
        );
        await route.continue({ url: url.toString() });
      },
    );
    await page.goto("/practice/numbers.whole-from-percent");
    await expect(page.getByTestId("prompt")).toContainText(words);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 3; i++) {
      await panel.getByTestId("help-next").click();
      await expect(panel.getByTestId("help-step-text")).toContainText(
        `Steg ${i + 1} av 3`,
      );
    }
    await expect(panel.getByTestId("percent-whole-count")).toHaveText(part);
    await expect(panel.getByTestId("percent-whole-all")).toHaveText(all);
    await expect(panel.getByTestId("percent-whole-cut")).toHaveCount(cuts);
    // Every label stays inside the strip's own figure, not only inside the page.
    const figure = await panel.getByTestId("percent-whole-strip").boundingBox();
    for (const label of [panel.getByTestId("percent-whole-count"), panel.getByTestId("percent-whole-all")]) {
      const box = await label.boundingBox();
      expect(box!.x).toBeGreaterThanOrEqual(figure!.x);
      expect(box!.x + box!.width).toBeLessThanOrEqual(figure!.x + figure!.width);
    }
    for (const part of [
      panel.getByTestId("percent-whole-strip"),
      panel.getByTestId("percent-whole-working"),
    ]) {
      const box = await part.boundingBox();
      expect(box!.x).toBeGreaterThanOrEqual(0);
      expect(box!.x + box!.width).toBeLessThanOrEqual(320);
    }
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  });
}

test("5. the lesson's strip fits a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/whole-from-percent");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(1);
  const next = page.getByTestId("step-visual-next");
  while (await next.isEnabled()) await next.click();
  await expect(page.getByTestId("percent-whole-all")).toHaveText(
    "40 elever = 100\u00a0%",
  );
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
