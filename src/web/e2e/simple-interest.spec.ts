// specs/083: the interest on an amount, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The numbers of the question on screen, a year's interest, and the interest asked for. */
async function question(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("rente i året");
  const text = (await page.getByTestId("prompt").textContent()) ?? "";
  const [, amount, rate] = /Du setter (\d+) kr i banken til (\d)\s%/.exec(text) ?? [];
  const [, time, unit] = /på (\d) (år|måneder)\?/.exec(text) ?? [];
  const year = (Number(amount) / 100) * Number(rate);
  return { amount: Number(amount), year, time: Number(time), answer: unit === "år" ? year * Number(time) : (year * Number(time)) / 12 };
}

test("1. practice is judged by the service, and the interest for one year is named", async ({ page }) => {
  await page.goto("/practice/numbers.simple-interest");
  const { amount, year, answer } = await question(page);
  await check(page, String(year));
  await expect(page.getByTestId("result")).toContainText("Det er renten for ett år.");
  await check(page, String(amount + answer));
  await expect(page.getByTestId("result")).toContainText("Spørsmålet gjelder bare renten.");
  await check(page, String(answer));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help finds the interest for one year, and for all of them on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.simple-interest");
  const { year, time, answer } = await question(page); // the first family asks for years
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("interest-each")).toHaveText(Array.from({ length: time }, () => (i === 0 ? "?kr" : `${year}kr`)));
    await expect(panel.getByTestId("interest-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("interest-solved")).toContainText(`= ${answer}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.simple-interest", 4, async () => String((await question(page)).answer)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "simple-interest", lang, 2));
