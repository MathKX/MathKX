// specs/085: powers of the same base multiplied or divided, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

const RAISED = "⁰¹²³⁴⁵⁶⁷⁸⁹";

/** The exponents in the question on screen, and whether the powers are divided. */
async function powers(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("Hva blir eksponenten?");
  const [, first = "", sign = "", second = ""] = /\d+([⁰¹²³⁴⁵⁶⁷⁸⁹]) ([·:]) \d+([⁰¹²³⁴⁵⁶⁷⁸⁹])/.exec((await page.getByTestId("prompt").textContent()) ?? "") ?? [];
  const [b, c] = [RAISED.indexOf(first), RAISED.indexOf(second)];
  return { b, c, divided: sign === ":", x: sign === ":" ? b - c : b + c };
}

test("1. practice is judged by the service, and multiplying the exponents is named", async ({ page }) => {
  await page.goto("/practice/numbers.power-rules");
  const { b, c, divided, x } = await powers(page);
  expect(divided).toBe(false); // the first family multiplies
  await check(page, String(b * c));
  await expect(page.getByTestId("result")).toContainText("Du har ganget eksponentene.");
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help counts the factors, and gives the exponent on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.power-rules");
  const { x } = await powers(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("power-rule-count")).toHaveCount(i === 0 ? 0 : 2);
    await expect(panel.getByTestId("power-rule-marked")).toHaveCount(i === 2 ? x : 0);
    await expect(panel.getByTestId("power-rule-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("power-rule-solved")).toContainText([...String(x)].map((digit) => RAISED[Number(digit)]).join(""));
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.power-rules", 4, async () => String((await powers(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "power-rules", lang, 2));
