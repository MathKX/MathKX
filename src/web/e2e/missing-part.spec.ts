// specs/014: the missing part that makes ten, against the real service and the built app.
import { expect, test } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The part a of the spoken prompt "a pluss hva blir 10?" or "a plus what makes 10?". */
function partOf(spoken: string): number {
  const match = /^(\d+) (?:pluss hva blir|plus what makes) 10\?$/.exec(spoken);
  if (!match) throw new Error(`not a missing part: ${spoken}`);
  return Number(match[1]);
}

test("1. the lesson lists the practice, which asks a + ? = 10 and judges the answer", async ({ page }) => {
  await page.goto("/lessons/number-bonds-to-ten");
  await page.getByTestId("practice-numbers.number-bonds.missing-part").click();
  await expect(page).toHaveURL(/\/practice\/numbers\.number-bonds-to-ten$/);

  const prompt = page.getByTestId("prompt");
  await expect(prompt).toHaveAttribute("data-form", "missing-part");
  await expect(prompt.locator("math")).toHaveText(/^\s*\d+\s*\+\s*\?\s*=\s*10\s*$/);
  const a = partOf((await prompt.getByTestId("prompt-spoken").textContent()) ?? "");

  // The given part is named as a likely mistake, unless it is also the answer (5 + ? = 10). On a full frame
  // (10 + ? = 10) it is also the whole, which comes first in the codes' precedence (PR 69 review).
  if (a !== 5) {
    await page.getByTestId("answer").fill(String(a));
    await page.getByTestId("check").click();
    await expect(page.getByTestId("result")).toContainText(a === 10 ? "10 er hele tallet." : `${a} er tallet du fikk.`);
  }
  await page.getByTestId("answer").fill(String(10 - a));
  await page.getByTestId("check").click();
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
  await expect(page.getByTestId("result")).toContainText(`Riktig. ${a} + ${10 - a} = 10`);
});

test("2. visual help fills the ten-frame and names the partner on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.number-bonds-to-ten");
  const prompt = page.getByTestId("prompt");
  await expect(prompt).toHaveAttribute("data-form", "missing-part");
  const a = partOf((await prompt.getByTestId("prompt-spoken").textContent()) ?? "");

  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  const frame = panel.getByTestId("ten-frame");
  await expect(frame.locator(".mkx-cell--a")).toHaveCount(a);
  // A full frame (10 + ? = 10) has no filling step.
  const count = a === 10 ? 2 : 3;
  for (let step = 1; step <= count; step++) {
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${step} av ${count}`);
  }
  await expect(panel.getByTestId("help-next")).toHaveCount(0);
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("help-step-text")).toContainText(`${10 - a} ruter var tomme, så ${a} + ${10 - a} = 10.`);
  await expect(frame.locator(".mkx-cell--empty")).toHaveCount(0);
});

test("3. the number bonds check asks four bonds and writes them in the summary", async ({ page }) => {
  await page.goto("/practice/numbers.number-bonds-to-ten");
  await page.getByTestId("lang-en").click();
  await page.getByTestId("check-entry-numbers.number-bonds.check").click();
  await page.getByTestId("check-start").click();

  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toHaveText(`Question ${i + 1} of 4`);
    const prompt = page.getByTestId("prompt");
    await expect(prompt).toHaveAttribute("data-form", "missing-part");
    const a = partOf((await prompt.getByTestId("prompt-spoken").textContent()) ?? "");
    // The first is answered with the whole, so the summary has a question worth revisiting.
    await page.getByTestId("answer").fill(String(i === 0 ? 10 : 10 - a));
    await page.getByTestId("check-save").click();
  }

  await expect(page.getByTestId("check-summary")).toBeVisible();
  // The summary groups the questions, so they are compared as a set.
  await expect(page.getByTestId("check-expression")).toHaveCount(4);
  expect((await page.getByTestId("check-expression").allTextContents()).sort()).toEqual(["2 + ? = 10", "4 + ? = 10", "7 + ? = 10", "9 + ? = 10"]);
  const revisit = page.getByTestId("check-group-revisit").getByTestId("check-question");
  await expect(revisit.getByTestId("check-expression")).toHaveText("7 + ? = 10");
  await expect(revisit.getByTestId("check-correct-answer")).toHaveText("Correct answer: 3");
});
