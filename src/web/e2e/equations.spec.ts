// specs/008: the one-step equations lesson and its balance explorer, against the real service and the built app.
import { expect, test } from "@playwright/test";
import { tabTo } from "./focus";

const LESSON = "/lessons/one-step-equations";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

test.describe("the balance explorer (specs/008)", () => {
  test("1. the lesson list opens the lesson, and both scales load from the service", async ({ page }) => {
    await page.goto("/");
    await page.getByRole("link", { name: "Likninger og skålvekta" }).click();
    await expect(page.getByRole("heading", { level: 1, name: "Likninger og skålvekta" })).toBeVisible();
    const scales = page.getByTestId("balance-explorer");
    await expect(scales).toHaveCount(2);
    await expect(scales.nth(0).getByTestId("balance-equation")).toHaveText(/x\s*\+\s*3\s*=\s*7/);
    await expect(scales.nth(1).getByTestId("balance-equation")).toHaveText(/x\s*\+\s*5\s*=\s*12/);
  });

  test("2. keyboard only: every control is reached by Tab, shows focus, and works with Enter; x + 3 = 7 is solved", async ({ page }) => {
    await page.goto(LESSON);
    const scale = page.getByTestId("balance-explorer").first();
    await expect(scale.getByTestId("balance-scale")).toBeVisible();
    const beam = scale.locator(".mkx-balance__beam");
    const level = await beam.evaluate((el) => getComputedStyle(el).transform);
    const hint = "De to sidene er ikke lenger like. Angre, og ta like mye av begge skålene.";
    const equation = scale.getByTestId("balance-equation");

    // Both pans, then the left pan alone: the scale tips right, and the hint is shown and announced.
    await tabTo(page, "balance-both");
    await page.keyboard.press("Enter");
    await expect(equation).toHaveText(/x\s*\+\s*2\s*=\s*6/);
    await tabTo(page, "balance-left");
    await page.keyboard.press("Enter");
    await expect(scale).toHaveAttribute("data-tilt", "right-down");
    await expect(scale.getByTestId("balance-hint")).toBeVisible();
    await expect(scale.getByTestId("balance-live")).toContainText(hint);
    await expect.poll(() => beam.evaluate((el) => getComputedStyle(el).transform)).not.toBe(level);

    // Undo levels it again; Start again returns the authored equation.
    await tabTo(page, "balance-undo");
    await page.keyboard.press("Enter");
    await expect(scale).toHaveAttribute("data-tilt", "balanced");
    await expect(equation).toHaveText(/x\s*\+\s*2\s*=\s*6/);
    await tabTo(page, "balance-reset");
    await page.keyboard.press("Enter");
    await expect(equation).toHaveText(/x\s*\+\s*3\s*=\s*7/);

    // The right pan alone tips the scale left; Undo returns to the start.
    await tabTo(page, "balance-right", { backward: true });
    await page.keyboard.press("Enter");
    await expect(scale).toHaveAttribute("data-tilt", "left-down");
    await tabTo(page, "balance-undo");
    await page.keyboard.press("Enter");
    await expect(scale).toHaveAttribute("data-tilt", "balanced");

    await tabTo(page, "balance-both", { backward: true });
    for (let i = 0; i < 3; i++) await page.keyboard.press("Enter");
    await expect(scale).toHaveAttribute("data-solved", "true");
    await expect(scale.getByTestId("balance-equation")).toHaveText(/x\s*=\s*4/);
    await expect(scale.getByTestId("balance-solved")).toHaveText("x står alene og vekta er i balanse, så x = 4. Sjekk: 4 + 3 = 7.");
    await expect(scale.getByTestId("balance-live")).toContainText("x = 4");
  });

  test("3. the controls are 44-pixel targets and the scale fits the column without scrolling sideways", async ({ page }) => {
    await page.goto(LESSON);
    const scale = page.getByTestId("balance-explorer").first();
    await expect(scale.getByTestId("balance-scale")).toBeVisible();
    for (const button of await scale.getByRole("button").all()) {
      const box = await button.boundingBox();
      expect(box?.height ?? 0, `${await button.textContent()} is tall enough`).toBeGreaterThanOrEqual(44);
      expect(box?.width ?? 0, `${await button.textContent()} is wide enough`).toBeGreaterThanOrEqual(44);
    }
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(overflow).toBeLessThanOrEqual(0);
  });

  test("4. practice from the lesson: x + a = b, feedback that names the mistake, balance help, and My work (specs/009)", async ({ page }) => {
    await page.goto(LESSON);
    await page.getByTestId("lang-en").click();
    await page.getByTestId("practice-algebra.one-step.within-10").click();
    const prompt = page.getByTestId("prompt");
    await expect(prompt).toHaveAttribute("data-form", "unknown-addend");
    const spoken = (await prompt.getByTestId("prompt-spoken").textContent()) ?? "";
    const match = /^x plus (\d+) equals (\d+)\. What is x\?$/.exec(spoken);
    expect(match, spoken).not.toBeNull();
    const [a, b] = [Number(match![1]), Number(match![2])];
    await expect(prompt.locator("math")).toHaveText(new RegExp(`x\\s*\\+\\s*${a}\\s*=\\s*${b}`));

    await page.getByTestId("answer").fill(String(a + b));
    await page.getByTestId("check").click();
    await expect(page.getByTestId("result")).toContainText(`${a + b} is ${a} + ${b}. To get x on its own, take ${a} away from both sides instead.`);

    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    await expect(panel.getByTestId("balance-scale")).toBeVisible();
    for (let i = 0; i < 3; i++) {
      await panel.getByTestId("help-next").click();
      // A click while a step loads asks for the same step again: wait for each.
      await expect(panel.getByTestId("help-step-text")).toContainText(new RegExp(`(Steg|Step) ${i + 1} `));
    }
    await expect(panel.getByTestId("help-revealed")).toBeVisible();
    await expect(panel.getByTestId("help-step-text")).toContainText(`so x = ${b - a}. Check: ${b - a} + ${a} = ${b}.`);
    await expect(panel.getByTestId("balance-pan-right")).toHaveAttribute("data-remaining", String(b - a));

    await page.getByTestId("answer").fill(String(b - a));
    await page.getByTestId("check").click();
    await expect(page.getByTestId("result")).toContainText(`Correct. x = ${b - a}, because ${b - a} + ${a} = ${b}.`);

    await page.getByRole("link", { name: "My work" }).click();
    await expect(page.getByTestId("record-question").first()).toHaveText(`x + ${a} = ${b}`);
  });

  test("5. the sharing explorer by keyboard: share 3x = 12 round by round, keep one box and one group, x = 4 (specs/010)", async ({ page }) => {
    await page.goto(LESSON);
    await page.getByTestId("lang-en").click();
    const scale = page.getByTestId("sharing-explorer");
    await expect(scale.getByTestId("balance-scale")).toBeVisible();
    await expect(scale.getByTestId("sharing-equation")).toHaveText(/3\s*x\s*=\s*12/);
    await expect(scale.getByTestId("sharing-keep")).toBeDisabled();

    // A click on the equation sets where keyboard navigation starts, as a reader's click would.
    await scale.getByTestId("sharing-equation").click();
    await tabTo(page, "sharing-deal");
    for (let i = 0; i < 4; i++) await page.keyboard.press("Enter");
    await expect(scale).toHaveAttribute("data-loose", "0");
    await expect(scale.getByTestId("sharing-sentence")).toHaveText("Every weight is shared: each group has 4. Now keep one box and one group.");
    await expect(scale.getByTestId("sharing-live")).toContainText("Now keep one box and one group.");

    await tabTo(page, "sharing-keep");
    await page.keyboard.press("Enter");
    await expect(scale).toHaveAttribute("data-solved", "true");
    await expect(scale.getByTestId("sharing-equation")).toHaveText(/x\s*=\s*4/);
    await expect(scale.getByTestId("sharing-live")).toContainText("x = 4. Check: 3 × 4 = 12.");

    for (const button of await scale.getByRole("button").all()) {
      const box = await button.boundingBox();
      expect(box?.height ?? 0).toBeGreaterThanOrEqual(44);
      expect(box?.width ?? 0).toBeGreaterThanOrEqual(44);
    }
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(overflow).toBeLessThanOrEqual(0);
  });

  test("6. practice of ax = b from the lesson, with the sharing as help (specs/010)", async ({ page }) => {
    await page.goto(LESSON);
    await page.getByTestId("lang-en").click();
    await page.getByTestId("practice-algebra.one-step.times").click();
    const prompt = page.getByTestId("prompt");
    await expect(prompt).toHaveAttribute("data-form", "unknown-factor");
    const match = /^(\d+) times x equals (\d+)\. What is x\?$/.exec((await prompt.getByTestId("prompt-spoken").textContent()) ?? "");
    expect(match).not.toBeNull();
    const [a, b] = [Number(match![1]), Number(match![2])];

    await page.getByTestId("answer").fill(String(a * b));
    await page.getByTestId("check").click();
    await expect(page.getByTestId("result")).toContainText(`${a * b} is ${a} × ${b}.`);

    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 3; i++) {
      await panel.getByTestId("help-next").click();
      // A click while a step loads asks for the same step again: wait for each.
      await expect(panel.getByTestId("help-step-text")).toContainText(new RegExp(`(Steg|Step) ${i + 1} `));
    }
    await expect(panel.getByTestId("help-revealed")).toBeVisible();
    await expect(panel.getByTestId("help-step-text")).toContainText(`so x = ${b / a}. Check: ${a} × ${b / a} = ${b}.`);

    await page.getByTestId("answer").fill(String(b / a));
    await page.getByTestId("check").click();
    await expect(page.getByTestId("result")).toContainText(`Correct. x = ${b / a}, because ${a} × ${b / a} = ${b}.`);
    await page.getByRole("link", { name: "My work" }).click();
    await expect(page.getByTestId("record-question").first()).toHaveText(`${a}x = ${b}`);
  });
});
