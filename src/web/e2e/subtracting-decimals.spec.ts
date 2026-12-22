// specs/062: a decimal taken from a decimal, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from its words alone: "1,2 minus 0,5", in hundredths, and its answer with a comma. */
async function question(page: Page) {
  const spoken = (await page.getByTestId("prompt-spoken").textContent()) ?? "";
  expect(spoken).toContain("minus");
  const [a = 0, b = 0] = (spoken.match(/\d+,\d+/g) ?? []).map((n) => Math.round(Number(n.replace(",", ".")) * 100));
  return { a, b, answer: ((a - b) / 100).toFixed(2).replace(".", ",") };
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

const noSidewaysScrolling = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

// Wider letters than this machine's font may have, as on the Linux machine that runs CI: the working must still fit.
const widerWorking = (page: Page) => page.addStyleTag({ content: ".mkx-cuboid__working, .mkx-decimal th { letter-spacing: 0.1em; }" });

test("1. practice is judged by the service, and the numbers added are named", async ({ page }) => {
  await page.goto("/practice/numbers.subtracting-decimals");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "decimal-difference");
  // Any draw will do: the sum is the first slip looked for, and never the answer.
  const { a, b, answer } = await question(page);
  await check(page, ((a + b) / 100).toFixed(1).replace(".", ","));
  await expect(page.getByTestId("result")).toContainText("Du har lagt sammen tallene.");
  await check(page, answer);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help writes the numbers in columns, and subtracts them on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.subtracting-decimals");
  const { a, b } = await question(page);
  const [ones, tenths] = [Math.floor(a / 100), (a / 10) % 10];
  const exchange = tenths < b / 10;
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("decimal-first").locator("td")).toHaveText([`${ones},`, `${tenths}`]);
    await expect(panel.getByTestId("decimal-second").locator("td")).toHaveText(["0,", `${b / 10}`]);
    await expect(panel.getByTestId("decimal-difference")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("decimal-exchanged")).toHaveCount(i === 2 && exchange ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  if (exchange) await expect(panel.getByTestId("decimal-exchanged").locator("td")).toHaveText([`${ones - 1}`, `${tenths + 10}`]);
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.subtracting-decimals.check");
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
  test(`4. the lesson's columns fit a phone without sideways scrolling (${lang})`, async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.evaluate((chosen) => window.localStorage.setItem("mathkx.language.v1", chosen), lang);
    await page.goto("/lessons/subtracting-decimals");
    const nexts = page.getByTestId("step-visual-next");
    await expect(nexts).toHaveCount(3);
    for (const next of await nexts.all()) while (await next.isEnabled()) await next.click();
    await expect(page.getByTestId("decimal-solved")).toHaveCount(3);
    await widerWorking(page);
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
    // No heading, column name, or line of working is cut off.
    expect(await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3, .mkx-decimal th, .mkx-cuboid__working")].filter((e) => e.scrollWidth > e.clientWidth + 1).map((e) => e.textContent))).toEqual([]);
  });
