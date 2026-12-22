// specs/069: rounding a decimal, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";
import { nextStep } from "./help";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, "Rund av 3,47 til nærmeste tidel", with its two neighbours and the nearer of them, the answer. */
async function question(page: Page) {
  const words = page.getByTestId("prompt").locator(".mkx-words-question");
  await expect(words).toHaveText(/^Rund av \d+,\d+ til nærmeste (tidel|hele tall)$/);
  const [, number = "", place] = /^Rund av (\d+,\d+) til nærmeste (tidel|hele tall)$/.exec((await words.textContent()) ?? "") ?? [];
  const [b, kept] = place === "tidel" ? [10, 1] : [100, 0];
  const a = Math.round(Number(number.replace(",", ".")) * 100);
  const below = Math.floor(a / b) * b;
  const written = (n: number) => (n / 100).toFixed(kept).replace(".", ",");
  const up = a >= below + b / 2;
  return { number, lower: written(below), upper: written(below + b), answer: written(up ? below + b : below), other: written(up ? below : below + b) };
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

test("1. practice is judged by the service, and the number left as it is gets named", async ({ page }) => {
  await page.goto("/practice/numbers.rounding-decimals");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "decimal-round");
  const { number, answer, other } = await question(page);
  await check(page, number);
  await expect(page.getByTestId("result")).toContainText(`Det er ${number} uten avrunding.`);
  await check(page, other);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "incorrect");
  await check(page, answer);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help draws the line, then halfway, and marks the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.rounding-decimals");
  const { number, lower, upper, answer } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await expect(panel.getByTestId("rounding-question")).toBeVisible();
  const line = panel.getByTestId("rounding-line");
  await nextStep(panel);
  await expect(line).toHaveAttribute("aria-label", `Tallinje fra ${lower} til ${upper}. Prikken står på ${number}.`);
  await expect(panel.getByTestId("rounding-half")).toHaveCount(0);
  await nextStep(panel);
  await expect(panel.getByTestId("rounding-half")).toHaveCount(1);
  await expect(panel.getByTestId("rounding-answer")).toHaveCount(0);
  await expect(panel.getByTestId("help-revealed")).toHaveCount(0);
  await nextStep(panel);
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(line).toHaveAttribute("aria-label", new RegExp(`ringen på ${answer}\\.$`));
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.rounding-decimals.check");
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av 4`);
    await page.getByTestId("answer").fill((await question(page)).answer);
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
});

for (const lang of ["nb", "en"] as const)
  test(`4. the lesson's lines fit a phone, and no two numbers on a line touch (${lang})`, async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.evaluate((chosen) => window.localStorage.setItem("mathkx.language.v1", chosen), lang);
    // The widest numbers a line can have: 99.7 between 99 and 100.
    await page.route("**/api/lessons/rounding-decimals/content/*", async (route) => {
      const response = await route.fetch();
      await route.fulfill({ response, body: (await response.text()).replace(/\b470\b/, "9970") });
    });
    await page.goto("/lessons/rounding-decimals");
    const nexts = page.getByTestId("step-visual-next");
    await expect(nexts).toHaveCount(5);
    for (const next of await nexts.all()) while (await next.isEnabled()) await next.click();
    await expect(page.getByTestId("rounding-answer")).toHaveCount(5);
    await expect(page.getByTestId("rounding-line").first().locator("text")).toHaveText(["99", "100", lang === "nb" ? "99,5" : "99.5", lang === "nb" ? "99,7" : "99.7"]);
    // Verdana is about as wide as the font of the Linux machine that runs CI, which has no Verdana and keeps its own.
    await page.addStyleTag({ content: "body, svg text { font-family: Verdana, sans-serif !important; }" });
    expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
    expect(await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3")].filter((h) => h.scrollWidth > h.clientWidth + 1).map((h) => h.textContent))).toEqual([]);
    const touching = await page.getByTestId("rounding-line").evaluateAll((lines) =>
      lines.flatMap((svg) => {
        const frame = svg.getBoundingClientRect();
        const boxes = [...svg.querySelectorAll("text")].map((t) => ({ text: t.textContent, box: t.getBoundingClientRect() }));
        return boxes.flatMap(({ text, box }, i) => [
          ...(box.left < frame.left - 1 || box.right > frame.right + 1 ? [`${text} runs out`] : []),
          ...boxes.slice(i + 1).filter((o) => box.left < o.box.right && o.box.left < box.right && box.top < o.box.bottom && o.box.top < box.bottom).map((o) => `${text} on ${o.text}`),
        ]);
      }),
    );
    expect(touching).toEqual([]);
  });
