// specs/101: how many times something can be expected, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";
import { check, expectLessonFits, takeCheck } from "./topic";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The bag and the number of draws in the question on screen. */
async function bag(page: Page) {
  await expect(page.getByTestId("prompt")).toContainText("kan du forvente");
  const text = (await page.getByTestId("prompt").textContent()) ?? "";
  const [a, b, c] = [/(\d+) røde/, /(\d+) blå/, /gjør du (\d+) ganger/].map((part) => Number(part.exec(text)?.[1])) as [number, number, number];
  return { a, b, c, x: (a * c) / (a + b) };
}

test("1. practice is judged by the service, and half of the draws is named", async ({ page }) => {
  await page.goto("/practice/statistics.expected-number");
  const { b, c, x } = await bag(page);
  await check(page, String(c / 2));
  await expect(page.getByTestId("result")).toContainText("Det er halvparten av trekningene.");
  await check(page, String((b * x) / (await bag(page)).a));
  await expect(page.getByTestId("result")).toContainText("Så mange ganger kan du forvente en blå kule.");
  await check(page, String(x));
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help shares the draws, and gives the number on its last step only", async ({ page }) => {
  await page.goto("/practice/statistics.expected-number");
  const { a, b, c, x } = await bag(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await nextStep(panel);
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("draws-marked")).toHaveCount(a);
    await expect(panel.getByTestId("draws-part")).toHaveCount(b);
    await expect(panel.locator(".mkx-cuboid__working")).toHaveCount(i);
    await expect(panel.getByTestId("draws-red")).toHaveText(`røde: ${i === 2 ? x : "?"}`);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.locator(".mkx-cuboid__total")).toHaveText(`${c / (a + b)} · ${a} = ${x}`);
});

test("3. the self-check can be answered from what is on the screen", ({ page }) =>
  takeCheck(page, "statistics.expected-number", 4, async () => String((await bag(page)).x)));

for (const lang of ["nb", "en"] as const) test(`4. the lesson's working fits a phone (${lang})`, ({ page }) => expectLessonFits(page, "expected-number", lang, 2));
