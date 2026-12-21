// specs/053: the slope of a line through two points, against the real service and the built app.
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
  return { a, b, c, d, run: c - a, rise: d - b, x: (d - b) / (c - a) };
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

test("1. practice is judged by the service, and how far y changes is named", async ({
  page,
}) => {
  await page.goto("/practice/functions.slope");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "slope",
  );
  await expect(page.getByLabel("Svar", { exact: true })).toBeVisible();
  const { rise, x } = await question(page);
  await check(page, rise);
  await expect(page.getByTestId("result")).toContainText(
    "Det er hvor mye y endrer seg fra det ene punktet til det andre.",
  );
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help draws the two points, then the steps between them, and the slope on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/functions.slope");
  const { a, b, c, d, run, rise, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  // The grid draws the question before the first step comes: wait for the step itself.
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 1 av 3");
  await expect(panel.getByTestId("slope-grid")).toHaveAttribute(
    "data-values",
    `${a} ${b} ${c} ${d}`,
  );
  await expect(panel.getByTestId("slope-name")).toHaveText([`(${a}, ${b})`, `(${c}, ${d})`]);
  await expect(panel.getByTestId("slope-run")).toHaveCount(0);
  await expect(panel.getByTestId("slope-working")).toHaveCount(0);
  for (let i = 1; i < 3; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
    // Each step comes from the service: wait for it before looking.
    await expect(panel.getByTestId("help-step-text")).toContainText(
      `Steg ${i + 1} av 3`,
    );
  }
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("slope-run")).toHaveText(`${run}`);
  await expect(panel.getByTestId("slope-rise")).toHaveText(`${rise}`.replace("-", "−"));
  await expect(panel.getByTestId("slope-working")).toHaveText(`${rise} : ${run} = ${x}`.replaceAll("-", "−"));
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/functions.slope.check");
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

// Whatever the draw, ask points at the grid's corners and edges, where the names and steps have least room: seed 562
// of the largest family, (8, 10) and (10, 0); seed 1362, (0, 0) and (2, 10); and seed 1396, (0, 10) and (2, 0). The
// instance and its steps both come from the service. Seeds 568, (8, 5) and (10, 1), and 287, (8, 0) and (10, 2), put
// a name or a step beside the x axis's name (Codex review).
for (const [seed, words, working] of [
  ["562", "(8, 10) og (10, 0)", "−10 : 2 = −5"],
  ["1362", "(0, 0) og (2, 10)", "10 : 2 = 5"],
  ["1396", "(0, 10) og (2, 0)", "−10 : 2 = −5"],
  ["568", "(8, 5) og (10, 1)", "−4 : 2 = −2"],
  ["287", "(8, 0) og (10, 2)", "2 : 2 = 1"],
] as const) {
  test(`4. the help's last step for seed ${seed} fits a phone, its names apart`, async ({
    page,
  }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.route(
      /\/api\/instances\/functions\.slope\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
      async (route) => {
        const url = new URL(route.request().url());
        url.pathname = url.pathname.replace(
          /functions\.slope\.[a-z-]+\/1\/\d+/,
          `functions.slope.slope-large/1/${seed}`,
        );
        await route.continue({ url: url.toString() });
      },
    );
    await page.goto("/practice/functions.slope");
    await expect(page.getByTestId("prompt")).toContainText(words);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 3; i++) {
      await panel.getByTestId("help-next").click();
      await expect(panel.getByTestId("help-step-text")).toContainText(
        `Steg ${i + 1} av 3`,
      );
    }
    await expect(panel.getByTestId("slope-working")).toHaveText(working);
    // The points' names, the two steps, and the axes' names keep apart from one another.
    const labels = [
      ...(await panel.getByTestId("slope-axis-name").all()),
      ...(await panel.getByTestId("slope-name").all()),
      panel.getByTestId("slope-run"),
      panel.getByTestId("slope-rise"),
    ];
    const boxes = await Promise.all(labels.map((l) => l.boundingBox()));
    const texts = await Promise.all(labels.map((l) => l.textContent()));
    expect(overlapping(boxes), JSON.stringify(texts.map((t, i) => [t, boxes[i]]))).toBe(false);
    const grid = await panel.getByTestId("slope-grid").boundingBox();
    for (const part of [panel.getByTestId("slope-working"), ...labels]) {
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
  await page.goto("/lessons/slope");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("slope-working")).toHaveText(["6 : 3 = 2", "−6 : 3 = −2"]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
