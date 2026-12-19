// specs/044: a price raised by a percent, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from the words a sighted learner reads: a kr raised by b %. */
async function question(page: Page) {
  const text =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const numbers = (text.match(/\d+/g) ?? []).map(Number);
  expect(numbers).toHaveLength(2);
  const [a = 0, b = 0] = numbers;
  const rise = (a * b) / 100;
  return { a, b, rise, x: a + rise };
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

test("1. practice is judged by the service, and the rise is named", async ({
  page,
}) => {
  await page.goto("/practice/numbers.markup");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "markup",
  );
  await expect(page.getByLabel("Svar i kr")).toBeVisible();
  const { rise, x } = await question(page);
  await check(page, rise);
  await expect(page.getByTestId("result")).toContainText("Det er økningen.");
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help adds a part for the rise, gives it in kroner, and the new price on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/numbers.markup");
  const { a, b, rise, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  // The strip draws the question before the first step comes: wait for the step itself (PR 125 review).
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 1 av 3");
  await expect(panel.getByTestId("markup-strip")).toHaveAttribute(
    "data-values",
    `${a} ${b}`,
  );
  await expect(panel.getByTestId("markup-x")).toHaveCount(0);
  for (let i = 1; i < 3; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
    // Each step comes from the service: wait for it before looking.
    await expect(panel.getByTestId("help-step-text")).toContainText(
      `Steg ${i + 1} av 3`,
    );
  }
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("markup-rise")).toContainText(`${rise} kr`);
  await expect(panel.getByTestId("markup-x")).toHaveText(`${x} kr`);
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/numbers.markup.check");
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

// Whatever the draw, ask the largest new price, 1000 kr by 100 %, seed 234 of the largest family, and 650 kr by 40 %,
// seed 442: the instance and its steps both come from the service.
for (const [seed, words, last] of [
  ["234", "En sykkel koster 1000 kr.", "2000 kr"],
  ["442", "En sykkel koster 650 kr.", "910 kr"],
] as const) {
  test(`4. the help's last step for seed ${seed} fits a phone without sideways scrolling`, async ({
    page,
  }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.route(
      /\/api\/instances\/numbers\.markup\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
      async (route) => {
        const url = new URL(route.request().url());
        url.pathname = url.pathname.replace(
          /numbers\.markup\.[a-z-]+\/1\/\d+/,
          `numbers.markup.markup-large/1/${seed}`,
        );
        await route.continue({ url: url.toString() });
      },
    );
    await page.goto("/practice/numbers.markup");
    await expect(page.getByTestId("prompt")).toContainText(words);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 3; i++) {
      await panel.getByTestId("help-next").click();
      await expect(panel.getByTestId("help-step-text")).toContainText(
        `Steg ${i + 1} av 3`,
      );
    }
    await expect(panel.getByTestId("markup-x")).toHaveText(last);
    const x = await panel.getByTestId("markup-x").boundingBox();
    const rise = await panel.getByTestId("markup-rise").boundingBox();
    // The new price sits on its own row, under the rise.
    expect(x!.y).toBeGreaterThanOrEqual(rise!.y + rise!.height);
    for (const part of [
      panel.getByTestId("markup-strip"),
      panel.getByTestId("markup-working"),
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
  await page.goto("/lessons/markup");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("markup-x")).toHaveText(["500 kr", "120 kr"]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
