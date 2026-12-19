// specs/034: the volume of a box, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from its figure: the box's length, width, and height, and its volume. */
async function question(page: Page) {
  const sides =
    (await page
      .getByTestId("prompt")
      .getByTestId("cuboid-figure")
      .getAttribute("data-sides")) ?? "";
  const [a = 0, b = 0, c = 0] = sides.split(" ").map(Number);
  return { a, b, c, x: a * b * c };
}

type Slip = "face" | "added" | "surface" | "generic";

/** Cuboid.Slip, so the test knows the code an answer gets. */
function slip(
  { a, b, c }: { a: number; b: number; c: number },
  v: number,
): Slip {
  if (v === a * b || v === a * c || v === b * c) return "face";
  if (v === a + b + c) return "added";
  if (v === 2 * (a * b + b * c + a * c)) return "surface";
  return "generic";
}

const FEEDBACK: Record<Slip, string> = {
  face: "Det er arealet av én av sideflatene.",
  added: "Det er summen av sidene.",
  surface: "Det er arealet av alle de seks sideflatene.",
  generic: "Ikke riktig ennå.",
};

async function check(page: Page, answer: number) {
  await page.getByTestId("answer").fill(`${answer}`);
  await page.getByTestId("check").click();
}

test("1. practice is judged by the service, and the sides added are named", async ({
  page,
}) => {
  await page.goto("/practice/geometry.cuboid-volume");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "cuboid-volume",
  );
  await expect(page.getByLabel("Svar i cm³")).toBeVisible();
  const asked = await question(page);
  // Whatever the draw, answer the sides added, and expect the code the service gives it: with a side of 1, the sum may
  // also be a face, or even the answer.
  const v =
    asked.a + asked.b + asked.c === asked.x
      ? asked.x + 1
      : asked.a + asked.b + asked.c;
  await check(page, v);
  await expect(page.getByTestId("result")).toContainText(
    FEEDBACK[slip(asked, v)],
  );
  await check(page, asked.x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help draws the box, then the bottom layer, and the volume on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/geometry.cuboid-volume");
  const asked = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("cuboid-figure")).toHaveAttribute(
    "role",
    "img",
  );
  await expect(panel.getByTestId("cuboid-layer")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("cuboid-layer")).toHaveCount(1);
  // A box 1 cm high marks its one layer without counting it, since that count is the answer (PR 115 review).
  if (asked.c === 1)
    await expect(panel.getByTestId("cuboid-working")).toHaveCount(0);
  else
    await expect(panel.getByTestId("cuboid-working")).toHaveText(
      `${asked.a} · ${asked.b} = ${asked.a * asked.b}`,
    );
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("cuboid-working")).toHaveText(
    `${asked.a * asked.b} · ${asked.c} = ${asked.x} cm³`,
  );
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/geometry.cuboid-volume.check");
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

test("4. the tallest, narrowest box keeps its labels on a phone", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  // Whatever the draw, show the box 2 by 2 by 10: only how it is drawn is checked here.
  await page.route(
    /\/api\/instances\/geometry\.cuboid-volume\.[a-z-]+\/1\/\d+$/,
    async (route) => {
      const response = await route.fetch();
      const body = await response.json();
      await route.fulfill({
        response,
        json: { ...body, a: 2, b: 2, c: 10, prompt: "cuboid(2, 2, 10)" },
      });
    },
  );
  await page.goto("/practice/geometry.cuboid-volume");
  const figure = page.getByTestId("prompt").getByTestId("cuboid-figure");
  await expect(figure).toHaveAttribute("data-sides", "2 2 10");
  const outside = await figure.evaluate(
    (svg) =>
      [...svg.querySelectorAll("text")].filter((t) => {
        const r = t.getBoundingClientRect();
        return r.left < 0 || r.right > document.documentElement.clientWidth;
      }).length,
  );
  expect(outside).toBe(0);
  expect(
    await page.evaluate(
      () =>
        document.documentElement.scrollWidth -
        document.documentElement.clientWidth,
    ),
  ).toBeLessThanOrEqual(0);
});

test("5. the lesson's boxes fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/cuboid-volume");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("cuboid-working")).toHaveCount(2);
  expect(
    await page.evaluate(
      () =>
        document.documentElement.scrollWidth -
        document.documentElement.clientWidth,
    ),
  ).toBeLessThanOrEqual(0);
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
      ...[...lesson.querySelectorAll('[data-testid="cuboid-figure"] text')].map(
        (t) => {
          const r = t.getBoundingClientRect();
          return Math.max(r.right - right, left - r.left);
        },
      ),
    );
  });
  expect(overhang).toBeLessThanOrEqual(0);
});
