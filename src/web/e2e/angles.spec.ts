// specs/032: angles, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from its figure: the angles given and the figure, 0 a line, 1 a triangle, 2 a point. */
async function question(page: Page) {
  const figure = page.getByTestId("prompt").getByTestId("angle-figure");
  const kind = Number(await figure.getAttribute("data-kind"));
  const [a = 0, b = 0] = ((await figure.getAttribute("data-angles")) ?? "")
    .split(" ")
    .map(Number);
  return { a, b, kind, x: (kind === 2 ? 360 : 180) - a - b };
}

type Slip = "total" | "one" | "added" | "same" | "generic";

/** Angles.Slip, so the test knows the code an answer gets. */
function slip(
  { a, b, kind, x }: { a: number; b: number; kind: number; x: number },
  v: number,
): Slip {
  const full = x + a + b;
  if ([90, 180, 360].some((t) => t !== full && v === t - a - b && v > 0))
    return "total";
  if (kind !== 0 && (v === full - a || v === full - b)) return "one";
  if (kind !== 0 && v === a + b) return "added";
  if (v === a || (kind !== 0 && v === b)) return "same";
  return "generic";
}

const FEEDBACK: Record<Slip, string> = {
  total: "Sjekk hva vinklene er til sammen",
  one: "Du har trukket fra bare én av vinklene",
  added: "Du har lagt sammen vinklene du kjenner",
  same: "Vinkelen som mangler, er ikke like stor",
  generic: "Ikke riktig ennå.",
};

async function check(page: Page, answer: number) {
  await page.getByTestId("answer").fill(`${answer}`);
  await page.getByTestId("check").click();
}

test("1. practice is judged by the service, and an angle given back is named", async ({
  page,
}) => {
  await page.goto("/practice/geometry.angles");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "missing-angle",
  );
  await expect(page.getByTestId("prompt").getByTestId("angle-x")).toHaveText(
    "?",
  );
  const asked = await question(page);
  // Whatever the draw, answer one of the angles given, and expect the code the service gives it (PR 113 review): 45° on
  // a line is also 90° − 45°, a wrong total, and 90° on a line is the answer itself.
  const v = asked.a === asked.x ? asked.a + 1 : asked.a;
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

test("2. help draws the figure, then the working, and the angle on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/geometry.angles");
  const asked = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await expect(panel.getByTestId("angle-x")).toHaveText("?");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("angle-figure")).toHaveAttribute(
    "role",
    "img",
  );
  await expect(panel.getByTestId("angle-working")).toHaveCount(0);
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  if (asked.kind !== 0) {
    // A triangle or a point adds the angles given first.
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("angle-working")).toContainText(
      `${asked.a}° + ${asked.b}°`,
    );
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  }
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("angle-x")).toHaveText(`${asked.x}°`);
  await expect(panel.getByTestId("angle-working")).toContainText(
    `= ${asked.x}°`,
  );
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/geometry.angles.check");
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

test("4. the lesson's figures fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/angles");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(3);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("angle-working")).toHaveCount(3);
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
  // Each figure stays inside the lesson's text column, its labels too.
  const overhang = await page.evaluate(() => {
    const lesson = document.querySelector('[data-testid="lesson-page"]')!;
    const right =
      lesson.getBoundingClientRect().right -
      parseFloat(getComputedStyle(lesson).paddingRight);
    return Math.max(
      ...[...lesson.querySelectorAll('[data-testid="angle-figure"] text')].map(
        (t) => t.getBoundingClientRect().right - right,
      ),
    );
  });
  expect(overhang).toBeLessThanOrEqual(0);
});
