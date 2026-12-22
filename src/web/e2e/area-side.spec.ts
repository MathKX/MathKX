// specs/041: a side from the area, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from the words a sighted learner reads: an area a and a side b (and the 2 of cm²). */
async function question(page: Page) {
  const text =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const numbers = (text.replace("cm²", "cm").match(/\d+/g) ?? []).map(Number);
  expect(numbers).toHaveLength(2);
  const [a = 0, b = 0] = numbers;
  return { a, b, x: a / b };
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

test("1. practice is judged by the service, and the area times the side is named", async ({
  page,
}) => {
  await page.goto("/practice/geometry.area-side");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "area-side",
  );
  await expect(page.getByLabel("Svar i cm")).toBeVisible();
  const { a, b, x } = await question(page);
  await check(page, a * b);
  await expect(page.getByTestId("result")).toContainText(
    "Det er arealet ganget med siden.",
  );
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help lays one row, and fills the rows and names the other side on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/geometry.area-side");
  const { a, b, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("width-rectangle")).toHaveAttribute(
    "data-values",
    `${a} ${b}`,
  );
  await expect(panel.getByTestId("width-other")).toHaveText("?");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("width-row-cell")).toHaveCount(b);
  await expect(panel.getByTestId("width-cell")).toHaveCount(0);
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("width-cell")).toHaveCount(a - b);
  await expect(panel.getByTestId("width-other")).toHaveText(`${x} cm`);
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/geometry.area-side.check");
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

test("4. the help's last step for the largest rectangle fits a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  // Whatever the draw, ask 132 cm² with a side of 11 cm, seed 29 of the largest family: 12 rows of 11 squares. The
  // instance and its steps both come from the service.
  await page.route(
    /\/api\/instances\/geometry\.area-side\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
    async (route) => {
      const url = new URL(route.request().url());
      url.pathname = url.pathname.replace(
        /geometry\.area-side\.[a-z-]+\/1\/\d+/,
        "geometry.area-side.area-side-large/1/29",
      );
      await route.continue({ url: url.toString() });
    },
  );
  await page.goto("/practice/geometry.area-side");
  await expect(page.getByTestId("prompt")).toContainText(
    "Et rektangel har areal 132",
  );
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await panel.getByTestId("help-next").click();
    // A click while a step loads asks for the same step again: wait for each.
    await expect(panel.getByTestId("help-step-text")).toContainText(new RegExp(`(Steg|Step) ${i + 1} `));
  }
  await expect(panel.getByTestId("width-other")).toHaveText("12 cm");
  for (const part of [
    panel.getByTestId("width-rectangle"),
    panel.getByTestId("width-working"),
    panel.getByTestId("width-other"),
  ]) {
    const box = await part.boundingBox();
    expect(box!.x).toBeGreaterThanOrEqual(0);
    expect(box!.x + box!.width).toBeLessThanOrEqual(320);
  }
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
});

test("5. the lesson's rectangles fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/area-side");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("width-other")).toHaveText(["4 cm", "7 cm"]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
