// specs/091: an amount after several years of growth, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The amounts now and after each year of the question on screen. */
async function amounts(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("hvert år");
  const text = ((await page.getByTestId("prompt").textContent()) ?? "").replaceAll("\u00a0", " ");
  const [, digits = "", way, percent] = /(?:har|verdt) ([\d ]+) kr.* (vokser|synker) med (\d+) %/.exec(text) ?? [];
  const years = Number(/etter (\d) år\?/.exec(text)?.[1]);
  const factor = 100 + (way === "synker" ? -1 : 1) * Number(percent);
  return Array.from({ length: years + 1 }).reduce<number[]>((all, _, i) => [...all, i === 0 ? Number(digits.replaceAll(" ", "")) : ((all[i - 1] ?? 0) * factor) / 100], []);
}

test("1. practice is judged by the service, and one year alone is named", async ({ page }) => {
  await page.goto("/practice/numbers.repeated-growth");
  const all = await amounts(page);
  await check(page, String(all[1]));
  await expect(page.getByTestId("result")).toContainText("feil antall ganger");
  await check(page, String((all[1] ?? 0) * 2 - (all[0] ?? 0))); // the first family asks for two years
  await expect(page.getByTestId("result")).toContainText("like stor hvert år");
  await check(page, `${all.at(-1)} kr`);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help works out one year at a time, and the last on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.repeated-growth");
  const all = await amounts(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("growth-years-bar")).toHaveCount(i + 1);
    await expect(panel.getByTestId("growth-years-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  expect((await panel.getByTestId("growth-years-solved").textContent())?.replaceAll("\u00a0", "")).toContain(`= ${all.at(-1)}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "numbers.repeated-growth", 4, async () => String((await amounts(page)).at(-1))));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "repeated-growth", lang, 3));
