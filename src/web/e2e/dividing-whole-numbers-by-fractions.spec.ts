// specs/075: a whole number divided by a fraction, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, a : b/c, and its answer, all the parts over the numerator, which is always right. */
async function question(page: Page) {
  const shown = page.getByTestId("prompt").locator("math mn");
  await expect(shown).toHaveCount(3);
  const [a = 0, b = 1, c = 1] = (await shown.allTextContents()).map(Number);
  return { a, b, c, answer: `${a * c}/${b}` };
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

const noSidewaysScrolling = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

// Wider letters than this machine's font may have, as on the Linux machine that runs CI: the working must still fit.
const widerWorking = (page: Page) => page.addStyleTag({ content: ".mkx-cuboid__working { letter-spacing: 0.1em; }" });

test("1. practice is judged by the service, and the numbers multiplied are named", async ({ page }) => {
  await page.goto("/practice/numbers.dividing-whole-numbers-by-fractions");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "whole-by-fraction");
  const { a, b, c, answer } = await question(page);
  await check(page, `${a * b}/${c}`);
  await expect(page.getByTestId("result")).toContainText("Du har ganget");
  await check(page, answer);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help cuts the wholes, counts the parts, and names the quotient on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.dividing-whole-numbers-by-fractions");
  const { a, c } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    // The first family has 1 above the line, so every part is a time the fraction fits, and they are not counted before the end.
    await expect(panel.getByTestId("fit-bar")).toHaveAttribute("data-values", `${a} ${i > 0 ? c : 1} ${i === 2 ? a * c : 0}`);
    await expect(panel.getByTestId("fit-working")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("fit-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("fit-solved")).toContainText(`= ${a * c}`);
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.dividing-whole-numbers-by-fractions.check");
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
    await page.goto("/lessons/dividing-whole-numbers-by-fractions");
    const nexts = page.getByTestId("step-visual-next");
    await expect(nexts).toHaveCount(3);
    for (const next of await nexts.all()) while (await next.isEnabled()) await next.click();
    await expect(page.getByTestId("fit-solved")).toHaveCount(3);
    await widerWorking(page);
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
    // No heading or line of working is cut off.
    expect(await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3, .mkx-cuboid__working")].filter((e) => e.scrollWidth > e.clientWidth + 1).map((e) => e.textContent))).toEqual([]);
  });
