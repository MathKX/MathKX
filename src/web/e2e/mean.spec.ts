// specs/033: the mean, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from its written words: the three numbers and their mean. */
async function question(page: Page) {
  const text =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const [a = 0, b = 0, c = 0] = (text.match(/\d+/g) ?? []).map(Number);
  return { a, b, c, x: (a + b + c) / 3 };
}

type Slip = "sum" | "half" | "middle" | "range" | "generic";

/** Mean.Slip, so the test knows the code an answer gets. */
function slip(
  { a, b, c }: { a: number; b: number; c: number },
  v: number,
): Slip {
  const sum = a + b + c;
  if (v === sum) return "sum";
  if (sum % 2 === 0 && v === sum / 2) return "half";
  if (v === [a, b, c].sort((p, q) => p - q)[1]) return "middle";
  if (v === Math.max(a, b, c) - Math.min(a, b, c)) return "range";
  return "generic";
}

const FEEDBACK: Record<Slip, string> = {
  sum: "Det er summen av tallene.",
  half: "Det er halvparten av summen.",
  middle: "Det er tallet i midten når du setter tallene i rekkefølge.",
  range: "Det er forskjellen mellom det største og det minste tallet.",
  generic: "Ikke riktig ennå.",
};

async function check(page: Page, answer: number) {
  await page.getByTestId("answer").fill(`${answer}`);
  await page.getByTestId("check").click();
}

test("1. practice is judged by the service, and the sum given back is named", async ({
  page,
}) => {
  await page.goto("/practice/statistics.mean");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "mean");
  const asked = await question(page);
  const v = asked.a + asked.b + asked.c;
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

test("2. help draws the bars, then the sum, and the mean on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/statistics.mean");
  const asked = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("mean-bars")).toHaveAttribute("role", "img");
  await expect(panel.getByTestId("mean-bars")).toHaveAttribute(
    "data-values",
    `${asked.a} ${asked.b} ${asked.c}`,
  );
  await expect(panel.getByTestId("mean-x")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("mean-working")).toHaveText(
    `${asked.a} + ${asked.b} + ${asked.c} = ${asked.a + asked.b + asked.c}`,
  );
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("mean-x")).toHaveText(`${asked.x}`);
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/statistics.mean.check");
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

test("4. the lesson's bars fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/mean");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(page.getByTestId("mean-x")).toHaveCount(2);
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
    const right =
      lesson.getBoundingClientRect().right -
      parseFloat(getComputedStyle(lesson).paddingRight);
    return Math.max(
      ...[...lesson.querySelectorAll('[data-testid="mean-bars"] text')].map(
        (t) => t.getBoundingClientRect().right - right,
      ),
    );
  });
  expect(overhang).toBeLessThanOrEqual(0);
});
