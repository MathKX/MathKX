// specs/058: a term of a sequence, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen, from the words a sighted learner reads: three terms and the number of the one asked for. */
async function question(page: Page) {
  const text = (await page.getByTestId("prompt").locator(".mkx-words-question").textContent()) ?? "";
  const numbers = (text.match(/\d+/g) ?? []).map(Number);
  expect(numbers).toHaveLength(4);
  const [a = 0, b = 0, c = 0, d = 0] = numbers;
  return { a, b, c, d, x: a + (d - 1) * (b - a) };
}

async function check(page: Page, answer: number) {
  await page.getByTestId("answer").fill(`${answer}`);
  await page.getByTestId("check").click();
}

const noSidewaysScrolling = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

// Wider letters than this machine's font may have, as on the Linux machine that runs CI: the working must still fit.
const widerWorking = (page: Page) => page.addStyleTag({ content: ".mkx-cuboid__working { letter-spacing: 0.12em; }" });

test("1. practice is judged by the service, and one step too far is named", async ({ page }) => {
  await page.goto("/practice/functions.number-sequences");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "sequence");
  const { a, b, x } = await question(page);
  await check(page, x + b - a);
  await expect(page.getByTestId("result")).toContainText("Det er ett steg for langt.");
  await check(page, x);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help counts the steps, and gives the term on the last step only", async ({ page }) => {
  await page.goto("/practice/functions.number-sequences");
  const { a, b, c, d, x } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  await panel.getByTestId("help-next").click();
  // The boxes draw the question before the first step comes: wait for the step itself.
  await expect(panel.getByTestId("help-step-text")).toContainText("Steg 1 av 3");
  await expect(panel.getByTestId("sequence-term")).toHaveText([`${a}`, `${b}`, `${c}`]);
  await expect(panel.getByTestId("sequence-change")).toHaveCount(2);
  for (let i = 1; i < 3; i++) {
    await expect(panel.getByTestId("sequence-asked")).toHaveText("?");
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("sequence-count")).toHaveText(`${d - 1} steg`);
  }
  await expect(panel.getByTestId("help-revealed")).toBeVisible();
  await expect(panel.getByTestId("sequence-asked")).toHaveText(`${x}`);
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/functions.number-sequences.check");
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av 4`);
    await page.getByTestId("answer").fill(`${(await question(page)).x}`);
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
});

// Whatever the draw, ask for the widest numbers and labels: number 15 of 10, 19, 28 is
// 136, and number 10 of 100, 95, 90 is 55.
for (const [family, seed, terms, solved] of [
  ["sequence-medium", "280", "10, 19, 28, …", "10 + 14 · 9 = 10 + 126 = 136"],
  ["sequence-large", "249", "100, 95, 90, …", "100 − 9 · 5 = 100 − 45 = 55"],
] as const) {
  test(`4. the help's last step for ${family}, seed ${seed}, fits a phone without sideways scrolling`, async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.route(/\/api\/instances\/functions\.number-sequences\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/, async (route) => {
      const url = new URL(route.request().url());
      url.pathname = url.pathname.replace(/functions\.number-sequences\.[a-z-]+\/1\/\d+/, `functions.number-sequences.${family}/1/${seed}`);
      await route.continue({ url: url.toString() });
    });
    await page.goto("/practice/functions.number-sequences");
    await expect(page.getByTestId("prompt")).toContainText(terms);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 3; i++) {
      await panel.getByTestId("help-next").click();
      await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    }
    await expect(panel.getByTestId("sequence-solved")).toHaveText(solved);
    await widerWorking(page);
    // Each number stays inside its box, and the names under the boxes stay apart and inside the figure.
    const figure = (await panel.getByTestId("sequence-figure").boundingBox())!;
    const boxes: { x: number; width: number }[] = [];
    for (const rect of await panel.locator(".mkx-sequence__box").all()) boxes.push((await rect.boundingBox())!);
    const texts = [...(await panel.getByTestId("sequence-term").all()), panel.getByTestId("sequence-asked")];
    for (const [i, text] of texts.entries()) {
      const box = (await text.boundingBox())!;
      expect(box.x).toBeGreaterThanOrEqual(boxes[i]!.x);
      expect(box.x + box.width).toBeLessThanOrEqual(boxes[i]!.x + boxes[i]!.width);
    }
    let right = figure.x;
    for (const name of await panel.getByTestId("sequence-position").all()) {
      const box = (await name.boundingBox())!;
      expect(box.x).toBeGreaterThanOrEqual(right);
      right = box.x + box.width;
    }
    expect(right).toBeLessThanOrEqual(figure.x + figure.width);
    for (const part of ["sequence-figure", "sequence-working"]) {
      const box = (await panel.getByTestId(part).boundingBox())!;
      expect(box.x).toBeGreaterThanOrEqual(0);
      expect(box.x + box.width).toBeLessThanOrEqual(320);
    }
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  });
}

test("5. the lesson's sequences fit a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/number-sequences");
  const nexts = page.getByTestId("step-visual-next");
  await expect(nexts).toHaveCount(2);
  for (const next of await nexts.all()) while (await next.isEnabled()) await next.click();
  await expect(page.getByTestId("sequence-solved")).toHaveText(["4 + 7 · 3 = 4 + 21 = 25", "70 − 8 · 4 = 70 − 32 = 38"]);
  await widerWorking(page);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(
    await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3")].filter((h) => h.scrollWidth > h.clientWidth).map((h) => h.textContent)),
  ).toEqual([]);
});
