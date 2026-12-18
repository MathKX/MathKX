// specs/017: a fraction of a number and percent, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

const spoken = async (page: Page) => (await page.getByTestId("prompt-spoken").textContent()) ?? "";
const numbers = (text: string) => (text.match(/\d+/g) ?? []).map(Number);
const NAMES = ["half|hal", "third|tredel", "quarter|firedel", "fifth|femdel", "sixth|seksdel", "seventh|sjudel", "eighth|åttedel", "ninth|nidel", "tenth|tidel", "eleventh|ellevedel", "twelfth|tolvdel"].map((name) => new RegExp(name));
/** The denominator a text names: "3 firedeler av 12" gives 4. */
const denominator = (text: string) => NAMES.findIndex((name) => name.test(text)) + 2;

/** The answer to the question on screen, worked out from its words alone. */
async function solve(page: Page): Promise<number> {
  const form = await page.getByTestId("prompt").getAttribute("data-form");
  if (form === "hundred-grid") return page.getByTestId("prompt").locator(".mkx-fraction__part--coloured").count();
  const text = await spoken(page);
  const [first = 0, second = 0] = numbers(text);
  if (form === "fraction-of") return (first * second) / denominator(text);
  if (form === "fraction-percent") return (first * 100) / denominator(text);
  return (first * second) / 100;
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

test("1. each skill's practice is judged by the service", async ({ page }) => {
  for (const [skill, form] of [["numbers.fraction-of-a-number", "fraction-of"], ["numbers.percent", "hundred-grid"], ["numbers.percent-of-a-number", "percent-of"]] as const) {
    await page.goto(`/practice/${skill}`);
    await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", form);
    await check(page, "999");
    await expect(page.getByTestId("result")).toHaveAttribute("data-status", "incorrect");
    await check(page, String(await solve(page)));
    await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
  }
});

test("2. a grid takes its percentage with the sign, and describes itself without the answer", async ({ page }) => {
  await page.goto("/practice/numbers.percent");
  await expect(page.getByTestId("hundred-grid").first()).toBeVisible();
  const answer = await solve(page);
  expect(await spoken(page)).toContain(`farget: ${Math.floor(answer / 10)}.`);
  await check(page, `${answer} %`);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("3. the lessons' explorers move, and the percentage stands above the number", async ({ page }) => {
  await page.goto("/lessons/percent");
  const grid = page.getByTestId("percent-explorer");
  const start = Number(await grid.getAttribute("data-coloured"));
  await grid.getByTestId("grid-row-more").click();
  await grid.getByTestId("grid-more").click();
  await expect(grid).toHaveAttribute("data-coloured", String(start + 11));

  await page.goto("/lessons/percent-of-a-number");
  const bar = page.getByTestId("percent-bar-explorer");
  await bar.getByTestId("percent-bar-more").click();
  await expect(bar).toHaveAttribute("data-percent", "20");
  const percent = await bar.getByTestId("span-coloured-percent").boundingBox();
  const number = await bar.getByTestId("span-coloured-number").boundingBox();
  expect((percent?.y ?? 0) + (percent?.height ?? 0)).toBeLessThan(number?.y ?? 0);
});

test("4. help for a percentage of a number names the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.percent-of-a-number");
  const answer = await solve(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 4; i++) {
    await expect(panel.getByTestId("span-coloured-number")).toHaveCount(0);
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 4`); // the step asked for has arrived
  }
  await expect(panel.getByTestId("span-coloured-number").locator("text")).toHaveText(String(answer));
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
});

test("5. the self-checks can be answered from what is on the screen", async ({ page }) => {
  for (const skill of ["numbers.fraction-of-a-number", "numbers.percent", "numbers.percent-of-a-number"]) {
    await page.goto(`/checks/${skill}.check`);
    await page.getByTestId("check-start").click();
    const total = numbers((await page.getByTestId("check-position").textContent()) ?? "")[1] ?? 0;
    expect(total).toBeGreaterThan(2);
    for (let i = 0; i < total; i++) {
      await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av ${total}`);
      await page.getByTestId("answer").fill(String(await solve(page)));
      await page.getByTestId("check-save").click();
    }
    await expect(page.getByTestId("check-summary")).toBeVisible();
    await expect(page.getByTestId("check-expression")).toHaveCount(total);
    await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
  }
});

test("6. the figures fit a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  for (const path of ["/lessons/fraction-of-a-number", "/lessons/percent", "/lessons/percent-of-a-number", "/practice/numbers.percent"]) {
    await page.goto(path);
    await expect(page.locator('[data-testid="share-bar"], [data-testid="hundred-grid"]').first()).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
  }
});
