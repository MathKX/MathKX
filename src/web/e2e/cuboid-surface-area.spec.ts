// specs/035: the surface area of a box, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from its figure: the box's length, width, and height, and its surface area. */
async function question(page: Page) {
  const sides =
    (await page
      .getByTestId("prompt")
      .getByTestId("cuboid-figure")
      .getAttribute("data-sides")) ?? "";
  const [a = 0, b = 0, c = 0] = sides.split(" ").map(Number);
  return { a, b, c, x: 2 * (a * b + a * c + b * c) };
}

type Slip = "half" | "volume" | "face" | "pair" | "generic";

/** CuboidSurface.Slip, so the test knows the code an answer gets. */
function slip(
  { a, b, c }: { a: number; b: number; c: number },
  v: number,
): Slip {
  const faces = [a * b, a * c, b * c];
  if (v === a * b + a * c + b * c) return "half";
  if (v === a * b * c) return "volume";
  if (faces.includes(v)) return "face";
  if (faces.some((f) => v === 2 * f)) return "pair";
  return "generic";
}

const FEEDBACK: Record<Slip, string> = {
  half: "Det er arealet av tre sideflater, én fra hvert par.",
  volume: "Det er volumet av boksen.",
  face: "Det er arealet av én sideflate.",
  pair: "Det er arealet av to like sideflater.",
  generic: "Ikke riktig ennå.",
};

async function check(page: Page, answer: number) {
  await page.getByTestId("answer").fill(`${answer}`);
  await page.getByTestId("check").click();
}

test("1. practice is judged by the service, and the volume is named", async ({
  page,
}) => {
  await page.goto("/practice/geometry.cuboid-surface-area");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "cuboid-surface",
  );
  await expect(page.getByLabel("Svar i cm²")).toBeVisible();
  const asked = await question(page);
  // Whatever the draw, answer the volume, and expect the code the service gives it: for a cube of 6, the volume is the
  // answer, and for some boxes it is also half the surface.
  const volume = asked.a * asked.b * asked.c;
  const v = volume === asked.x ? asked.x + 1 : volume;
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

test("2. help marks each pair of faces in turn and adds them on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/geometry.cuboid-surface-area");
  const { a, b, c, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  const working = panel.getByTestId("surface-working").getByRole("listitem");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("cuboid-figure")).toHaveAttribute(
    "role",
    "img",
  );
  await expect(panel.getByTestId("cuboid-face")).toHaveCount(0);
  const lines = [
    `${a} · ${b} = ${a * b}`,
    `${a} · ${c} = ${a * c}`,
    `${b} · ${c} = ${b * c}`,
  ];
  for (const [i, face] of (["top", "front", "side"] as const).entries()) {
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("cuboid-face")).toHaveAttribute(
      "data-face",
      face,
    );
    await expect(working).toHaveText(lines.slice(0, i + 1));
    await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  }
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("cuboid-face")).toHaveCount(0);
  await expect(working.last()).toHaveText(
    `2 · ${a * b} + 2 · ${a * c} + 2 · ${b * c} = ${x} cm²`,
  );
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/geometry.cuboid-surface-area.check");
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

test("4. the largest box's last step of help fits a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  // Whatever the draw, ask the box 10 by 10 by 10, seed 411 of the largest family, whose last line of working is the
  // longest: its instance and its steps both come from the service (PR 116 review).
  await page.route(
    /\/api\/instances\/geometry\.cuboid-surface-area\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
    async (route) => {
      const url = new URL(route.request().url());
      url.pathname = url.pathname.replace(
        /geometry\.cuboid-surface-area\.[a-z-]+\/1\/\d+/,
        "geometry.cuboid-surface-area.surface-large/1/411",
      );
      await route.continue({ url: url.toString() });
    },
  );
  await page.goto("/practice/geometry.cuboid-surface-area");
  await expect(
    page.getByTestId("prompt").getByTestId("cuboid-figure"),
  ).toHaveAttribute("data-sides", "10 10 10");
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 5; i++) {
    await panel.getByTestId("help-next").click();
    // A click while a step loads asks for the same step again: wait for each.
    await expect(panel.getByTestId("help-step-text")).toContainText(new RegExp(`(Steg|Step) ${i + 1} `));
  }
  const total = panel
    .getByTestId("surface-working")
    .getByRole("listitem")
    .last();
  await expect(total).toHaveText("2 · 100 + 2 · 100 + 2 · 100 = 600 cm²");
  await expect(total).toBeVisible();
  const box = await total.boundingBox();
  expect(box!.x + box!.width).toBeLessThanOrEqual(320);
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
  await page.goto("/lessons/cuboid-surface-area");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("surface-working")).toHaveCount(2);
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
      ...[
        ...lesson.querySelectorAll(
          '[data-testid="cuboid-figure"] text, [data-testid="surface-working"] li',
        ),
      ].map((t) => {
        const r = t.getBoundingClientRect();
        return Math.max(r.right - right, left - r.left);
      }),
    );
  });
  expect(overhang).toBeLessThanOrEqual(0);
});
