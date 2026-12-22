// specs/065: a fraction as a decimal, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from its stacked fraction, and its answer with a comma. */
async function question(page: Page) {
  const shown = page.getByTestId("prompt").locator("mfrac mn");
  await expect(shown).toHaveCount(2);
  const numbers = await shown.allTextContents();
  const [a = 0, b = 1] = numbers.map(Number);
  return { a, b, answer: String(Math.round((a * 100) / b) / 100).replace(".", ",") };
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

const noSidewaysScrolling = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

// Wider letters than this machine's font may have, as on the Linux machine that runs CI: the working must still fit.
const widerWorking = (page: Page) => page.addStyleTag({ content: ".mkx-cuboid__working { letter-spacing: 0.1em; }" });

test("1. practice is judged by the service, and the fraction read as digits is named", async ({ page }) => {
  await page.goto("/practice/numbers.fractions-as-decimals");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "fraction-decimal");
  // Any draw will do: the numerator and the denominator around a comma are always above the answer.
  const { a, b, answer } = await question(page);
  await check(page, `${a},${b}`);
  await expect(page.getByTestId("result")).toContainText("Telleren og nevneren er ikke sifrene i desimaltallet.");
  await check(page, answer);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help draws the fraction, cuts it, and counts on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.fractions-as-decimals");
  const { a, b, answer } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("decimal-square")).toHaveAttribute("data-values", `${a} ${b} ${i > 0 ? 10 : 0}`);
    await expect(panel.getByTestId("square-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("square-solved")).toContainText(`= ${answer}`);
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.fractions-as-decimals.check");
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
    await page.goto("/lessons/fractions-as-decimals");
    const nexts = page.getByTestId("step-visual-next");
    await expect(nexts).toHaveCount(3);
    for (const next of await nexts.all()) while (await next.isEnabled()) await next.click();
    await expect(page.getByTestId("square-solved")).toHaveCount(3);
    await widerWorking(page);
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
    // No heading or line of working is cut off.
    expect(await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3, .mkx-cuboid__working")].filter((e) => e.scrollWidth > e.clientWidth + 1).map((e) => e.textContent))).toEqual([]);
  });
