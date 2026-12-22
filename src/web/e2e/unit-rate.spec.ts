// specs/037: going through one, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/**
 * The question on screen, from the words a sighted learner reads, not the copy a screen reader hears: a tickets for b
 * kr, and the price of c (PR 118 review).
 */
async function question(page: Page) {
  const text =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const numbers = (text.match(/\d+/g) ?? []).map(Number);
  expect(numbers).toHaveLength(3);
  const [a = 0, b = 0, c = 0] = numbers;
  return { a, b, c, one: b / a, x: c * (b / a) };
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

test("1. practice is judged by the service, and the price of one is named", async ({
  page,
}) => {
  await page.goto("/practice/numbers.unit-rate");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "unit-rate",
  );
  await expect(page.getByLabel("Svar i kr")).toBeVisible();
  const { one, x } = await question(page);
  await check(page, one);
  await expect(page.getByTestId("result")).toContainText(
    "Det er prisen for én billett.",
  );
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help adds a row for one, and the price asked about on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/numbers.unit-rate");
  const { a, b, c, one, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  const table = panel.getByRole("table", {
    name: "Antall billetter og hva de koster",
  });
  await expect(table.getByRole("row")).toHaveCount(3);
  await expect(panel.getByTestId("rate-row-asked")).toHaveText(`${c}?`);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("rate-row-one")).toHaveText(`1${one} kr`);
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("rate-row-asked")).toHaveText(`${c}${x} kr`);
  await expect(panel.getByTestId("rate-row-given")).toHaveText(`${a}${b} kr`);
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/numbers.unit-rate.check");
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

// Whatever the draw, ask the largest question, 10 tickets for 500 kr and then 12, seed 1236 of the largest family:
// the instance and its steps both come from the service.
test("4. the help's last step for the largest question fits a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.route(
    /\/api\/instances\/numbers\.unit-rate\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
    async (route) => {
      const url = new URL(route.request().url());
      url.pathname = url.pathname.replace(
        /numbers\.unit-rate\.[a-z-]+\/1\/\d+/,
        "numbers.unit-rate.rate-large/1/1236",
      );
      await route.continue({ url: url.toString() });
    },
  );
  await page.goto("/practice/numbers.unit-rate");
  await expect(page.getByTestId("prompt")).toContainText(
    "10 billetter koster 500 kr. Hva koster 12 billetter?",
  );
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await panel.getByTestId("help-next").click();
    // A click while a step loads asks for the same step again: wait for each.
    await expect(panel.getByTestId("help-step-text")).toContainText(new RegExp(`(Steg|Step) ${i + 1} `));
  }
  await expect(panel.getByTestId("rate-working")).toHaveText(
    "500 : 10 = 5012 · 50 = 600 kr",
  );
  for (const part of [
    panel.getByTestId("rate-table"),
    panel.getByTestId("rate-working"),
  ]) {
    const box = await part.boundingBox();
    expect(box!.x + box!.width).toBeLessThanOrEqual(320);
  }
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
});

test("5. the lesson's tables fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/unit-rate");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("rate-row-asked")).toHaveText([
    "520 kr",
    "763 kr",
  ]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
