// specs/022: fractions with different denominators, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

const NAMES = ["halv", "tredel", "firedel", "femdel", "seksdel", "sjudel", "åttedel", "nidel", "tidel", "ellevedel", "tolvdel"];
const gcd = (p: number, q: number): number => (q === 0 ? p : gcd(q, p % q));

/** The question on screen, from its words alone: "1 halv pluss 1 tredel" is 1/2 + 1/3. */
async function question(page: Page) {
  const spoken = (await page.getByTestId("prompt-spoken").textContent()) ?? "";
  const [a = 0, c = 0] = (spoken.match(/\d+/g) ?? []).map(Number);
  const [b = 2, d = 2] = [...spoken.matchAll(new RegExp(NAMES.join("|"), "g"))].map((m) => NAMES.indexOf(m[0]) + 2);
  const parts = (b / gcd(b, d)) * d;
  const [first, second] = [a * (parts / b), c * (parts / d)];
  const difference = spoken.includes("minus");
  return { a, b, c, d, parts, answer: `${difference ? first - second : first + second}/${parts}`, slip: `${difference ? Math.abs(a - c) : a + c}/${difference ? Math.abs(b - d) : b + d}` };
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

test("1. practice is judged by the service, and adding both parts is named", async ({ page }) => {
  await page.goto("/practice/numbers.unlike-fractions");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "unlike-fraction-sum");
  const asked = await question(page);
  await check(page, asked.slip);
  await expect(page.getByTestId("result")).toContainText("tellerne og nevnerne hver for seg");
  await check(page, asked.answer);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help cuts both bars into the same parts, and names the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.unlike-fractions");
  const asked = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("fraction-bar")).toHaveCount(2);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("fraction-bar").first()).toHaveAttribute("data-parts", `${asked.parts}`);
  await expect(panel.getByTestId("fraction-bar").last()).toHaveAttribute("data-parts", `${asked.parts}`);
  await expect(panel.getByTestId("fraction-name")).toHaveCount(0);
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("fraction-bar")).toHaveCount(1);
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.unlike-fractions.check");
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av 4`);
    await page.getByTestId("answer").fill((await question(page)).answer);
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
});

test("4. the lesson's bars fit a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/unlike-fractions");
  await expect(page.getByTestId("step-visual-next")).toHaveCount(3);
  for (const next of await page.getByTestId("step-visual-next").all()) {
    await next.click();
    await next.click();
  }
  await expect(page.getByTestId("fraction-name")).toHaveCount(3);
  expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
});
