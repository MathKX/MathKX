// specs/054: the range of four numbers, against the real service and the built app.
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
  const [low, high] = [Math.min(a, b, c, d), Math.max(a, b, c, d)];
  return { a, b, c, d, low, high, x: high - low };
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

test("1. practice is judged by the service, and the largest number alone is named", async ({
  page,
}) => {
  await page.goto("/practice/statistics.range");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "range",
  );
  await expect(page.getByLabel("Svar", { exact: true })).toBeVisible();
  const { high, x } = await question(page);
  await check(page, high);
  await expect(page.getByTestId("result")).toContainText("Det er det største tallet.");
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help marks the numbers, then the smallest and the largest, and the range on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/statistics.range");
  const { a, b, c, d, low, high, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  // The line draws the question before the first step comes: wait for the step itself.
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 1 av 3");
  await expect(panel.getByTestId("range-line")).toHaveAttribute(
    "data-values",
    `${a} ${b} ${c} ${d}`,
  );
  await expect(panel.getByTestId("range-value")).toHaveText([a, b, c, d].map(minus));
  await expect(panel.getByTestId("range-end")).toHaveCount(0);
  await expect(panel.getByTestId("range-span")).toHaveCount(0);
  for (let i = 1; i < 3; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
    // Each step comes from the service: wait for it before looking.
    await expect(panel.getByTestId("help-step-text")).toContainText(
      `Steg ${i + 1} av 3`,
    );
  }
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("range-end")).toHaveCount(2);
  await expect(panel.getByTestId("range-span")).toHaveText(`${x}`);
  await expect(panel.getByTestId("range-working")).toHaveText(`${minus(high)} − ${low < 0 ? `(${minus(low)})` : low} = ${x}`);
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/statistics.range.check");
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

// Whatever the draw, ask numbers that crowd the line: seed 4353 of the smallest family, 1, 2, 3, and 10; seed 4859 of
// the middle one, 45, 50, 35, and 10; and seeds 972 and 2975 of the largest, -8, -6, -4, and 8, and 0, -2, -8, and 8,
// with 0 both marked and named under the line; and seed 4203, -2, -8, -4, and -6, every number below 0, where the line
// still reaches 0 (Codex review). The instance and its steps both come from the service.
for (const [family, seed, words, working] of [
  ["small", "4353", "1, 2, 3 og 10", "10 − 1 = 9"],
  ["medium", "4859", "45, 50, 35 og 10", "50 − 10 = 40"],
  ["large", "972", "−8, −6, −4 og 8", "8 − (−8) = 16"],
  ["large", "2975", "0, −2, −8 og 8", "8 − (−8) = 16"],
  ["large", "4203", "−2, −8, −4 og −6", "−2 − (−8) = 6"],
] as const) {
  test(`4. the help's last step for ${family} seed ${seed} fits a phone, its numbers apart`, async ({
    page,
  }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.route(
      /\/api\/instances\/statistics\.range\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
      async (route) => {
        const url = new URL(route.request().url());
        url.pathname = url.pathname.replace(
          /statistics\.range\.[a-z-]+\/1\/\d+/,
          `statistics.range.range-${family}/1/${seed}`,
        );
        await route.continue({ url: url.toString() });
      },
    );
    await page.goto("/practice/statistics.range");
    await expect(page.getByTestId("prompt")).toContainText(words);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 3; i++) {
      await panel.getByTestId("help-next").click();
      await expect(panel.getByTestId("help-step-text")).toContainText(
        `Steg ${i + 1} av 3`,
      );
    }
    await expect(panel.getByTestId("range-working")).toHaveText(working);
    // The numbers' names, the name of 0, and the range keep apart from one another.
    const labels = [
      ...(await panel.getByTestId("range-value").all()),
      panel.getByTestId("range-zero"),
      panel.getByTestId("range-span"),
    ];
    const boxes = await Promise.all(labels.map((l) => l.boundingBox()));
    const texts = await Promise.all(labels.map((l) => l.textContent()));
    expect(overlapping(boxes), JSON.stringify(texts.map((t, i) => [t, boxes[i]]))).toBe(false);
    const line = await panel.getByTestId("range-line").boundingBox();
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
  await page.goto("/lessons/range");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("range-working")).toHaveText(["10 − 3 = 7", "6 − (−4) = 10"]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
