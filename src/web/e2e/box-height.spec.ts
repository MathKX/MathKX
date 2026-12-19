// specs/042: a box's height from its volume, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from the words a sighted learner reads: a volume a and a bottom b by c (and the 3 of cm³). */
async function question(page: Page) {
  const text =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const numbers = (text.replace("cm³", "cm").match(/\d+/g) ?? []).map(Number);
  expect(numbers).toHaveLength(3);
  const [a = 0, b = 1, c = 1] = numbers;
  return { a, b, c, x: a / (b * c) };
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

test("1. practice is judged by the service, and the bottom layer is named", async ({
  page,
}) => {
  await page.goto("/practice/geometry.box-height");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "box-height",
  );
  await expect(page.getByLabel("Svar i cm")).toBeVisible();
  const { b, c, x } = await question(page);
  await check(page, b * c);
  await expect(page.getByTestId("result")).toContainText(
    "Det er antallet terninger i bunnlaget.",
  );
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help shades the bottom layer, and draws the box to its height on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/geometry.box-height");
  const { a, b, c, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  // Each step comes from the service: wait for it before looking (PR 123 review).
  const next = async (n: number) => {
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(
      `Steg ${n} av 3`,
    );
  };
  await next(1);
  await expect(panel.getByTestId("cuboid-figure")).toHaveAttribute(
    "data-sides",
    `${b} ${c} ?`,
  );
  await expect(panel.getByTestId("height-volume")).toContainText(`${a}`);
  await expect(panel.getByTestId("cuboid-height")).toHaveText("?");
  await next(2);
  await expect(panel.getByTestId("cuboid-layer")).toBeVisible();
  await expect(panel.getByTestId("height-working")).toHaveText(
    `${b} · ${c} = ${b * c}`,
  );
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await next(3);
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("cuboid-figure")).toHaveAttribute(
    "data-sides",
    `${b} ${c} ${x}`,
  );
  await expect(panel.getByTestId("cuboid-height")).toHaveText(`${x} cm`);
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/geometry.box-height.check");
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

test("4. the help for the largest box fits a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  // Whatever the draw, ask 504 cm³ on a bottom 9 by 7, seed 141 of the largest family. The instance and its steps both
  // come from the service.
  await page.route(
    /\/api\/instances\/geometry\.box-height\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
    async (route) => {
      const url = new URL(route.request().url());
      url.pathname = url.pathname.replace(
        /geometry\.box-height\.[a-z-]+\/1\/\d+/,
        "geometry.box-height.box-height-large/1/141",
      );
      await route.continue({ url: url.toString() });
    },
  );
  await page.goto("/practice/geometry.box-height");
  await expect(page.getByTestId("prompt")).toContainText(
    "En boks har volum 504",
  );
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(
      `Steg ${i + 1} av 3`,
    );
    for (const part of [
      panel.getByTestId("cuboid-figure"),
      panel.getByTestId("height-volume"),
      panel.getByTestId("cuboid-height"),
      panel.getByTestId("cuboid-width"),
    ]) {
      const box = await part.boundingBox();
      expect(box!.x).toBeGreaterThanOrEqual(0);
      expect(box!.x + box!.width).toBeLessThanOrEqual(320);
    }
  }
  await expect(panel.getByTestId("cuboid-height")).toHaveText("8 cm");
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
});

test("5. the lesson's boxes fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/box-height");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("cuboid-height")).toHaveText(["4 cm", "6 cm"]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
