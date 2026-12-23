// specs/084: in how many ways one thing of each kind can be chosen, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The number of each kind in the question on screen. */
async function numbers(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("På hvor mange måter");
  const text = ((await page.getByTestId("prompt").textContent()) ?? "").split("På hvor mange")[0] ?? "";
  return [/(\d) gensere/, /(\d) bukser/, /(\d) luer/].flatMap((kind) => kind.exec(text)?.[1] ?? []).map(Number);
}
const ways = (kinds: number[]) => kinds.reduce((product, n) => product * n, 1);
const added = (kinds: number[]) => kinds.reduce((sum, n) => sum + n, 0);

test("1. practice is judged by the service, and adding is named", async ({ page }) => {
  await page.goto("/practice/statistics.counting-combinations");
  const kinds = await numbers(page);
  await check(page, String(added(kinds)));
  await expect(page.getByTestId("result")).toContainText("Du har lagt sammen.");
  await check(page, String(ways(kinds)));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help marks one column, and then the whole grid on its last step only", async ({ page }) => {
  await page.goto("/practice/statistics.counting-combinations");
  const kinds = await numbers(page); // the first family has two kinds
  expect(kinds).toHaveLength(2);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("choice-marked")).toHaveCount([0, kinds[1] ?? 0, ways(kinds)][i] ?? 0);
    await expect(panel.getByTestId("choice-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("choice-solved")).toContainText(`= ${ways(kinds)}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "statistics.counting-combinations", 4, async () => String(ways(await numbers(page)))));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "counting-combinations", lang, 2));
