// specs/055: where a line through two points crosses the y axis, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from the words a sighted learner reads: the points (a, b) and (c, d). */
async function question(page: Page) {
  const text =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const numbers = (text.match(/\d+/g) ?? []).map(Number);
  expect(numbers).toHaveLength(4);
  const [a = 0, b = 0, c = 0, d = 0] = numbers;
  const m = (d - b) / (c - a);
  return { a, b, c, d, run: c - a, rise: d - b, m, x: b - a * m };
}

async function check(page: Page, answer: number) {
  await page.getByTestId("answer").fill(`${answer}`);
  await page.getByTestId("check").click();
}

const minus = (text: string) => text.replaceAll("-", "−");

const noSidewaysScrolling = (page: Page) =>
  page.evaluate(
    () =>
      document.documentElement.scrollWidth -
      document.documentElement.clientWidth,
  );

test("1. practice is judged by the service, and a point's y is named", async ({
  page,
}) => {
  await page.goto("/practice/functions.intercept");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "intercept",
  );
  await expect(page.getByLabel("Svar", { exact: true })).toBeVisible();
  const { b, x } = await question(page);
  await check(page, b);
  await expect(page.getByTestId("result")).toContainText(
    "Det er y-verdien til ett av punktene",
  );
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help draws the two points, then the steps and the slope, and the way back to the y axis on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/functions.intercept");
  const { a, b, c, d, run, rise, m, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  // The grid draws the question before the first step comes: wait for the step itself.
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 1 av 3");
  await expect(panel.getByTestId("intercept-grid")).toHaveAttribute(
    "data-values",
    `${a} ${b} ${c} ${d}`,
  );
  await expect(panel.getByTestId("intercept-name")).toHaveText([`(${a}, ${b})`, `(${c}, ${d})`]);
  await expect(panel.getByTestId("intercept-run")).toHaveCount(0);
  await expect(panel.getByTestId("intercept-working")).toHaveCount(0);
  await expect(panel.getByTestId("intercept-value")).toHaveCount(0);
  for (let i = 1; i < 3; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
    // Each step comes from the service: wait for it before looking.
    await expect(panel.getByTestId("help-step-text")).toContainText(
      `Steg ${i + 1} av 3`,
    );
  }
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("intercept-run")).toHaveText(`${run}`);
  await expect(panel.getByTestId("intercept-rise")).toHaveText(`${rise}`.replace("-", "−"));
  await expect(panel.getByTestId("intercept-crossing")).toHaveCount(1);
  await expect(panel.getByTestId("intercept-value")).toHaveText(`${x}`);
  await expect(panel.getByTestId("intercept-working")).toHaveText(minus(`${b} − ${a} · ${m < 0 ? `(${m})` : m} = ${x}`));
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/functions.intercept.check");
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

// Whatever the draw, ask points where the names, the steps, and the intercept's name beside the y axis have least
// room: seeds 29 and 4 of the smallest family, (1, 5) and (3, 7), and (1, 7) and (4, 10), whose first point's name
// lies just above the crossing; seed 14, (5, 8) and (7, 10), at the top right; seeds 2 and 155 of the middle family,
// (1, 9) and (4, 6), crossing at the top, and (6, 3) and (8, 1), near the x axis; and seeds 4, 1, and 0 of the largest,
// (1, 8) and (5, 0), (1, 7) and (3, 1), and (3, 4) and (5, 0), steep lines down to the x axis. The instance and its
// steps both come from the service.
for (const [family, seed, words, working] of [
  ["small", "29", "(1, 5) og (3, 7)", "5 − 1 · 1 = 4"],
  ["small", "4", "(1, 7) og (4, 10)", "7 − 1 · 1 = 6"],
  ["small", "14", "(5, 8) og (7, 10)", "8 − 5 · 1 = 3"],
  ["medium", "2", "(1, 9) og (4, 6)", "9 − 1 · (−1) = 10"],
  ["medium", "155", "(6, 3) og (8, 1)", "3 − 6 · (−1) = 9"],
  ["large", "4", "(1, 8) og (5, 0)", "8 − 1 · (−2) = 10"],
  ["large", "1", "(1, 7) og (3, 1)", "7 − 1 · (−3) = 10"],
  ["large", "0", "(3, 4) og (5, 0)", "4 − 3 · (−2) = 10"],
] as const) {
  test(`4. the help's last step for ${family} seed ${seed} fits a phone, its names apart`, async ({
    page,
  }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.route(
      /\/api\/instances\/functions\.intercept\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
      async (route) => {
        const url = new URL(route.request().url());
        url.pathname = url.pathname.replace(
          /functions\.intercept\.[a-z-]+\/1\/\d+/,
          `functions.intercept.intercept-${family}/1/${seed}`,
        );
        await route.continue({ url: url.toString() });
      },
    );
    await page.goto("/practice/functions.intercept");
    await expect(page.getByTestId("prompt")).toContainText(words);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 3; i++) {
      await panel.getByTestId("help-next").click();
      await expect(panel.getByTestId("help-step-text")).toContainText(
        `Steg ${i + 1} av 3`,
      );
    }
    await expect(panel.getByTestId("intercept-working")).toHaveText(working);
    // The points' names, the two steps, the axes' names, and the intercept's name keep apart from one another.
    const labels = [
      ...(await panel.getByTestId("intercept-axis-name").all()),
      ...(await panel.getByTestId("intercept-name").all()),
      panel.getByTestId("intercept-run"),
      panel.getByTestId("intercept-rise"),
      panel.getByTestId("intercept-value"),
    ];
    const boxes = await Promise.all(labels.map((l) => l.boundingBox()));
    const texts = await Promise.all(labels.map((l) => l.textContent()));
    expect(overlapping(boxes), JSON.stringify(texts.map((t, i) => [t, boxes[i]]))).toBe(false);
    const grid = await panel.getByTestId("intercept-grid").boundingBox();
    for (const part of [panel.getByTestId("intercept-working"), ...labels]) {
      const box = await part.boundingBox();
      expect(box!.x).toBeGreaterThanOrEqual(Math.max(0, grid!.x));
      expect(box!.x + box!.width).toBeLessThanOrEqual(Math.min(320, grid!.x + grid!.width) + 0.5);
    }
    for (const part of labels) {
      const box = await part.boundingBox();
      expect(box!.y).toBeGreaterThanOrEqual(grid!.y);
      expect(box!.y + box!.height).toBeLessThanOrEqual(grid!.y + grid!.height + 0.5);
    }
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  });
}

test("5. the lesson's grids fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/intercept");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("intercept-working")).toHaveText(["6 − 2 · 1 = 4", "7 − 1 · (−2) = 9"]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
