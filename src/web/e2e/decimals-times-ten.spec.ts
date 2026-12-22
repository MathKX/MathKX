// specs/067: a decimal times 10 or 100, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

/** The question on screen: the digits of the decimal, how many it has after the mark, and the answer with a comma. */
async function question(page: Page) {
  const shown = page.getByTestId("prompt").locator("math mn");
  await expect(shown).toHaveCount(2);
  const [first = "", by = ""] = await shown.allTextContents();
  const [wholes = "", decimals = ""] = first.split(",");
  const moved = Number(wholes + decimals) * 10 ** (by.length - 1 - decimals.length);
  return { first, by, wholes, decimals, answer: moved.toFixed(Math.max(decimals.length - by.length + 1, 0)).replace(".", ",") };
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

const noSidewaysScrolling = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

// Wider letters than this machine's font may have, as on the Linux machine that runs CI: the working must still fit.
const widerWorking = (page: Page) => page.addStyleTag({ content: ".mkx-cuboid__working { letter-spacing: 0.1em; }" });

test("1. practice is judged by the service, and a zero written after the decimal is named", async ({ page }) => {
  await page.goto("/practice/numbers.decimals-times-ten");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "decimal-shift");
  const { first, answer } = await question(page);
  await check(page, `${first}0`);
  await expect(page.getByTestId("result")).toContainText(`Det er det samme tallet som ${first}.`);
  await check(page, answer);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help writes the digits, moves them, and reads the answer on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.decimals-times-ten");
  const { first, by, answer } = await question(page);
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("place-shift").locator("tbody tr")).toHaveCount(i + 1);
    await expect(panel.getByTestId("shift-solved")).toHaveCount(i === 2 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
  await expect(panel.getByTestId("shift-solved")).toHaveText(`${first} · ${by} = ${answer}`);
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.decimals-times-ten.check");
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
  test(`4. the lesson's working fits a phone without sideways scrolling (${lang})`, async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    await page.evaluate((chosen) => window.localStorage.setItem("mathkx.language.v1", chosen), lang);
    await page.goto("/lessons/decimals-times-ten");
    const nexts = page.getByTestId("step-visual-next");
    await expect(nexts).toHaveCount(3);
    for (const next of await nexts.all()) while (await next.isEnabled()) await next.click();
    await expect(page.getByTestId("shift-solved")).toHaveCount(3);
    await widerWorking(page);
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
    // No heading, column name, or line of working is cut off.
    expect(await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3, .mkx-cuboid__working, .mkx-place th")].filter((e) => e.scrollWidth > e.clientWidth + 1).map((e) => e.textContent))).toEqual([]);
  });

for (const lang of ["nb", "en"] as const)
  for (const width of [320, 420])
    test(`5. the widest table, from hundreds to hundredths, breaks no name in the wrong place (${lang}, ${width} px)`, async ({ page }) => {
      await page.setViewportSize({ width, height: 640 });
      await page.evaluate((chosen) => window.localStorage.setItem("mathkx.language.v1", chosen), lang);
      await page.route("**/api/visuals/decimal-shift?*", (route) => route.continue({ url: route.request().url().replace("a=240&b=1000", "a=979&b=10000") }));
      await page.goto("/lessons/decimals-times-ten");
      const next = page.getByTestId("step-visual-next").first();
      await expect(next).toBeEnabled();
      await next.click();
      const names = page.getByTestId("place-shift").first().locator("thead th");
      await expect(names).toHaveCount(5);
      // Verdana is about as wide as the font of the Linux machine that runs CI, which has no Verdana and keeps its own.
      await page.addStyleTag({ content: ".mkx-place th { font-family: Verdana, sans-serif !important; }" });
      // The letters of each part between soft hyphens stand on one line, across or on end, and inside their column. A letter
      // after a break may also have an empty box on the line before.
      const broken = await names.evaluateAll((cells) =>
        cells.flatMap((cell) => {
          const text = cell.firstChild as Text;
          const upright = getComputedStyle(cell).writingMode === "horizontal-tb";
          const column = cell.getBoundingClientRect();
          const boxOf = (at: number) => {
            const range = document.createRange();
            range.setStart(text, at);
            range.setEnd(text, at + 1);
            return [...range.getClientRects()].at(-1) ?? new DOMRect(-1, -1);
          };
          let from = 0;
          return text.data.split("\u00ad").filter((part) => {
            const boxes = [...part].map((_, i) => boxOf(from + i));
            from += part.length + 1;
            const lines = new Set(boxes.map((box) => Math.round(upright ? box.top : box.left)));
            return lines.size !== 1 || boxes.some((box) => box.left < column.left - 1 || box.right > column.right + 1 || box.top < column.top - 1 || box.bottom > column.bottom + 1);
          });
        }),
      );
      expect(broken).toEqual([]);
      expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
    });
