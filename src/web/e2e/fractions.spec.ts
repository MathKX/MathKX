// specs/016: fractions, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

const spoken = async (page: Page) => (await page.getByTestId("prompt-spoken").textContent()) ?? "";
const numbers = (text: string) => (text.match(/\d+/g) ?? []).map(Number);
const NAMES = ["halv", "tredel", "firedel", "femdel", "seksdel", "sjudel", "åttedel", "nidel", "tidel", "ellevedel", "tolvdel"];
const HALVES = ["hal", "third", "quarter", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth", "eleventh", "twelfth"];
/** The denominators a text names, in order: "2 sjudeler pluss 3 sjudeler" gives 7 and 7. */
const denominators = (text: string, names: string[]) => [...text.matchAll(new RegExp(names.join("|"), "g"))].map((m) => names.indexOf(m[0]) + 2);

test("1. the first lesson's explorer colours parts, and its practice takes a fraction", async ({ page }) => {
  await page.goto("/lessons/fractions");
  const explorer = page.getByTestId("fraction-explorer");
  await explorer.getByTestId("fraction-more").click();
  await explorer.getByTestId("fraction-parts-5").check({ force: true });
  await expect(explorer).toHaveAttribute("data-fraction", "2/5");
  await expect(explorer.getByTestId("fraction-sentence")).toContainText("2 av 5 deler er farget.");

  await page.getByTestId("practice-numbers.fractions.read-a-bar").click();
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "fraction-part");
  const [parts = 0, coloured = 0] = numbers(await spoken(page));
  await expect(page.getByTestId("prompt").locator('[data-state="coloured"]')).toHaveCount(coloured);
  await page.getByTestId("answer").fill(`${coloured}`);
  await page.getByTestId("check").click();
  await expect(page.getByTestId("result")).toContainText("er bare ett tall.");
  await page.getByTestId("answer").fill(`${2 * coloured}/${2 * parts}`); // an equal fraction is right too
  await page.getByTestId("check").click();
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. visual help counts the parts, and writes the fraction on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.fractions");
  const [parts = 0, coloured = 0] = numbers(await spoken(page));
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("fraction-mark")).toHaveCount(parts);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("fraction-mark")).toHaveCount(coloured);
  await expect(panel.getByTestId("fraction-name")).toHaveCount(0);
  await panel.getByTestId("help-next").click();
  await expect(panel.getByTestId("fraction-name")).toBeVisible();
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
});

test("3. a lesson that can show the picture waits behind the notice", async ({ page }) => {
  await page.goto("/practice/numbers.fractions");
  await page.getByTestId("to-lesson").click();
  await expect(page.getByTestId("lesson-gate")).toContainText("Leksjonen viser svaret på oppgaven din");
  await expect(page.getByTestId("fraction-explorer")).toHaveCount(0);
  await page.getByTestId("gate-open").click();
  await expect(page.getByTestId("fraction-explorer")).toBeVisible();
  await page.getByTestId("return-to-question").click();
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "fraction-part");
});

test("4. equal fractions and sums are judged by the service", async ({ page }) => {
  await page.goto("/practice/numbers.equal-fractions");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "equal-fraction");
  const equal = await spoken(page);
  const [b = 1, c = 1] = denominators(equal, NAMES);
  await page.getByTestId("answer").fill(String(((numbers(equal)[0] ?? 0) * c) / b));
  await page.getByTestId("check").click();
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");

  await page.goto("/practice/numbers.adding-fractions");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "fraction-sum");
  const sum = await spoken(page);
  const [first = 0, second = 0] = numbers(sum);
  const [bottom = 1] = denominators(sum, NAMES);
  await page.getByTestId("answer").fill(`${first + second}/${2 * bottom}`);
  await page.getByTestId("check").click();
  await expect(page.getByTestId("result")).toContainText("behold nevneren");
  await page.getByTestId("answer").fill(`${first + second}/${bottom}`);
  await page.getByTestId("check").click();
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("5. the self-check asks four questions and lists them with their fractions", async ({ page }) => {
  await page.goto("/practice/numbers.adding-fractions");
  await page.getByTestId("lang-en").click();
  await page.getByTestId("check-entry-numbers.adding-fractions.check").click();
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toHaveText(`Question ${i + 1} of 4`);
    const text = await spoken(page);
    const [a = 0, b = 0] = numbers(text);
    const [bottom = 1] = denominators(text, HALVES);
    await page.getByTestId("answer").fill(`${text.includes("minus") ? a - b : a + b}/${bottom}`);
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(page.getByTestId("check-expression")).toHaveCount(4);
  await expect(page.getByTestId("check-expression").first()).toContainText("/");
  await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
});

test("6. the figures fit a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  for (const path of ["/lessons/fractions", "/lessons/equal-fractions", "/lessons/adding-fractions", "/practice/numbers.fractions"]) {
    await page.goto(path);
    await expect(page.getByTestId("fraction-bar").first()).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
  }
});
