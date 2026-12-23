// specs/082: a length from the scale of a map or a drawing, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck, written } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

const number = (text: string | undefined) => Number(text?.replace(/\s/g, "").replace(",", "."));

/** The length and the scale of the question on screen, whether the one on paper is asked for, and the answer in hundredths. */
async function question(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("målestokken 1");
  const text = (await page.getByTestId("prompt").textContent()) ?? "";
  const scale = number(/målestokken 1\s:\s(\d{1,3}(?:\s000)?)/.exec(text)?.[1]);
  const length = number(/er(?: en \w+)? ([\d,]+) k?c?m lang/.exec(text)?.[1]);
  const each = scale < 1000 ? scale / 100 : scale / 100_000;
  const toPaper = text.includes("Hvor mange cm lang");
  return { length, scale, toPaper, answer: Math.round(100 * (toPaper ? length / each : length * each)) };
}

test("1. practice is judged by the service, and an answer in centimetres is named", async ({ page }) => {
  await page.goto("/practice/numbers.map-scale");
  const { length, scale, toPaper, answer } = await question(page);
  expect(toPaper).toBe(false); // the first family asks for the real length
  await check(page, String(length * scale));
  await expect(page.getByTestId("result")).toContainText("i en mindre enhet");
  await check(page, written(answer));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help marks 1 cm, and gives the length on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.map-scale");
  const { length, answer } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("map-scale-one")).toHaveCount(i > 0 ? 1 : 0);
    await expect(panel.getByTestId("map-scale-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("map-scale-solved")).toContainText(`${length} · `);
  await expect(panel.getByTestId("map-scale-solved")).toContainText(`= ${String(answer / 100).replace(".", ",")}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.map-scale", 4, async () => written((await question(page)).answer)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "map-scale", lang, 2));
