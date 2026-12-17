// specs/015: negative numbers on the number line, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The two numbers and the operation of "minus 4 pluss minus 3. Hva blir det?" or "negative 4 minus 3. What is the result?". */
async function question(page: Page): Promise<{ a: number; b: number; x: number }> {
  const spoken = (await page.getByTestId("prompt").getByTestId("prompt-spoken").textContent()) ?? "";
  const match = /^(minus |negative )?(\d+) (pluss|plus|minus) (minus |negative )?(\d+)\. /.exec(spoken);
  if (!match) throw new Error(`not a sum or difference: ${spoken}`);
  const a = Number(match[2]) * (match[1] ? -1 : 1);
  const b = Number(match[5]) * (match[4] ? -1 : 1);
  return { a, b, x: match[3] === "minus" ? a - b : a + b };
}

const minus = (n: number) => String(n).replace("-", "−");

test("1. the lesson's number line goes past zero, and its practice judges the answer", async ({ page }) => {
  await page.goto("/lessons/negative-numbers");
  const explorer = page.getByTestId("number-line-explorer");
  for (let i = 0; i < 5; i++) await explorer.getByTestId("line-left").click();
  await expect(explorer.getByTestId("line-sentence")).toHaveText("Du har gått 5 steg mot venstre fra 3. Nå står du på −2.");
  await expect(explorer.getByTestId("number-line-hop")).toHaveCount(5);

  await page.getByTestId("practice-numbers.negative-numbers.subtract-to-below-zero").click();
  await expect(page).toHaveURL(/\/practice\/numbers\.negative-numbers$/);
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "integer-difference");
  const { a, b, x } = await question(page);
  await page.getByTestId("answer").fill(String(-x));
  await page.getByTestId("check").click();
  await expect(page.getByTestId("result")).toContainText(`${-x} er på feil side av null.`);
  await page.getByTestId("answer").fill(minus(x));
  await page.getByTestId("check").click();
  await expect(page.getByTestId("result")).toContainText(`Riktig. ${a} − ${b} = ${minus(x)}.`);
});

test("2. visual help walks the number line and names the landing place on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.adding-negative-numbers");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "integer-sum");
  const { b, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("help-step-text")).toContainText(`så gå ${-b} steg mot venstre.`);
  await expect(panel.getByTestId("number-line-hop")).toHaveCount(-b);
  await expect(panel.getByTestId("number-line-landing")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("number-line-landing")).toHaveText(minus(x));
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
});

test("3. the self-check asks four questions and writes them with minus signs", async ({ page }) => {
  await page.goto("/practice/numbers.adding-negative-numbers");
  await page.getByTestId("lang-en").click();
  await page.getByTestId("check-entry-numbers.adding-negative-numbers.check").click();
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toHaveText(`Question ${i + 1} of 4`);
    const { x } = await question(page);
    await page.getByTestId("answer").fill(String(x));
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  expect((await page.getByTestId("check-expression").allTextContents()).sort()).toEqual(["4 − (−1)", "7 + (−4)", "−3 + (−4)", "−4 − (−2)"].sort());
  await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
});

test("4. the number line fits a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  for (const lesson of ["negative-numbers", "adding-negative-numbers"]) {
    await page.goto(`/lessons/${lesson}`);
    await expect(page.getByTestId("number-line").first()).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
  }
});
