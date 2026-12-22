// specs/039: a price cut by a percent, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from the words a sighted learner reads: a kr cut by b %. */
async function question(page: Page) {
  const text =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const numbers = (text.match(/\d+/g) ?? []).map(Number);
  expect(numbers).toHaveLength(2);
  const [a = 0, b = 0] = numbers;
  const cut = (a * b) / 100;
  return { a, b, cut, x: a - cut };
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

test("1. practice is judged by the service, and the cut is named", async ({
  page,
}) => {
  await page.goto("/practice/numbers.discount");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "discount",
  );
  await expect(page.getByLabel("Svar i kr")).toBeVisible();
  const { cut, x } = await question(page);
  if (cut !== x) {
    await check(page, cut);
    await expect(page.getByTestId("result")).toContainText("Det er avslaget.");
  }
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help marks the cut, gives it in kroner, and the new price on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/numbers.discount");
  const { a, b, cut, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("discount-strip")).toHaveAttribute(
    "data-values",
    `${a} ${b}`,
  );
  await expect(panel.getByTestId("discount-x")).toHaveCount(0);
  const steps = cut === x ? 2 : 3;
  for (let i = 1; i < steps; i++) {
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
  }
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("discount-cut")).toContainText(`${cut} kr`);
  await expect(panel.getByTestId("discount-x")).toHaveText(`${x} kr`);
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/numbers.discount.check");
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

// Whatever the draw, ask the deepest cut, 800 kr by 90 %, seed 28 of the largest family, and 900 kr by 30 %, seed
// 213: the instance and its steps both come from the service.
for (const [seed, words, last] of [
  ["28", "En jakke koster 800 kr.", "80 kr"],
  ["213", "En jakke koster 900 kr.", "630 kr"],
] as const) {
  test(`4. the help's last step for seed ${seed} fits a phone without sideways scrolling`, async ({
    page,
  }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.route(
      /\/api\/instances\/numbers\.discount\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
      async (route) => {
        const url = new URL(route.request().url());
        url.pathname = url.pathname.replace(
          /numbers\.discount\.[a-z-]+\/1\/\d+/,
          `numbers.discount.discount-large/1/${seed}`,
        );
        await route.continue({ url: url.toString() });
      },
    );
    await page.goto("/practice/numbers.discount");
    await expect(page.getByTestId("prompt")).toContainText(words);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 3; i++) {
      await panel.getByTestId("help-next").click();
      // A click while a step loads asks for the same step again: wait for each.
      await expect(panel.getByTestId("help-step-text")).toContainText(new RegExp(`(Steg|Step) ${i + 1} `));
    }
    await expect(panel.getByTestId("discount-x")).toHaveText(last);
    const x = await panel.getByTestId("discount-x").boundingBox();
    const cut = await panel.getByTestId("discount-cut").boundingBox();
    // The new price sits on its own row, under the cut.
    expect(x!.y).toBeGreaterThanOrEqual(cut!.y + cut!.height);
    for (const part of [
      panel.getByTestId("discount-strip"),
      panel.getByTestId("discount-working"),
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
  await page.goto("/lessons/discount");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("discount-x")).toHaveText(["300 kr", "40 kr"]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
