// specs/076: the circumference of a circle, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The circle on screen: its diameter, and the circumference in hundredths written with a decimal comma. */
async function question(page: Page) {
  const figure = page.getByTestId("prompt").getByTestId("circle-figure");
  await expect(figure).toBeVisible();
  const [given, length] = ((await figure.getAttribute("data-values")) ?? "").split(" ");
  const diameter = Number(length) * (given === "radius" ? 2 : 1);
  const written = (hundredths: number) => (hundredths / 100).toFixed(2).replace(".", ",");
  return { diameter, answer: written(314 * diameter), half: written(157 * diameter) };
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

const noSidewaysScrolling = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

// Wider letters than this machine's font may have, as on the Linux machine that runs CI: the working must still fit.
const widerWorking = (page: Page) => page.addStyleTag({ content: ".mkx-cuboid__working, .mkx-shape__length { letter-spacing: 0.1em; }" });

test("1. practice is judged by the service, and half the circumference is named", async ({ page }) => {
  await page.goto("/practice/geometry.circle-circumference");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "circle-circumference");
  const { answer, half } = await question(page);
  await check(page, half);
  await expect(page.getByTestId("result")).toContainText("Det er bare halve omkretsen.");
  await check(page, answer);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help straightens the circumference, and gives its length on its last step only", async ({ page }) => {
  await page.goto("/practice/geometry.circle-circumference");
  const { diameter } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("circle-figure")).toHaveAttribute("data-values", `diameter ${diameter}${i > 0 ? " unrolled" : ""}`);
    await expect(panel.getByTestId("circle-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("circle-solved")).toContainText(`3,14 · ${diameter} =`);
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/geometry.circle-circumference.check");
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
    await page.goto("/lessons/circle-circumference");
    const nexts = page.getByTestId("step-visual-next");
    await expect(nexts).toHaveCount(2);
    for (const next of await nexts.all()) while (await next.isEnabled()) await next.click();
    await expect(page.getByTestId("circle-solved")).toHaveCount(2);
    await widerWorking(page);
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
    // No heading or line of working is cut off, and no length under the line runs into the next.
    expect(await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3, .mkx-cuboid__working")].filter((e) => e.scrollWidth > e.clientWidth + 1).map((e) => e.textContent))).toEqual([]);
    const lengths = await page.getByTestId("circle-across").evaluateAll((all) => all.map((e) => e.getBoundingClientRect()).map(({ left, right, top }) => ({ left, right, top })));
    lengths.slice(1).forEach((next, i) => {
      const before = lengths[i];
      if (before && Math.abs(before.top - next.top) < 1) expect(next.left).toBeGreaterThan(before.right);
    });
  });
