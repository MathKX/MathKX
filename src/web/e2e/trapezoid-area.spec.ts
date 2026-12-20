// specs/050: the area of a trapezoid, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from its figure: the trapezoid's parallel sides and height, and its area. */
async function question(page: Page) {
  const sides =
    (await page
      .getByTestId("prompt")
      .getByTestId("trapezoid-area-figure")
      .getAttribute("data-sides")) ?? "";
  const [a = 0, b = 0, c = 0] = sides.split(" ").map(Number);
  return { a, b, c, x: ((a + b) * c) / 2 };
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

test("1. practice is judged by the service, and the whole parallelogram is named", async ({
  page,
}) => {
  await page.goto("/practice/geometry.trapezoid-area");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "trapezoid-area",
  );
  await expect(page.getByLabel("Svar i cm²")).toBeVisible();
  const { a, b, c, x } = await question(page);
  await check(page, (a + b) * c);
  await expect(page.getByTestId("result")).toContainText(
    "Det er hele parallellogrammet, to trapeser.",
  );
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help puts a copy beside it, gives the parallelogram, and names the area on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/geometry.trapezoid-area");
  const { a, b, c, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 1 av 4");
  await expect(panel.getByTestId("trapezoid-area-figure")).toHaveAttribute(
    "role",
    "img",
  );
  await expect(panel.getByTestId("trapezoid-area-copy")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 2 av 4");
  await expect(panel.getByTestId("trapezoid-area-copy")).toBeVisible();
  await expect(panel.getByTestId("trapezoid-area-working")).toHaveText(
    `${a} + ${b} = ${a + b} cm`,
  );
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 3 av 4");
  await expect(panel.getByTestId("trapezoid-area-working")).toHaveText(
    `${a + b} · ${c} = ${(a + b) * c} cm²`,
  );
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("trapezoid-area-working")).toHaveText(
    `${(a + b) * c} : 2 = ${x} cm²`,
  );
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/geometry.trapezoid-area.check");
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

// Whatever the draw, ask the widest trapezoid, 12 and 11 cm with a height of 10, seed 535 of the largest family, whose
// copy makes a parallelogram 23 cm long; and a narrow, tall one, 4 and 1 cm with a height of 8, seed 141 of the middle
// one: the instance and its steps both come from the service.
for (const [target, sides, last] of [
  ["trapezoid-large/1/535", "12 11 10 1", "230 : 2 = 115 cm²"],
  ["trapezoid-medium/1/141", "4 1 8 1", "40 : 2 = 20 cm²"],
] as const) {
  test(`4. every help step for ${sides.split(" ").slice(0, 3).join(", ")} fits a phone without sideways scrolling`, async ({
    page,
  }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.route(
      /\/api\/instances\/geometry\.trapezoid-area\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
      async (route) => {
        const url = new URL(route.request().url());
        url.pathname = url.pathname.replace(
          /geometry\.trapezoid-area\.[a-z-]+\/1\/\d+/,
          `geometry.trapezoid-area.${target}`,
        );
        await route.continue({ url: url.toString() });
      },
    );
    await page.goto("/practice/geometry.trapezoid-area");
    await expect(
      page.getByTestId("prompt").getByTestId("trapezoid-area-figure"),
    ).toHaveAttribute("data-sides", sides);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 4; i++) {
      await panel.getByTestId("help-next").click();
      await expect(panel.getByTestId("help-step-text")).toContainText(
        `Steg ${i + 1} av 4`,
      );
      const labels = await panel
        .getByTestId("trapezoid-area-figure")
        .locator("text")
        .all();
      for (const label of labels) {
        const r = await label.boundingBox();
        expect(r!.x).toBeGreaterThanOrEqual(0);
        expect(r!.x + r!.width).toBeLessThanOrEqual(320);
      }
      expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
    }
    const working = panel.getByTestId("trapezoid-area-working");
    await expect(working).toHaveText(last);
    const box = await working.boundingBox();
    expect(box!.x + box!.width).toBeLessThanOrEqual(320);
  });
}

test("5. the lesson's trapezoids fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/trapezoid-area");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("trapezoid-area-working")).toHaveText([
    "32 : 2 = 16 cm²",
    "40 : 2 = 20 cm²",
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
          '[data-testid="trapezoid-area-figure"] text, [data-testid="trapezoid-area-working"]',
        ),
      ].map((t) => {
        const r = t.getBoundingClientRect();
        return Math.max(r.right - right, left - r.left);
      }),
    );
  });
  expect(overhang).toBeLessThanOrEqual(0);
});
