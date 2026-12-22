// specs/059: a fraction times a fraction, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

const NAMES = ["halv", "tredel", "firedel", "femdel", "seksdel", "sjudel", "åttedel"];

/** The question on screen, from its words alone: "1 halv ganger 1 tredel" is 1/2 · 1/3. */
async function question(page: Page) {
  const spoken = (await page.getByTestId("prompt-spoken").textContent()) ?? "";
  expect(spoken).toContain("ganger");
  const [a = 0, c = 0] = (spoken.match(/\d+/g) ?? []).map(Number);
  const [b = 0, d = 0] = [...spoken.matchAll(new RegExp(NAMES.join("|"), "g"))].map((m) => NAMES.indexOf(m[0]) + 2);
  return { a, b, c, d, answer: `${a * c}/${b * d}` };
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

const noSidewaysScrolling = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

// Wider letters than this machine's font may have, as on the Linux machine that runs CI: the working must still fit.
const widerWorking = (page: Page) => page.addStyleTag({ content: ".mkx-cuboid__working { letter-spacing: 0.12em; }" });

test("1. practice is judged by the service, and adding both parts is named", async ({ page }) => {
  await page.goto("/practice/numbers.multiplying-fractions");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "fraction-product");
  // Any draw will do: as written, both parts added is named even for 1/3 · 1/3, where 2/6 is also 1/3 (PR 142 review).
  const { a, b, c, d, answer } = await question(page);
  await check(page, `${a + c}/${b + d}`);
  await expect(page.getByTestId("result")).toContainText("Du har lagt sammen tellerne og nevnerne.");
  await check(page, answer);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help cuts the rectangle, and takes the parts on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.multiplying-fractions");
  const { a, b, c, d } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  const grid = panel.getByTestId("product-grid");
  for (const [i, values] of [`${b} ${a} 1 0`, `${b} ${a} ${d} 0`, `${b} ${a} ${d} ${c}`].entries()) {
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(grid).toHaveAttribute("data-values", values);
    await expect(panel.getByTestId("product-taken")).toHaveCount(i === 2 ? a * c : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.multiplying-fractions.check");
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av 4`);
    await page.getByTestId("answer").fill((await question(page)).answer);
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
});

test("4. the longest working of the help fits a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  // Whatever the draw, ask 6/7 · 7/8 = 42/56 = 3/4, seed 83 of the largest family.
  await page.route(/\/api\/instances\/numbers\.multiplying-fractions\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/, async (route) => {
    const url = new URL(route.request().url());
    url.pathname = url.pathname.replace(/multiplying-fractions\.[a-z-]+\/1\/\d+/, "multiplying-fractions.fraction-product-large/1/83");
    await route.continue({ url: url.toString() });
  });
  await page.goto("/practice/numbers.multiplying-fractions");
  await expect(page.getByTestId("prompt-spoken")).toContainText("6 sjudeler ganger 7 åttedeler");
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
  }
  await expect(panel.getByTestId("product-taken")).toHaveCount(42);
  await widerWorking(page);
  // The names of both fractions stay inside the figure, and beside the rectangle, not over it.
  const figure = (await panel.getByTestId("product-grid").boundingBox())!;
  const part = (await panel.getByTestId("product-taken").first().locator("rect").boundingBox())!;
  const first = (await panel.getByTestId("product-first").boundingBox())!;
  const second = (await panel.getByTestId("product-second").locator("text").boundingBox())!;
  expect(first.y).toBeGreaterThanOrEqual(figure.y - 1);
  expect(first.y + first.height).toBeLessThanOrEqual(part.y + 1);
  expect(second.x).toBeGreaterThanOrEqual(figure.x);
  expect(second.x + second.width).toBeLessThanOrEqual(part.x);
  for (const id of ["product-grid", "product-working"]) {
    const box = (await panel.getByTestId(id).boundingBox())!;
    expect(box.x).toBeGreaterThanOrEqual(0);
    expect(box.x + box.width).toBeLessThanOrEqual(320);
  }
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
});

test("5. the lesson's rectangles fit a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/multiplying-fractions");
  const nexts = page.getByTestId("step-visual-next");
  await expect(nexts).toHaveCount(3);
  for (const next of await nexts.all()) while (await next.isEnabled()) await next.click();
  await expect(page.getByTestId("product-solved")).toHaveCount(3);
  await widerWorking(page);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3")].filter((h) => h.scrollWidth > h.clientWidth).map((h) => h.textContent))).toEqual([]);
});
