// specs/049: the area of a parallelogram, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from its figure: the parallelogram's base and height, and its area. */
async function question(page: Page) {
  const sides =
    (await page
      .getByTestId("prompt")
      .getByTestId("parallelogram-area-figure")
      .getAttribute("data-sides")) ?? "";
  const [g = 0, h = 0] = sides.split(" ").map(Number);
  return { g, h, x: g * h };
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

test("1. practice is judged by the service, and the base and height added are named", async ({
  page,
}) => {
  await page.goto("/practice/geometry.parallelogram-area");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "parallelogram-area",
  );
  await expect(page.getByLabel("Svar i cm²")).toBeVisible();
  const { g, h, x } = await question(page);
  await check(page, g + h);
  // The sum can be the area, 2 + 2, or half of it, as 3 + 6 or 4 + 4: a right answer is judged first, then half.
  await expect(page.getByTestId("result")).toContainText(
    g + h === x
      ? "Riktig."
      : x % 2 === 0 && g + h === x / 2
        ? "Det er halvparten av arealet"
        : "Det er grunnlinjen og høyden lagt sammen.",
  );
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help cuts the triangle, moves it, and names the area on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/geometry.parallelogram-area");
  const { g, h, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 1 av 4");
  await expect(panel.getByTestId("parallelogram-area-figure")).toHaveAttribute(
    "role",
    "img",
  );
  await expect(panel.getByTestId("parallelogram-area-cut")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 2 av 4");
  await expect(panel.getByTestId("parallelogram-area-cut")).toBeVisible();
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 3 av 4");
  await expect(panel.getByTestId("parallelogram-area-moved")).toBeVisible();
  await expect(panel.getByTestId("parallelogram-area-working")).toHaveCount(0);
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("parallelogram-area-working")).toHaveText(
    `${g} · ${h} = ${x} cm²`,
  );
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/geometry.parallelogram-area.check");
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

// Whatever the draw, ask the widest parallelogram, 12 by 10 leaning 4, seed 36 of the largest family, and the narrowest,
// 2 by 10, seed 29 of the middle one: the instance and its steps both come from the service.
for (const [target, sides, last] of [
  ["parallelogram-large/1/36", "12 10 4", "12 · 10 = 120 cm²"],
  ["parallelogram-medium/1/29", "2 10 1", "2 · 10 = 20 cm²"],
] as const) {
  test(`4. the help's last step for ${sides.split(" ").slice(0, 2).join(" by ")} fits a phone without sideways scrolling`, async ({
    page,
  }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.route(
      /\/api\/instances\/geometry\.parallelogram-area\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
      async (route) => {
        const url = new URL(route.request().url());
        url.pathname = url.pathname.replace(
          /geometry\.parallelogram-area\.[a-z-]+\/1\/\d+/,
          `geometry.parallelogram-area.${target}`,
        );
        await route.continue({ url: url.toString() });
      },
    );
    await page.goto("/practice/geometry.parallelogram-area");
    await expect(
      page.getByTestId("prompt").getByTestId("parallelogram-area-figure"),
    ).toHaveAttribute("data-sides", sides);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 4; i++) {
      await panel.getByTestId("help-next").click();
      // A click while a step loads asks for the same step again: wait for each.
      await expect(panel.getByTestId("help-step-text")).toContainText(new RegExp(`(Steg|Step) ${i + 1} `));
    }
    const working = panel.getByTestId("parallelogram-area-working");
    await expect(working).toHaveText(last);
    const box = await working.boundingBox();
    expect(box!.x + box!.width).toBeLessThanOrEqual(320);
    const labels = await panel
      .getByTestId("parallelogram-area-figure")
      .locator("text")
      .all();
    for (const label of labels) {
      const r = await label.boundingBox();
      expect(r!.x).toBeGreaterThanOrEqual(0);
      expect(r!.x + r!.width).toBeLessThanOrEqual(320);
    }
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  });
}

test("5. the lesson's parallelograms fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/parallelogram-area");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("parallelogram-area-working")).toHaveText([
    "6 · 4 = 24 cm²",
    "7 · 3 = 21 cm²",
  ]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
  const overhang = await page.evaluate(() => {
    const lesson = document.querySelector('[data-testid="lesson-page"]')!;
    const box = lesson.getBoundingClientRect();
    const style = getComputedStyle(lesson);
    const left = box.left + parseFloat(style.paddingLeft);
    const right = box.right - parseFloat(style.paddingRight);
    return Math.max(
      ...[
        ...lesson.querySelectorAll(
          '[data-testid="parallelogram-area-figure"] text, [data-testid="parallelogram-area-working"]',
        ),
      ].map((t) => {
        const r = t.getBoundingClientRect();
        return Math.max(r.right - right, left - r.left);
      }),
    );
  });
  expect(overhang).toBeLessThanOrEqual(0);
});
