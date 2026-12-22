// specs/060: a fraction divided by a fraction, against the real service and the built app.
import { expect, test, type Page } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
});

const NAMES = ["halv", "tredel", "firedel", "femdel", "seksdel", "sjudel", "åttedel"];

/** The question on screen, from its words alone: "3 firedeler delt på 2 tredeler" is 3/4 : 2/3. */
async function question(page: Page) {
  const spoken = (await page.getByTestId("prompt-spoken").textContent()) ?? "";
  expect(spoken).toContain("delt på");
  const [a = 0, c = 0] = (spoken.match(/\d+/g) ?? []).map(Number);
  const [b = 0, d = 0] = [...spoken.matchAll(new RegExp(NAMES.join("|"), "g"))].map((m) => NAMES.indexOf(m[0]) + 2);
  return { a, b, c, d, answer: `${a * d}/${b * c}` };
}

async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

const noSidewaysScrolling = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

// Wider letters than this machine's font may have, as on the Linux machine that runs CI: the working must still fit.
const widerWorking = (page: Page) => page.addStyleTag({ content: ".mkx-cuboid__working { letter-spacing: 0.12em; }" });

test("1. practice is judged by the service, and the fractions multiplied are named", async ({ page }) => {
  await page.goto("/practice/numbers.dividing-fractions");
  await expect(page.getByTestId("prompt")).toHaveAttribute("data-form", "fraction-quotient");
  // Any draw will do: the product is the first slip looked for, and never the answer.
  const { a, b, c, d, answer } = await question(page);
  await check(page, `${a * c}/${b * d}`);
  await expect(page.getByTestId("result")).toContainText("Det er produktet av de to brøkene.");
  await check(page, answer);
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
});

test("2. help makes the parts alike, and divides them on its last step only", async ({ page }) => {
  await page.goto("/practice/numbers.dividing-fractions");
  const { a, b, c, d } = await question(page);
  expect(d).toBe(b); // the first family has one denominator
  await page.getByTestId("toggle-help").click();
  const panel = page.getByTestId("help-panel");
  for (let i = 0; i < 3; i++) {
    await panel.getByTestId("help-next").click();
    await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    await expect(panel.getByTestId("quotient-bars")).toHaveAttribute("data-values", `${a}/${b} ${c}/${d} ${i === 2 ? Math.floor(a / c) : "-"}`);
    await expect(panel.getByTestId("quotient-time")).toHaveCount(i === 2 ? Math.floor(a / c) : 0);
    await expect(panel.getByTestId("quotient-rest")).toHaveCount(i === 2 && a % c > 0 ? 1 : 0);
    await expect(panel.getByTestId("help-revealed")).toHaveCount(i === 2 ? 1 : 0);
  }
});

test("3. the self-check can be answered from what is on the screen", async ({ page }) => {
  await page.goto("/checks/numbers.dividing-fractions.check");
  await page.getByTestId("check-start").click();
  for (let i = 0; i < 4; i++) {
    await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av 4`);
    await page.getByTestId("answer").fill((await question(page)).answer);
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(page.getByTestId("check-group-revisit").getByTestId("check-question")).toHaveCount(0);
});

// 5/6 : 3/8 = 20/9 has two whole times and a narrow rest beside them; 1/8 : 5/6 = 3/20 has only a rest, at the edge.
for (const { seed, spoken, times, rest } of [
  { seed: 35, spoken: "5 seksdeler delt på 3 åttedeler", times: 2, rest: "2/9" },
  { seed: 126, spoken: "1 åttedel delt på 5 seksdeler", times: 0, rest: "3/20" },
])
  test(`4. the last step for seed ${seed} fits a phone, its counts apart`, async ({ page }) => {
    await page.setViewportSize({ width: 320, height: 640 });
    // Whatever the draw, ask the seed named.
    await page.route(/\/api\/instances\/numbers\.dividing-fractions\.[a-z-]+\/1\/\d+(\/steps\/.*)?$/, async (route) => {
      const url = new URL(route.request().url());
      url.pathname = url.pathname.replace(/dividing-fractions\.[a-z-]+\/1\/\d+/, `dividing-fractions.fraction-quotient-large/1/${seed}`);
      await route.continue({ url: url.toString() });
    });
    await page.goto("/practice/numbers.dividing-fractions");
    await expect(page.getByTestId("prompt-spoken")).toContainText(spoken);
    await page.getByTestId("toggle-help").click();
    const panel = page.getByTestId("help-panel");
    for (let i = 0; i < 3; i++) {
      await panel.getByTestId("help-next").click();
      await expect(panel.getByTestId("help-step-text")).toContainText(`Steg ${i + 1} av 3`);
    }
    await expect(panel.getByTestId("quotient-time")).toHaveCount(times);
    await expect(panel.getByTestId("quotient-rest")).toHaveText(rest);
    await widerWorking(page);
    await page.addStyleTag({ content: ".mkx-quotient text { letter-spacing: 0.06em; }" });
    const figure = (await panel.getByTestId("quotient-bars").boundingBox())!;
    const counts = await panel.locator(".mkx-quotient__count").all();
    const boxes = await Promise.all(counts.map(async (count) => (await count.boundingBox())!));
    boxes.forEach((box, i) => {
      expect(box.x).toBeGreaterThanOrEqual(figure.x);
      if (i > 0) expect(box.x).toBeGreaterThanOrEqual(boxes[i - 1]!.x + boxes[i - 1]!.width);
    });
    // The counts stand between the upper bar's bracket and the lower bar's name.
    const name = (await panel.getByTestId("quotient-second-name").boundingBox())!;
    for (const box of boxes) expect(box.y + box.height).toBeLessThanOrEqual(name.y + 2);
    for (const id of ["quotient-bars", "quotient-solved"]) {
      const box = (await panel.getByTestId(id).boundingBox())!;
      expect(box.x).toBeGreaterThanOrEqual(0);
      expect(box.x + box.width).toBeLessThanOrEqual(320);
    }
    expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  });

test("5. the lesson's bars fit a phone without sideways scrolling", async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto("/lessons/dividing-fractions");
  const nexts = page.getByTestId("step-visual-next");
  await expect(nexts).toHaveCount(3);
  for (const next of await nexts.all()) while (await next.isEnabled()) await next.click();
  await expect(page.getByTestId("quotient-solved")).toHaveCount(3);
  await widerWorking(page);
  expect(await noSidewaysScrolling(page)).toBeLessThanOrEqual(0);
  expect(await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3")].filter((h) => h.scrollWidth > h.clientWidth).map((h) => h.textContent))).toEqual([]);
});
