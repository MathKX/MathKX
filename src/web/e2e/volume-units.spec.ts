// specs/030: units of volume, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

const UNITS: Record<string, number> = { ml: 1, cl: 10, dl: 100, l: 1000 };

/** The question on screen, from what it writes: "Gjør om 3 l til dl.". */
async function question(page: Page) {
  const written =
    (await page
      .getByTestId("prompt")
      .locator(".mkx-words-question")
      .textContent()) ?? "";
  const match = /Gjør om (\d+) (ml|cl|dl|l) til (ml|cl|dl|l)\.$/.exec(written);
  if (!match) throw new Error(`not a question on units of volume: ${written}`);
  const [a, from, to] = [
    Number(match[1]),
    UNITS[match[2] ?? ""] ?? 0,
    UNITS[match[3] ?? ""] ?? 0,
  ];
  return { a, x: (a * from) / to };
}

async function check(page: Page, answer: number) {
  await page.getByTestId("answer").fill(`${answer}`);
  await page.getByTestId("check").click();
}

test("1. practice is judged by the service, and the number unchanged is named", async ({
  page,
}) => {
  await page.goto("/practice/geometry.volume-units");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "volume-unit",
  );
  const asked = await question(page);
  await check(page, asked.a);
  await expect(page.getByTestId("result")).toContainText("Tallet må endre seg");
  await check(page, asked.x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help marks both units, then the steps between, and the volume on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/geometry.volume-units");
  const asked = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await expect(panel.getByTestId("volume-question")).toBeVisible();
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("volume-marked")).toHaveCount(2);
  await expect(panel.getByTestId("volume-working")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("volume-working")).toBeVisible();
  await expect(panel.getByTestId("volume-working")).not.toContainText("=");
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("volume-working")).toContainText(
    `= ${asked.x}\u00a0`,
  );
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/geometry.volume-units.check");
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

test("4. the lesson's ladders fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/volume-units");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    await next.click();
    await next.click();
  }
  await expect(page.getByTestId("volume-working")).toHaveCount(2);
  expect(
    await page.evaluate(
      () =>
        document.documentElement.scrollWidth -
        document.documentElement.clientWidth,
    ),
  ).toBeLessThanOrEqual(0);
  // No heading runs past its box: a long word on CI's wider fonts scrolled the page sideways (PR 105 CI).
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
  // Each ladder stays inside the lesson's text column, with room for a font 15 % wider than this machine's.
  const overhang = await page.evaluate(() => {
    const lesson = document.querySelector('[data-testid="lesson-page"]')!;
    const right =
      lesson.getBoundingClientRect().right -
      parseFloat(getComputedStyle(lesson).paddingRight);
    const rungs = [...lesson.querySelectorAll(".mkx-ladder__steps li")].map(
      (li) => {
        const parts = [...li.children].map((c) => c.getBoundingClientRect());
        const left = Math.min(...parts.map((p) => p.left));
        const end = Math.max(...parts.map((p) => p.right));
        return left + (end - left) * 1.15 - right;
      },
    );
    return Math.max(...rungs);
  });
  expect(overhang).toBeLessThanOrEqual(0);
});
