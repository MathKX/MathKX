// specs/043: the missing number from the mean, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from the words a sighted learner reads: the mean a and two numbers b and c. */
async function question(page: Page) {
  const text =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const numbers = (text.match(/\d+/g) ?? []).map(Number);
  expect(numbers).toHaveLength(3);
  const [a = 0, b = 0, c = 0] = numbers;
  return { a, b, c, x: 3 * a - b - c };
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

test("1. practice is judged by the service, and the total of all three is named", async ({
  page,
}) => {
  await page.goto("/practice/statistics.mean-missing");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "mean-missing",
  );
  const { a, x } = await question(page);
  await check(page, 3 * a);
  await expect(page.getByTestId("result")).toContainText(
    "Det er summen av alle tre tallene.",
  );
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help finds the total and the two given, and draws the third bar on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/statistics.mean-missing");
  const { a, b, c, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  const next = async (n: number) => {
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(
      `Steg ${n} av 3`,
    );
  };
  await next(1);
  await expect(panel.getByTestId("mean-bars")).toHaveAttribute(
    "data-values",
    `${b} ${c} ?`,
  );
  await expect(panel.getByTestId("mean-x")).toHaveText(`${a}`);
  await expect(panel.getByTestId("mean-unknown")).toHaveText("?");
  await next(2);
  await expect(panel.getByTestId("missing-working")).toContainText(
    `3 · ${a} = ${3 * a}`,
  );
  await expect(panel.getByTestId("missing-working")).toContainText(
    `${b} + ${c} = ${b + c}`,
  );
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await next(3);
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("mean-bars")).toHaveAttribute(
    "data-values",
    `${b} ${c} ${x}`,
  );
  await expect(panel.getByTestId("mean-unknown")).toHaveCount(0);
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/statistics.mean-missing.check");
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

test("4. the help for the largest numbers fits a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  // Whatever the draw, ask the mean 60 of 45, 50, and a third, seed 4084 of the largest family.
  await page.route(
    /\/api\/instances\/statistics\.mean-missing\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
    async (route) => {
      const url = new URL(route.request().url());
      url.pathname = url.pathname.replace(
        /statistics\.mean-missing\.[a-z-]+\/1\/\d+/,
        "statistics.mean-missing.mean-missing-large/1/4084",
      );
      await route.continue({ url: url.toString() });
    },
  );
  await page.goto("/practice/statistics.mean-missing");
  await expect(page.getByTestId("prompt")).toContainText(
    "Gjennomsnittet av tre tall er 60",
  );
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(
      `Steg ${i + 1} av 3`,
    );
    for (const part of [
      panel.getByTestId("mean-bars"),
      panel.getByTestId("mean-x"),
    ]) {
      const box = await part.boundingBox();
      expect(box!.x).toBeGreaterThanOrEqual(0);
      expect(box!.x + box!.width).toBeLessThanOrEqual(320);
    }
  }
  await expect(panel.getByTestId("mean-bars")).toHaveAttribute(
    "data-values",
    "45 50 85",
  );
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
});

test("5. the lesson's bars fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/mean-missing");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("mean-bars")).toHaveCount(2);
  expect(
    await page
      .getByTestId("mean-bars")
      .evaluateAll((bars) => bars.map((b) => b.getAttribute("data-values"))),
  ).toEqual(["3 5 10", "7 9 14"]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
