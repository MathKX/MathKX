// specs/063: a decimal times a whole number or a decimal, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from its words alone: "0,4 ganger 3", in hundredths, and its answer with a comma. */
async function question(page: Page) {
  const spoken = (await page.getByTestId("prompt-spoken").textContent()) ?? "";
  expect(spoken).toContain("ganger");
  const [a = 0, b = 0] = (spoken.match(/\d+(?:,\d+)?/g) ?? []).map((n) => Math.round(Number(n.replace(",", ".")) * 100));
  return { a, b, answer: ((a * b) / 10000).toFixed(2).replace(".", ",") };
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

const noSidewaysScrolling = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

// Wider letters than this machine's font may have, as on the Linux machine that runs CI: the working must still fit.
const widerWorking = (page: Page) => page.addStyleTag({ content: ".mkx-cuboid__working { letter-spacing: 0.1em; }" });

test("1. practice is judged by the service, and the numbers added are named", async ({ page }) => {
  await page.goto("/practice/numbers.multiplying-decimals");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "decimal-product");
  // Any draw of tenths times a whole number will do: the sum has one decimal and is never the answer or an earlier slip.
  const { a, b, answer } = await question(page);
  expect(b % 100).toBe(0);
  await check(page, ((a + b) / 100).toFixed(1).replace(".", ","));
  await expect(page.getByTestId("result")).toContainText("Du har lagt sammen tallene.");
  await check(page, answer);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help draws the rectangle, cuts it, and counts its parts on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.multiplying-decimals");
  const { a, b } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("decimal-area")).toHaveAttribute("data-values", `${a} ${b} ${i > 0 ? 1 : 0}`);
    await expect(panel.getByTestId("area-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("area-working")).toContainText(`${a / 10} · ${b / 100} = ${(a * b) / 1000}`);
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.multiplying-decimals.check");
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av 4`);
    await page.getByTestId("answer").fill((await question(page)).answer);
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
});

for (const lang of ["nb", "en"] as const)
  test(`4. the lesson's working fits a phone without sideways scrolling (${lang})`, async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.evaluate((chosen) => window.localStorage.setItem("mathkx.language.v1", chosen), lang);
    await page.goto("/lessons/multiplying-decimals");
    const nexts = page.getByTestId("step-visual-next");
    await expect(nexts).toHaveCount(3);
    for (const next of await nexts.all()) while (await next.isEnabled()) await next.click();
    await expect(page.getByTestId("area-solved")).toHaveCount(3);
    await widerWorking(page);
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
    // No heading or line of working is cut off.
    expect(await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3, .mkx-cuboid__working")].filter((e) => e.scrollWidth > e.clientWidth + 1).map((e) => e.textContent))).toEqual([]);
  });
