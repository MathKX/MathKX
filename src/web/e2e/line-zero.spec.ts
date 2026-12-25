// specs/104: where a line crosses the x-axis, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The line on screen, and where it crosses the x-axis. */
async function line(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("Hva er x der linjen krysser x-aksen?");
  const [, minus, size, sign, constant] = /y\s=\s(−?)(\d+)x\s([+−])\s(\d+)/.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? [];
  const a = Number(size) * (minus ? -1 : 1);
  const b = Number(constant) * (sign === "−" ? -1 : 1);
  return { a, b, x: -b / a };
}

test("1. practice is judged by the service, and the constant is named", async ({ page }) => {
  await page.goto("/practice/functions.line-zero");
  const { b, x } = await line(page);
  await check(page, String(b));
  await expect(page.getByTestId("result")).toContainText("Det er der linjen krysser y-aksen.");
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help solves the equation, and names the zero on its last step only", async ({ page }) => {
  await page.goto("/practice/functions.line-zero");
  const { x } = await line(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.locator(".mkx-cuboid__working")).toHaveCount(i + 1);
    await expect(panel.getByTestId("line-zero-value")).toHaveText(i === 2 ? String(x) : "?");
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "functions.line-zero", 4, async () => String((await line(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "line-zero", lang, 3));
