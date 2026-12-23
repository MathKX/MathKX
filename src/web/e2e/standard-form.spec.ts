// specs/086: numbers in standard form, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

const RAISED = "⁰¹²³⁴⁵⁶⁷⁸⁹";

/** The answer to the question on screen, found from its text: the digits written out, or the places the decimal mark moves. */
async function solve(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("Skriv");
  const text = (await page.getByTestId("prompt").textContent()) ?? "";
  const out = /Skriv (\d)(?:,(\d))? · 10([⁰¹²³⁴⁵⁶⁷⁸⁹]) som/.exec(text);
  if (out) {
    const [, whole = "", tenth = "", raised = ""] = out;
    const power = RAISED.indexOf(raised);
    return { tenth, power, x: whole + tenth + "0".repeat(power - tenth.length) };
  }
  const number = (/Skriv ([\d\u00a0,]+) på/.exec(text)?.[1] ?? "").replaceAll("\u00a0", "");
  const small = /^0,(0*)[1-9]/.exec(number);
  return { tenth: "", power: 0, x: String(small ? -((small[1] ?? "").length + 1) : number.length - 1) };
}

test("1. practice is judged by the service, and the number may have spaces between its thousands", async ({ page }) => {
  await page.goto("/practice/numbers.standard-form");
  const { x } = await solve(page); // the first family writes the number out
  await check(page, `${x}00`);
  await expect(page.getByTestId("result")).toContainText("Sifrene er riktige, men de står på feil plass.");
  await check(page, x.replace(/\B(?=(\d{3})+$)/g, " "));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help multiplies by 10 one time after another, and gives the number on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.standard-form");
  const { x, power } = await solve(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("standard-form-number")).toHaveCount([1, power, power + 1][i] ?? 0);
    await expect(panel.getByTestId("standard-form-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  expect((await panel.getByTestId("standard-form-solved").textContent())?.replaceAll("\u00a0", "")).toContain(`= ${x}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.standard-form", 4, async () => (await solve(page)).x));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "standard-form", lang, 3));
