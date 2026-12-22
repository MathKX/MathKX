// specs/040: a side from the perimeter, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from the words a sighted learner reads: a perimeter a and a side b. */
async function question(page: Page) {
  const text =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const numbers = (text.match(/\d+/g) ?? []).map(Number);
  expect(numbers).toHaveLength(2);
  const [a = 0, b = 0] = numbers;
  return { a, b, half: a / 2, x: a / 2 - b };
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

test("1. practice is judged by the service, and half the perimeter is named", async ({
  page,
}) => {
  await page.goto("/practice/geometry.perimeter-side");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "perimeter-side",
  );
  await expect(page.getByLabel("Svar i cm")).toBeVisible();
  const { half, x } = await question(page);
  await check(page, half);
  await expect(page.getByTestId("result")).toContainText(
    "Det er halve omkretsen",
  );
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help marks half the perimeter, and names the other side on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/geometry.perimeter-side");
  const { a, b, half, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("side-sketch")).toHaveAttribute(
    "data-values",
    `${a} ${b}`,
  );
  await expect(panel.getByTestId("side-other")).toHaveText("?");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("side-half")).toBeVisible();
  await expect(panel.getByTestId("side-working")).toContainText(`= ${half}`);
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("side-other")).toHaveText(`${x} cm`);
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/geometry.perimeter-side.check");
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

test("4. the help's last step for the longest sides fits a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  // Whatever the draw, ask 82 cm with a side of 25 cm, seed 1470 of the largest family: the instance and its steps
  // both come from the service.
  await page.route(
    /\/api\/instances\/geometry\.perimeter-side\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
    async (route) => {
      const url = new URL(route.request().url());
      url.pathname = url.pathname.replace(
        /geometry\.perimeter-side\.[a-z-]+\/1\/\d+/,
        "geometry.perimeter-side.perimeter-side-large/1/1470",
      );
      await route.continue({ url: url.toString() });
    },
  );
  await page.goto("/practice/geometry.perimeter-side");
  await expect(page.getByTestId("prompt")).toContainText(
    "Et rektangel har omkrets 82 cm.",
  );
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await panel.getByTestId("help-next").click();
    // A click while a step loads asks for the same step again: wait for each.
    await expect(panel.getByTestId("help-step-text")).toContainText(new RegExp(`(Steg|Step) ${i + 1} `));
  }
  await expect(panel.getByTestId("side-other")).toHaveText("16 cm");
  for (const part of [
    panel.getByTestId("side-sketch"),
    panel.getByTestId("side-working"),
    panel.getByTestId("side-other"),
  ]) {
    const box = await part.boundingBox();
    expect(box!.x).toBeGreaterThanOrEqual(0);
    expect(box!.x + box!.width).toBeLessThanOrEqual(320);
  }
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
});

test("5. the lesson's sketches fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/perimeter-side");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("side-other")).toHaveText(["9 cm", "4 cm"]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
