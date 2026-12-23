// What the browser tests of a topic share (specs/077).
import { expect, type Page } from "@playwright/test";

export async function check(page: Page, answer: string) {
  await page.getByTestId("answer").fill(answer);
  await page.getByTestId("check").click();
}

/** Hundredths written with a decimal comma. */
export const written = (hundredths: number) => (hundredths / 100).toFixed(2).replace(".", ",");

/** Answers each of the self-check's `count` questions as `answer` reads it from the screen, and expects every one to be right. */
export async function takeCheck(page: Page, skill: string, count: number, answer: (page: Page) => Promise<string>) {
  await page.goto(`/checks/${skill}.check`);
  await page.getByTestId("check-start").click();
  for (let i = 0; i < count; i++) {
    await expect(page.getByTestId("check-position")).toContainText(`${i + 1} av ${count}`);
    await page.getByTestId("answer").fill(await answer(page));
    await page.getByTestId("check-save").click();
  }
  await expect(page.getByTestId("check-summary")).toBeVisible();
  await expect(page.getByTestId("check-group-correct").getByTestId("check-question")).toHaveCount(count);
}

/**
 * Steps every one of the lesson's `count` visuals to its end on a phone, with wider letters than this machine's font may have, as on
 * the Linux machine that runs CI: nothing scrolls sideways, no heading or line of working is cut off, and no figure's text is.
 */
export async function expectLessonFits(page: Page, lesson: string, lang: "nb" | "en", count: number) {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.evaluate((chosen) => window.localStorage.setItem("mathkx.language.v1", chosen), lang);
  await page.goto(`/lessons/${lesson}`);
  const nexts = page.getByTestId("step-visual-next");
  await expect(nexts).toHaveCount(count);
  for (const next of await nexts.all()) while (await next.isEnabled()) await next.click();
  await page.addStyleTag({ content: ".mkx-cuboid__working, svg.mkx-shape text { letter-spacing: 0.1em; font-family: Verdana, \"DejaVu Sans\", sans-serif; }" });
  expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(0);
  expect(await page.evaluate(() => [...document.querySelectorAll("h1, h2, h3, .mkx-cuboid__working")].filter((e) => e.scrollWidth > e.clientWidth + 1).map((e) => e.textContent))).toEqual([]);
  expect(
    await page.evaluate(() =>
      [...document.querySelectorAll("svg.mkx-shape text")]
        .filter((e) => {
          const [text, figure] = [e.getBoundingClientRect(), e.closest("svg")?.getBoundingClientRect()];
          return figure !== undefined && (text.left < figure.left - 1 || text.right > figure.right + 1);
        })
        .map((e) => e.textContent),
    ),
  ).toEqual([]);
}
