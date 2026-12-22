// specs/056: the median of four numbers, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from the words a sighted learner reads: the four numbers, perhaps below 0. */
async function question(page: Page) {
  const text =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const numbers = (text.match(/[−-]?\d+/g) ?? []).map((n) => Number(n.replace("−", "-")));
  expect(numbers).toHaveLength(4);
  const [a = 0, b = 0, c = 0, d = 0] = numbers;
  const [, low = 0, high = 0] = [a, b, c, d].sort((p, q) => p - q);
  return { a, b, c, d, low, high, x: (low + high) / 2 };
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

const minus = (n: number) => `${n}`.replace("-", "−");

test("1. practice is judged by the service, and one of the two in the middle is named", async ({
  page,
}) => {
  await page.goto("/practice/statistics.median");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "median",
  );
  await expect(page.getByLabel("Svar", { exact: true })).toBeVisible();
  const { high, x } = await question(page);
  await check(page, high);
  await expect(page.getByTestId("result")).toContainText("Det er et av de to tallene i midten.");
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help marks the numbers, then the two in the middle, and the median on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/statistics.median");
  const { a, b, c, d, low, high, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  // The line draws the question before the first step comes: wait for the step itself.
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 1 av 3");
  await expect(panel.getByTestId("median-line")).toHaveAttribute(
    "data-values",
    `${a} ${b} ${c} ${d}`,
  );
  await expect(panel.getByTestId("median-value")).toHaveText([a, b, c, d].map(minus));
  await expect(panel.getByTestId("median-middle")).toHaveCount(0);
  await expect(panel.getByTestId("median-span")).toHaveCount(0);
  for (let i = 1; i < 3; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
    // Each step comes from the service: wait for it before looking.
    await expect(panel.getByTestId("help-step-text")).toContainText(
      `Steg ${i + 1} av 3`,
    );
  }
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("median-middle")).toHaveCount(2);
  await expect(panel.getByTestId("median-mark")).toHaveCount(1);
  await expect(panel.getByTestId("median-span")).toHaveText(minus(x));
  await expect(panel.getByTestId("median-working")).toHaveText(
    `(${minus(low)} + ${high < 0 ? `(${minus(high)})` : high}) : 2 = ${minus(low + high)} : 2 = ${minus(x)}`,
  );
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/statistics.median.check");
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

/** Whether any two of the boxes overlap, or come closer than `gap` pixels: a wider font elsewhere (CI runs Linux) has that much room. */
const overlapping = (boxes: ({ x: number; y: number; width: number; height: number } | null)[], gap = 2) =>
  boxes.some((p, i) =>
    boxes.slice(i + 1).some((q) => p && q && p.x < q.x + q.width + gap && q.x < p.x + p.width + gap && p.y < q.y + q.height + gap && q.y < p.y + p.height + gap),
  );

// Whatever the draw, ask numbers that crowd the line: seed 1117 of the smallest family, 1, 2, 4, and 10; seed 463 of
// the middle one, 45, 50, 35, and 10; and seeds 1371 and 1060 of the largest, -8, -6, -4, and 8, and 0, -2, -8, and 8,
// with 0 both marked and named under the line and the median -1 beside it; and seed 2859, -2, -8, -4, and 0, where the
// line ends at 0. The median's mark keeps apart from the names too. The instance and its steps both come from the
// service.
for (const [family, seed, words, working] of [
  ["small", "1117", "1, 2, 4 og 10", "(2 + 4) : 2 = 6 : 2 = 3"],
  ["medium", "463", "45, 50, 35 og 10", "(35 + 45) : 2 = 80 : 2 = 40"],
  ["large", "1371", "−8, −6, −4 og 8", "(−6 + (−4)) : 2 = −10 : 2 = −5"],
  ["large", "1060", "0, −2, −8 og 8", "(−2 + 0) : 2 = −2 : 2 = −1"],
  ["large", "2859", "−2, −8, −4 og 0", "(−4 + (−2)) : 2 = −6 : 2 = −3"],
] as const) {
  test(`4. the help's last step for ${family} seed ${seed} fits a phone, its numbers apart`, async ({
    page,
  }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.route(
      /\/api\/instances\/statistics\.median\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
      async (route) => {
        const url = new URL(route.request().url());
        url.pathname = url.pathname.replace(
          /statistics\.median\.[a-z-]+\/1\/\d+/,
          `statistics.median.median-${family}/1/${seed}`,
        );
        await route.continue({ url: url.toString() });
      },
    );
    await page.goto("/practice/statistics.median");
    await expect(page.getByTestId("prompt")).toContainText(words);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 3; i++) {
      await panel.getByTestId("help-next").click();
      await expect(panel.getByTestId("help-step-text")).toContainText(
        `Steg ${i + 1} av 3`,
      );
    }
    await expect(panel.getByTestId("median-working")).toHaveText(working);
    // The numbers' names, the name of 0, and the median keep apart from one another.
    const labels = [
      ...(await panel.getByTestId("median-value").all()),
      panel.getByTestId("median-zero"),
      panel.getByTestId("median-mark"),
      panel.getByTestId("median-span"),
    ];
    const boxes = await Promise.all(labels.map((l) => l.boundingBox()));
    const texts = await Promise.all(labels.map((l) => l.textContent()));
    expect(overlapping(boxes), JSON.stringify(texts.map((t, i) => [t, boxes[i]]))).toBe(false);
    const line = await panel.getByTestId("median-line").boundingBox();
    for (const part of labels) {
      const box = await part.boundingBox();
      expect(box!.x).toBeGreaterThanOrEqual(Math.max(0, line!.x));
      expect(box!.x + box!.width).toBeLessThanOrEqual(Math.min(320, line!.x + line!.width) + 0.5);
      expect(box!.y).toBeGreaterThanOrEqual(line!.y);
      expect(box!.y + box!.height).toBeLessThanOrEqual(line!.y + line!.height + 0.5);
    }
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  });
}

test("5. the lesson's number lines fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/median");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("median-working")).toHaveText(["(5 + 9) : 2 = 14 : 2 = 7", "(−4 + 2) : 2 = −2 : 2 = −1"]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
