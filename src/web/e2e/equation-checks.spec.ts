// specs/013: a self-check of equations from its practice page, against the real service and the built app.
import { expect, test } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** x for the spoken prompt of any equation form, read the way practice reads it aloud. */
function solve(spoken: string): number {
  const both = /^(\d+) times x plus (\d+) equals (?:(\d+) times )?x plus (\d+)\./.exec(spoken);
  if (both) return (Number(both[4]) - Number(both[2])) / (Number(both[1]) - Number(both[3] ?? 1));
  const twoStep = /^(\d+) times x plus (\d+) equals (\d+)\./.exec(spoken);
  if (twoStep) return (Number(twoStep[3]) - Number(twoStep[2])) / Number(twoStep[1]);
  const times = /^(\d+) times x equals (\d+)\./.exec(spoken);
  if (times) return Number(times[2]) / Number(times[1]);
  const plus = /^x plus (\d+) equals (\d+)\./.exec(spoken);
  if (plus) return Number(plus[2]) - Number(plus[1]);
  throw new Error(`not an equation: ${spoken}`);
}

for (const { skill, check, forms } of [
  { skill: "algebra.one-step-equations", check: "algebra.one-step.check", forms: ["unknown-addend", "unknown-addend", "unknown-factor", "unknown-factor"] },
  { skill: "algebra.two-step-equations", check: "algebra.two-step.check", forms: ["two-step", "two-step", "two-step", "two-step"] },
  { skill: "algebra.both-sides-equations", check: "algebra.both-sides.check", forms: ["both-sides", "both-sides", "both-sides", "both-sides"] },
]) {
  test(`${check}: from practice, four equations on your own, then a summary of all four`, async ({ page }) => {
    await page.goto(`/practice/${skill}`);
    await page.getByTestId("lang-en").click();
    await page.getByTestId(`check-entry-${check}`).click();
    await page.getByTestId("check-start").click();

    const written: string[] = [];
    for (let i = 0; i < 4; i++) {
      await expect(page.getByTestId("check-position")).toHaveText(`Question ${i + 1} of 4`);
      const prompt = page.getByTestId("prompt");
      await expect(prompt).toHaveAttribute("data-form", forms[i]!);
      written.push(((await prompt.locator("math").textContent()) ?? "").replace(/\s+/g, " ").trim());
      // The first is answered wrong, so the summary has a question worth revisiting.
      const x = solve((await prompt.getByTestId("prompt-spoken").textContent()) ?? "");
      await page.getByTestId("answer").fill(String(i === 0 ? x + 2 : x));
      await page.getByTestId("check-save").click();
    }

    await expect(page.getByTestId("check-summary")).toBeVisible();
    const expressions = await page.getByTestId("check-expression").allTextContents();
    expect(expressions).toHaveLength(4);
    for (const expression of expressions) expect(expression).toMatch(/x/);
    const revisit = page.getByTestId("check-group-revisit").getByTestId("check-question");
    await expect(revisit.getByTestId("check-correct-answer")).toHaveText(/^Correct answer: \d+$/);
    await revisit.getByTestId("check-explanation-toggle").click();
    await expect(revisit.getByTestId("explanation-panel")).toBeVisible();
    expect(written.every((w) => /x/.test(w))).toBe(true);
  });
}
