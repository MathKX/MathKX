// specs/051: putting a number in an expression, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from what the prompt shows: a·x + b, the value of x, and the answer. */
async function question(page: Page) {
  const shown =
    (await page.getByTestId("prompt").locator(".mkx-words-question").textContent()) ?? "";
  const [, a = "0", b = "0", c = "0"] =
    /(\d+)x\+(\d+)=\?.*x=(\d+)/.exec(shown.replace(/\s/g, "")) ?? [];
  const [na, nb, nc] = [Number(a), Number(b), Number(c)];
  return { a: na, b: nb, c: nc, x: na * nc + nb };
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

test("1. practice is judged by the service, and the numbers side by side are named", async ({
  page,
}) => {
  await page.goto("/practice/algebra.substitution");
  await expect(page.getByTestId("prompt")).toHaveAttribute(
    "data-form",
    "substitution",
  );
  const { a, b, c, x } = await question(page);
  expect(a).toBeGreaterThanOrEqual(2);
  await check(page, Number(`${a}${c}`) + b);
  await expect(page.getByTestId("result")).toContainText(
    `${a}x betyr ${a} · x, så gang dem.`,
  );
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute(
    "data-status",
    "correct",
  );
});

test("2. help swaps x, multiplies, and names the value on the last step only", async ({
  page,
}) => {
  await page.goto("/practice/algebra.substitution");
  const { a, b, c, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  const lines = panel.getByTestId("substitution-line");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 1 av 3");
  await expect(lines).toHaveText([`${a}x + ${b}`, `= ${a} · ${c} + ${b}`]);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 2 av 3");
  await expect(lines).toHaveText([
    `${a}x + ${b}`,
    `= ${a} · ${c} + ${b}`,
    `= ${a * c} + ${b}`,
  ]);
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(lines.last()).toHaveText(`= ${x}`);
});

test("3. the self-check can be answered from what is on the screen", async ({
  page,
}) => {
  await page.goto("/checks/algebra.substitution.check");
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

// Whatever the draw, ask the widest expression, 10x + 50 when x = 10, seed 7976 of the largest family: the instance and
// its steps both come from the service.
test("4. the widest question and its working fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.route(
    /\/api\/instances\/algebra\.substitution\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/,
    async (route) => {
      const url = new URL(route.request().url());
      url.pathname = url.pathname.replace(
        /algebra\.substitution\.[a-z-]+\/1\/\d+/,
        "algebra.substitution.substitute-large/1/7976",
      );
      await route.continue({ url: url.toString() });
    },
  );
  await page.goto("/practice/algebra.substitution");
  expect((await question(page)).x).toBe(150);
  const prompt = await page.getByTestId("prompt").boundingBox();
  expect(prompt!.x + prompt!.width).toBeLessThanOrEqual(320);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(
      `Steg ${i + 1} av 3`,
    );
  }
  for (const line of await panel.getByTestId("substitution-line").all()) {
    const r = await line.boundingBox();
    expect(r!.x + r!.width).toBeLessThanOrEqual(320);
  }
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
});

test("5. the lesson's expressions fit a phone without sideways scrolling", async ({
  page,
}) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/substitution");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(2);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    while (await next.isEnabled()) await next.click();
  }
  await expect(
    page.getByTestId("substitution-step").locator(".mkx-substitution__answer"),
  ).toHaveText(["= 14", "= 16"]);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("h1, h2, h3")]
        .filter((h) => h.scrollWidth > h.clientWidth)
        .map((h) => h.textContent),
    ),
  ).toEqual([]);
});
