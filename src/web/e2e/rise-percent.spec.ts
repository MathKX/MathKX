// specs/048: the percentage a price is raised by, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from the words a sighted learner reads: a bike cost a kr and now costs b kr. */
async function question(page: Page) {
  const text =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const numbers = (text.match(/\d+/g) ?? []).map(Number);
  expect(numbers).toHaveLength(2);
  const [a = 1, b = 0] = numbers;
  return { a, b, d: b - a, x: ((b - a) * 100) / a };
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

test("1. practice is judged by the service, and the rise in kroner is named", async ({
  page,
}) => {
  await page.goto("/practice/numbers.rise-percent");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "rise-percent",
  );
  await expect(page.getByLabel("Svar i %")).toBeVisible();
  const { d, x } = await question(page);
  await check(page, d);
  await expect(page.getByTestId("result")).toContainText(
    "Det er økningen i kroner.",
  );
  await check(page, `${x} %`);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help finds the rise, cuts the old price into equal parts, and gives the percent on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/numbers.rise-percent");
  const { a, b, d, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  // The strip draws the question before the first step comes: wait for the step itself.
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 1 av 3");
  await expect(panel.getByTestId("rise-percent-strip")).toHaveAttribute(
    "data-values",
    `${a} ${b}`,
  );
  await expect(panel.getByTestId("rise-percent-line")).toHaveCount(0);
  await expect(panel.getByTestId("rise-percent-rise")).toHaveText("Økning: ?");
  for (let i = 1; i < 3; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
    // Each step comes from the service: wait for it before looking.
    await expect(panel.getByTestId("help-step-text")).toContainText(
      `Steg ${i + 1} av 3`,
    );
    if (i === 1)
      await expect(panel.getByTestId("rise-percent-rise")).toHaveText(
        `Økning: ${d} kr`,
      );
  }
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("rise-percent-rise")).toHaveText(
    `Økning: ${d} kr`,
  );
  await expect(panel.getByTestId("rise-percent-share")).toHaveText(
    `${x}\u00a0%`,
  );
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/numbers.rise-percent.check");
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

// Whatever the draw, ask the most parts with the widest labels, and the narrowest rises: 500 kr to 980 kr, 500 kr to
// 520 kr, and 800 kr to 840 kr, seeds 70, 206, and 141 of the largest family. The instance and its steps both come from
// the service.
for (const [seed, words, rise, share, lines] of [
  ["70", "En sykkel kostet 500 kr. Nå koster den 980 kr.", "Økning: 480 kr", "96\u00a0%", 47],
  ["206", "En sykkel kostet 500 kr. Nå koster den 520 kr.", "Økning: 20 kr", "4\u00a0%", 24],
  ["141", "En sykkel kostet 800 kr. Nå koster den 840 kr.", "Økning: 40 kr", "5\u00a0%", 19],
] as const) {
  test(`4. the help's last step for seed ${seed} fits a phone without sideways scrolling`, async ({
    page,
  }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.route(
      /\/api\/instances\/numbers\.rise-percent\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
      async (route) => {
        const url = new URL(route.request().url());
        url.pathname = url.pathname.replace(
          /numbers\.rise-percent\.[a-z-]+\/1\/\d+/,
          `numbers.rise-percent.rise-percent-large/1/${seed}`,
        );
        await route.continue({ url: url.toString() });
      },
    );
    await page.goto("/practice/numbers.rise-percent");
    await expect(page.getByTestId("prompt")).toContainText(words);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 3; i++) {
      await panel.getByTestId("help-next").click();
      await expect(panel.getByTestId("help-step-text")).toContainText(
        `Steg ${i + 1} av 3`,
      );
    }
    await expect(panel.getByTestId("rise-percent-rise")).toHaveText(rise);
    await expect(panel.getByTestId("rise-percent-share")).toHaveText(share);
    await expect(panel.getByTestId("rise-percent-line")).toHaveCount(lines);
    // Every label stays inside the strip's own figure, not only inside the page.
    const figure = await panel.getByTestId("rise-percent-strip").boundingBox();
    for (const label of [panel.getByTestId("rise-percent-old"), panel.getByTestId("rise-percent-now"), panel.getByTestId("rise-percent-rise"), panel.getByTestId("rise-percent-share")]) {
      const box = await label.boundingBox();
      expect(box!.x).toBeGreaterThanOrEqual(figure!.x);
      expect(box!.x + box!.width).toBeLessThanOrEqual(figure!.x + figure!.width);
    }
    // The old price's 100 % and the answer's percent share the top row and never meet.
    const old = await panel.getByTestId("rise-percent-old").boundingBox();
    const percent = await panel.getByTestId("rise-percent-share").boundingBox();
    expect(old!.x + old!.width).toBeLessThan(percent!.x);
    for (const part of [
      panel.getByTestId("rise-percent-strip"),
      panel.getByTestId("rise-percent-working"),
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
  await page.goto("/lessons/rise-percent");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(1);
  const next = page.getByTestId("step-visual-next");
  while (await next.isEnabled()) await next.click();
  await expect(page.getByTestId("rise-percent-rise")).toHaveText(
    "Økning: 100 kr",
  );
  await expect(page.getByTestId("rise-percent-share")).toHaveText("25\u00a0%");
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
