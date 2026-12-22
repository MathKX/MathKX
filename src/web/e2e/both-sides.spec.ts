// specs/012: the both-sides lesson, its explorer, and practice of ax + c = dx + b, against the real service and the
// built app.
import { expect, test } from "@playwright/test";
import { tabTo } from "./focus";

const LESSON = "/lessons/both-sides-equations";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

test.describe("equations with x on both sides (specs/012)", () => {
  test("1. the lesson list opens the lesson, and the explorer loads 3x + 2 = x + 8 from the service", async ({ page }) => {
    await page.goto("/");
    await page.getByRole("link", { name: "Bokser i begge skålene" }).click();
    await expect(page.getByRole("heading", { level: 1, name: "Bokser i begge skålene" })).toBeVisible();
    const scale = page.getByTestId("both-sides-explorer");
    await expect(scale.getByTestId("both-sides-equation")).toHaveText(/3\s*x\s*\+\s*2\s*=\s*x\s*\+\s*8/);
    await expect(scale.getByTestId("both-sides-deal")).toBeDisabled();
  });

  test("2. by keyboard: take the box and the loose weights off, share, keep one box and one group, x = 3", async ({ page }) => {
    await page.goto(LESSON);
    await page.getByTestId("lang-en").click();
    const scale = page.getByTestId("both-sides-explorer");
    await expect(scale.getByTestId("balance-scale")).toBeVisible();

    // A click on the equation sets where keyboard navigation starts, as a reader's click would.
    await scale.getByTestId("both-sides-equation").click();
    await tabTo(page, "both-sides-take-box");
    await page.keyboard.press("Enter");
    await expect(scale).toHaveAttribute("data-right-boxes", "0");
    await expect(scale.getByTestId("both-sides-equation")).toHaveText(/2\s*x\s*\+\s*2\s*=\s*8/);

    await tabTo(page, "both-sides-take-weight");
    for (let i = 0; i < 2; i++) await page.keyboard.press("Enter");
    await expect(scale).toHaveAttribute("data-left", "0");
    await expect(scale.getByTestId("both-sides-equation")).toHaveText(/2\s*x\s*=\s*6/);
    await expect(scale.getByTestId("both-sides-live")).toContainText("The boxes stand alone: 2x = 6.");

    await tabTo(page, "both-sides-deal");
    for (let i = 0; i < 3; i++) await page.keyboard.press("Enter");
    await expect(scale).toHaveAttribute("data-loose", "0");

    await tabTo(page, "both-sides-keep");
    await page.keyboard.press("Enter");
    await expect(scale).toHaveAttribute("data-solved", "true");
    await expect(scale.getByTestId("both-sides-equation")).toHaveText(/x\s*=\s*3/);
    await expect(scale.getByTestId("both-sides-live")).toContainText("x = 3. Check: 3 × 3 + 2 = 11, and 1 × 3 + 8 = 11.");

    for (const button of await scale.getByRole("button").all()) {
      const box = await button.boundingBox();
      expect(box?.height ?? 0).toBeGreaterThanOrEqual(44);
      expect(box?.width ?? 0).toBeGreaterThanOrEqual(44);
    }
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(overflow).toBeLessThanOrEqual(0);
  });

  test("3. practice from the lesson: feedback that names the mistake, every move as help, and My work", async ({ page }) => {
    await page.goto(LESSON);
    await page.getByTestId("lang-en").click();
    await page.getByTestId("practice-algebra.both-sides.within-20").click();
    const prompt = page.getByTestId("prompt");
    await expect(prompt).toHaveAttribute("data-form", "both-sides");
    const match = /^(\d+) times x plus (\d+) equals (?:(\d+) times )?x plus (\d+)\. What is x\?$/.exec((await prompt.getByTestId("prompt-spoken").textContent()) ?? "");
    expect(match).not.toBeNull();
    const [a, c, d, b] = [Number(match![1]), Number(match![2]), Number(match![3] ?? 1), Number(match![4])];
    const x = (b - c) / (a - d);
    const right = d === 1 ? "x" : `${d}\\s*x`;
    await expect(prompt.locator("math")).toHaveText(new RegExp(`${a}\\s*x\\s*\\+\\s*${c}\\s*=\\s*${right}\\s*\\+\\s*${b}`));

    await page.getByTestId("answer").fill(String(b - c));
    await page.getByTestId("check").click();
    await expect(page.getByTestId("result")).toContainText(`${b - c} is ${b} − ${c}: taking away the boxes and the weights was right.`);

    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    await expect(panel.getByTestId("balance-scale")).toBeVisible();
    for (let i = 0; i < 5; i++) {
      await panel.getByTestId("help-next").click();
      // A click while a step loads asks for the same step again: wait for each.
      await expect(panel.getByTestId("help-step-text")).toContainText(new RegExp(`(Steg|Step) ${i + 1} `));
    }
    await expect(panel.getByTestId("help-revealed")).toBeVisible();
    await expect(panel.getByTestId("help-step-text")).toContainText(`so x = ${x}. Check: ${a} × ${x} + ${c} = `);

    await page.getByTestId("answer").fill(String(x));
    await page.getByTestId("check").click();
    await expect(page.getByTestId("result")).toContainText(`Correct. x = ${x}: ${a} × ${x} + ${c} and ${d} × ${x} + ${b} give the same number.`);
    await page.getByRole("link", { name: "My work" }).click();
    await expect(page.getByTestId("record-question").first()).toHaveText(`${a}x + ${c} = ${d === 1 ? "" : d}x + ${b}`);
  });
});
