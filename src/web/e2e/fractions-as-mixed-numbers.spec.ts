// specs/071: a fraction as a mixed number, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, a/b, its wholes and the parts left over, and its answer. */
async function question(page: Page) {
  const shown = page.getByTestId("prompt").locator("math mn");
  await expect(shown).toHaveCount(2);
  const [a = 0, b = 1] = (await shown.allTextContents()).map(Number);
  const [w, r] = [Math.floor(a / b), a % b];
  return { a, b, w, r, answer: `${w} ${r}/${b}` };
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

const noSidewaysScrolling = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

// Wider letters than this machine's font may have, as on the Linux machine that runs CI: the working must still fit.
const widerWorking = (page: Page) => page.addStyleTag({ content: ".mkx-cuboid__working { letter-spacing: 0.1em; }" });

test("1. practice is judged by the service, and an answer without the wholes is named", async ({ page }) => {
  await page.goto("/practice/numbers.fractions-as-mixed-numbers");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "fraction-mixed");
  const { b, r, answer } = await question(page);
  await check(page, `${r}/${b}`);
  await expect(page.getByTestId("result")).toContainText("Du har bare tatt med delene som er til overs.");
  await check(page, answer);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help draws the parts, counts the full bars, and names the mixed number on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.fractions-as-mixed-numbers");
  const { a, b, w, answer } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("whole-bars")).toHaveAttribute("data-values", `${a}/${b} ${i > 0 ? w * b : 0}`);
    await expect(panel.getByTestId("whole-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("whole-solved")).toContainText(answer.replace(" ", "\u00a0"));
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.fractions-as-mixed-numbers.check");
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
    await page.goto("/lessons/fractions-as-mixed-numbers");
    const nexts = page.getByTestId("step-visual-next");
    await expect(nexts).toHaveCount(2);
    for (const next of await nexts.all()) while (await next.isEnabled()) await next.click();
    await expect(page.getByTestId("whole-solved")).toHaveCount(2);
    await widerWorking(page);
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
    // No heading or line of working is cut off.
    expect(await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3, .mkx-cuboid__working")].filter((e) => e.scrollWidth > e.clientWidth + 1).map((e) => e.textContent))).toEqual([]);
  });
