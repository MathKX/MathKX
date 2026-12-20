// specs/052: the distance from a speed and a time, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from the words a sighted learner reads: a km/h for b hours. */
async function question(page: Page) {
  const text =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const numbers = (text.match(/\d+/g) ?? []).map(Number);
  expect(numbers).toHaveLength(2);
  const [a = 0, b = 0] = numbers;
  return { a, b, x: a * b };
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

test("1. practice is judged by the service, and the speed alone is named", async ({
  page,
}) => {
  await page.goto("/practice/numbers.speed-distance");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "distance",
  );
  await expect(page.getByLabel("Svar i km")).toBeVisible();
  const { a, x } = await question(page);
  await check(page, a);
  await expect(page.getByTestId("result")).toContainText(
    "Det er hvor langt bilen kjører på én time.",
  );
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help cuts the road into hours, gives each hour's kilometres, and the distance on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/numbers.speed-distance");
  const { a, b, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  // The road draws the question before the first step comes: wait for the step itself.
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 1 av 3");
  await expect(panel.getByTestId("distance-road")).toHaveAttribute(
    "data-values",
    `${a} ${b}`,
  );
  await expect(panel.getByTestId("distance-part")).toHaveCount(b);
  await expect(panel.getByTestId("distance-km")).toHaveCount(0);
  await expect(panel.getByTestId("distance-x")).toHaveCount(0);
  for (let i = 1; i < 3; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
    // Each step comes from the service: wait for it before looking.
    await expect(panel.getByTestId("help-step-text")).toContainText(
      `Steg ${i + 1} av 3`,
    );
  }
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("distance-km")).toHaveCount(b);
  await expect(panel.getByTestId("distance-x")).toHaveText(`${x} km`);
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/numbers.speed-distance.check");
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

/** Whether any two of the boxes overlap, or come closer than `gap` pixels side by side: a wider font elsewhere (CI runs Linux) has that much room. */
const overlapping = (boxes: ({ x: number; y: number; width: number; height: number } | null)[], gap = 4) =>
  boxes.some((p, i) =>
    boxes.slice(i + 1).some((q) => p && q && p.x < q.x + q.width + gap && q.x < p.x + p.width + gap && p.y < q.y + q.height && q.y < p.y + p.height),
  );

// Whatever the draw, ask the most parts with the widest numbers, 120 km/h for 8 hours, seed 278 of the largest family,
// and 50 km/h for 3 hours, seed 135: the instance and its steps both come from the service.
for (const [seed, words, last] of [
  ["278", "farten 120 km/t i 8 timer", "960 km"],
  ["135", "farten 50 km/t i 3 timer", "150 km"],
] as const) {
  test(`4. the help's last step for seed ${seed} fits a phone, its labels apart`, async ({
    page,
  }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.route(
      /\/api\/instances\/numbers\.speed-distance\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
      async (route) => {
        const url = new URL(route.request().url());
        url.pathname = url.pathname.replace(
          /numbers\.speed-distance\.[a-z-]+\/1\/\d+/,
          `numbers.speed-distance.distance-large/1/${seed}`,
        );
        await route.continue({ url: url.toString() });
      },
    );
    await page.goto("/practice/numbers.speed-distance");
    await expect(page.getByTestId("prompt")).toContainText(words);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 3; i++) {
      await panel.getByTestId("help-next").click();
      await expect(panel.getByTestId("help-step-text")).toContainText(
        `Steg ${i + 1} av 3`,
      );
    }
    await expect(panel.getByTestId("distance-x")).toHaveText(last);
    // Each part's kilometres, and each hour's mark, keep apart from the next.
    for (const id of ["distance-km", "distance-hour"]) {
      const boxes = await Promise.all((await panel.getByTestId(id).all()).map((l) => l.boundingBox()));
      expect(overlapping(boxes)).toBe(false);
    }
    const road = await panel.getByTestId("distance-road").boundingBox();
    for (const part of [
      panel.getByTestId("distance-road"),
      panel.getByTestId("distance-working"),
      ...(await panel.getByTestId("distance-hour").all()),
      ...(await panel.getByTestId("distance-km").all()),
      panel.getByTestId("distance-speed"),
      panel.getByTestId("distance-x"),
    ]) {
      const box = await part.boundingBox();
      expect(box!.x).toBeGreaterThanOrEqual(Math.max(0, road!.x));
      expect(box!.x + box!.width).toBeLessThanOrEqual(Math.min(320, road!.x + road!.width) + 0.5);
    }
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  });
}

test("5. the lesson's road fits a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/distance");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(1);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("distance-x")).toHaveText(["180 km"]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
