// The end-to-end checks of specs/003 contracts/detour.md, against the real service and the built app.
// Questions are pinned to golden seeds of addition-pair-v1.golden.json: an init script makes the next 8-byte
// crypto.getRandomValues call (the app's newSeed) yield the seed's big-endian bytes; nothing in the app changes.
import { expect, test, type Page, type Request } from "@playwright/test";

const LESSON = "/lessons/number-bonds-to-ten";
const CONTENT = "/api/lessons/number-bonds-to-ten/content/";

async function pinSeeds(page: Page, seeds: string[]) {
  await page.addInitScript((queue: string[]) => {
    const original = crypto.getRandomValues.bind(crypto);
    crypto.getRandomValues = (<T extends ArrayBufferView | null>(array: T): T => {
      const next = array instanceof Uint8Array && array.length === 8 ? queue.shift() : undefined;
      if (next === undefined || !(array instanceof Uint8Array)) return original(array as never) as T;
      let value = BigInt(next);
      for (let i = 7; i >= 0; i--) {
        array[i] = Number(value & 0xffn);
        value >>= 8n;
      }
      return array;
    }) as typeof crypto.getRandomValues;
  }, seeds);
}

/** Starts practice on a definition from the lesson page, in English, with the next seed pinned. */
async function startOn(page: Page, definition: string, seed: string) {
  await pinSeeds(page, [seed]);
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
  await page.goto(LESSON);
  await page.getByTestId("lang-en").click();
  await page.getByTestId(`practice-${definition}`).click();
  await expect(page.getByTestId("prompt")).toBeVisible();
}

function contentRequests(page: Page): Request[] {
  const seen: Request[] = [];
  page.on("request", (request) => {
    if (request.url().includes(CONTENT)) seen.push(request);
  });
  return seen;
}

async function answerAndOpenRecord(page: Page, value: string) {
  await page.getByTestId("answer").fill(value);
  await page.getByTestId("check").click();
  await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");
  await page.getByRole("link", { name: "My work" }).click();
  await page.getByTestId("progress-questions").first().click(); // specs/004: the list is behind "Show the questions"
  return page.getByTestId("record-item").first();
}

test.describe("the detour from a question to its lesson", () => {
  test("1. 6 + 5: the lesson opens without a notice and the way back keeps the draft and help step", async ({ page }) => {
    await startOn(page, "numbers.addition.crossing-ten", "1234567890123456789");
    await expect(page.getByTestId("prompt-spoken")).toHaveText("6 plus 5. What is the sum?");
    await page.getByTestId("answer").fill("1");
    await page.getByTestId("toggle-help").click();
    await page.getByTestId("help-next").click();
    await page.getByTestId("help-next").click();
    await expect(page.getByTestId("help-step-text")).toContainText("2");
    const step = await page.getByTestId("help-step-text").textContent();

    await page.getByTestId("to-lesson").click();
    await expect(page.getByTestId("lesson-content")).toBeVisible();
    await expect(page.getByTestId("lesson-gate")).toHaveCount(0);
    await page.getByTestId("return-to-question").click();

    await expect(page.getByTestId("answer")).toHaveValue("1");
    await expect(page.getByTestId("toggle-help")).toHaveAttribute("aria-expanded", "true");
    await expect(page.getByTestId("help-step-text")).toHaveText(step ?? "");
    const item = await answerAndOpenRecord(page, "11");
    await expect(item).toHaveAttribute("data-outcome", "correctWithHelp");
    await expect(item.getByTestId("record-tag").filter({ hasText: "Lesson opened" })).toHaveCount(1);
  });

  test("2. 5 + 8: the notice comes first, nothing is requested until the learner chooses, and the reveal is recorded", async ({ page }) => {
    await startOn(page, "numbers.addition.crossing-ten", "100");
    const requests = contentRequests(page); // from here on: the lesson was read before this question existed
    await expect(page.getByTestId("prompt-spoken")).toHaveText("5 plus 8. What is the sum?");

    await page.getByTestId("to-lesson").click();
    const gate = page.getByTestId("lesson-gate");
    await expect(gate.getByRole("heading")).toHaveText("This lesson shows the answer to 5 + 8");
    await page.getByTestId("lang-nb").click();
    await expect(gate.getByRole("heading")).toHaveText("Leksjonen viser svaret på 5 + 8");
    await page.getByTestId("lang-en").click();
    expect(requests).toHaveLength(0);

    await page.getByTestId("gate-open").click();
    await expect(page.getByTestId("lesson-content")).toBeVisible();
    expect(requests.length).toBeGreaterThan(0);
    await page.getByTestId("return-to-question").click();
    const item = await answerAndOpenRecord(page, "13");
    await expect(item).toHaveAttribute("data-outcome", "correctAfterExplanation");
    await expect(item.getByTestId("record-tag").filter({ hasText: "Answer shown in the lesson" })).toHaveCount(1);
  });

  test("3. 9 + 1 reached through the lesson list gets the same notice, with nothing requested", async ({ page }) => {
    await startOn(page, "numbers.addition.within-10", "100");
    const requests = contentRequests(page);
    await expect(page.getByTestId("prompt-spoken")).toHaveText("9 plus 1. What is the sum?");
    await page.getByRole("link", { name: "Lessons" }).click();
    await page.getByRole("link", { name: "Number bonds to ten" }).click();
    await expect(page.getByTestId("lesson-gate")).toBeVisible();
    expect(requests).toHaveLength(0);
  });

  test("4. the browser's back action restores the question as the banner does", async ({ page }) => {
    await startOn(page, "numbers.addition.crossing-ten", "1234567890123456789");
    await page.getByTestId("answer").fill("2");
    await page.getByTestId("to-lesson").click();
    await expect(page.getByTestId("lesson-content")).toBeVisible();
    await page.goBack();
    await expect(page.getByTestId("prompt-spoken")).toHaveText("6 plus 5. What is the sum?");
    await expect(page.getByTestId("answer")).toHaveValue("2");
  });

  test("5. keyboard only: open the lesson from the question, use the notice, return", async ({ page }) => {
    await startOn(page, "numbers.addition.crossing-ten", "100");
    await page.getByTestId("to-lesson").focus();
    await page.keyboard.press("Enter");
    await expect(page.getByTestId("lesson-gate").getByRole("heading")).toBeFocused();
    await page.keyboard.press("Tab");
    await expect(page.getByTestId("gate-open")).toBeFocused();
    await page.keyboard.press("Enter");
    await expect(page.getByTestId("lesson-content")).toBeVisible();
    await page.getByTestId("return-to-question").focus();
    await page.keyboard.press("Enter");
    await expect(page.getByTestId("prompt")).toBeVisible();
  });
});

test.describe("the lesson page: chunk, keyboard, targets, zoom (specs/003 T054, T055)", () => {
  test("6. the practice route does not load the lesson chunk; opening the lesson does", async ({ page }) => {
    const chunks: string[] = [];
    page.on("request", (request) => {
      if (/\/assets\/LessonView-[^/]*\.js$/.test(request.url())) chunks.push(request.url());
    });
    await page.goto("/");
    await page.evaluate(() => window.localStorage.clear());
    await page.goto("/practice/numbers.addition-within-20");
    await expect(page.getByTestId("prompt")).toBeVisible();
    expect(chunks).toHaveLength(0);
    await page.getByTestId("to-lesson").click();
    await expect(page.locator("[data-testid=lesson-content], [data-testid=lesson-gate]").first()).toBeVisible();
    if (await page.getByTestId("lesson-gate").count()) await page.getByTestId("gate-open").click();
    await expect(page.getByTestId("lesson-content")).toBeVisible();
    expect(chunks.length).toBeGreaterThan(0);
  });

  test("7. keyboard only: Tab reaches the lesson's controls in order, each with visible focus", async ({ page }) => {
    await page.goto("/");
    await page.evaluate(() => window.localStorage.clear());
    await page.goto(LESSON);
    await expect(page.getByTestId("step-visual-make-ten")).toBeVisible();
    const reached = new Set<string>();
    for (let i = 0; i < 80; i++) {
      await page.keyboard.press("Tab");
      const focus = await page.evaluate(() => {
        const el = document.activeElement as HTMLElement | null;
        if (!el || el === document.body) return null;
        const shown = el.matches("input[type=radio]") ? (el.closest("label") as HTMLElement) : el;
        const style = getComputedStyle(shown);
        const visible = (style.outlineStyle !== "none" && style.outlineWidth !== "0px") || style.boxShadow !== "none";
        const name = el.dataset.testid ?? (el.matches("input[type=radio]") ? "explorer-choice" : el.closest(".mkx-section-link") ? "section-link" : el.closest(".mkx-lesson-footer") ? `footer:${el.textContent}` : el.tagName.toLowerCase());
        return { name, visible };
      });
      if (!focus) continue;
      expect(focus.visible, `${focus.name} shows focus`).toBe(true);
      reached.add(focus.name.startsWith("practice-") ? "practice-entry" : focus.name.startsWith("explorer-") ? "explorer-choice" : focus.name);
    }
    for (const control of ["section-link", "explorer-choice", "step-visual-next", "practice-entry", "footer:Rediger leksjonen", "footer:Foreslå en forbedring"]) {
      expect([...reached], control).toContain(control);
    }
    // The explorer and the step visual work from the keyboard alone.
    await page.getByTestId("explorer-3").focus();
    await page.keyboard.press("ArrowRight");
    await expect(page.getByTestId("explorer-sentence")).toHaveText("4 og 6 blir 10.");
    await page.getByTestId("step-visual-next").focus();
    await page.keyboard.press("Enter");
    await expect(page.getByTestId("step-visual-text")).toContainText("2");
  });

  test("8. the lesson's controls are at least 44 by 44 at the iPad viewport", async ({ page }, testInfo) => {
    test.skip(testInfo.project.name !== "ipad", "iPad viewport only");
    await startOn(page, "numbers.addition.crossing-ten", "100");
    await page.getByTestId("to-lesson").click();
    await expect(page.getByTestId("lesson-gate")).toBeVisible();
    const check = async (locator: ReturnType<Page["locator"]>, label: string) => {
      const count = await locator.count();
      expect(count, label).toBeGreaterThan(0);
      for (let i = 0; i < count; i++) {
        const box = await locator.nth(i).boundingBox();
        expect(box, `${label} ${i}`).not.toBeNull();
        expect(box!.width, `${label} ${i} width`).toBeGreaterThanOrEqual(44);
        expect(box!.height, `${label} ${i} height`).toBeGreaterThanOrEqual(44);
      }
    };
    await check(page.getByTestId("lesson-gate").getByRole("button"), "notice button");
    await check(page.getByTestId("return-to-question"), "back to your question");
    await check(page.getByTestId("return-dismiss"), "dismiss");
    await page.getByTestId("gate-open").click();
    await expect(page.getByTestId("step-visual-make-ten")).toBeVisible();
    await check(page.locator(".mkx-explorer__choice"), "explorer choice");
    await check(page.getByTestId("step-visual-make-ten").getByRole("button"), "step button");
    await check(page.locator("[data-testid^=practice-numbers]"), "practice entry");
    await check(page.locator(".mkx-section-link"), "section link");
    await check(page.getByTestId("lesson-contribute").getByRole("link"), "contribution link");
  });

  test("9. at 200 percent zoom the page does not scroll sideways", async ({ page }, testInfo) => {
    test.skip(testInfo.project.name !== "desktop", "desktop viewport only");
    await page.setViewportSize({ width: 640, height: 400 }); // 1280 by 800 at 200 percent
    await page.goto("/");
    await page.evaluate(() => window.localStorage.clear());
    await page.goto(LESSON);
    await expect(page.getByTestId("step-visual-make-ten")).toBeVisible();
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(overflow).toBeLessThanOrEqual(0);
  });
});

test.describe("direct section links (specs/003 review of PR 30)", () => {
  test("10. /lessons/…#why lands on that section once the lesson has rendered", async ({ page }) => {
    await page.goto("/");
    await page.evaluate(() => window.localStorage.clear());
    await page.goto(`${LESSON}#why`);
    await expect(page.locator("#why")).toBeVisible();
    await expect.poll(async () => page.evaluate(() => Math.round(document.getElementById("why")!.getBoundingClientRect().top))).toBeLessThan(120);
    await expect.poll(async () => page.evaluate(() => Math.round(document.getElementById("why")!.getBoundingClientRect().top))).toBeGreaterThanOrEqual(0);
  });

  test("11. going back to a section link inside the app lands on the section, and the heading leaves the focus alone", async ({ page }) => {
    await page.goto("/");
    await page.evaluate(() => window.localStorage.clear());
    await page.goto(`${LESSON}#why`);
    await expect(page.locator("#why")).toBeVisible();
    await page.getByRole("navigation").getByRole("link", { name: "Mitt arbeid" }).click();
    await expect(page.getByRole("heading", { level: 1, name: "Mitt arbeid" })).toBeFocused();
    await page.goBack();
    await expect(page).toHaveURL(/#why$/);
    await expect(page.locator("#why")).toBeVisible();
    await expect(page.getByRole("heading", { level: 1 })).toContainText("Tiervenner");
    await expect(page.getByRole("heading", { level: 1 })).not.toBeFocused();
    await expect.poll(async () => page.evaluate(() => Math.round(document.getElementById("why")!.getBoundingClientRect().top))).toBeLessThan(120);
    await expect.poll(async () => page.evaluate(() => Math.round(document.getElementById("why")!.getBoundingClientRect().top))).toBeGreaterThanOrEqual(0);
  });
});

test.describe("opening a lesson (profiles keyboard walkthrough, 2026-12-17)", () => {
  test("12. from the lesson list by keyboard, the lesson's heading has the focus and the title names the lesson", async ({ page }) => {
    const heading = page.getByRole("heading", { level: 1 });
    /** The title is the lesson's own, then the app. */
    const expectNamed = async () => expect(page).toHaveTitle(`${(await heading.textContent())!.trim()} – MathKX`);
    await page.goto("/");
    await page.evaluate(() => window.localStorage.clear());
    // The first load leaves the focus where the browser puts it.
    await page.goto(LESSON);
    await expect(heading).toContainText("Tiervenner");
    await expectNamed();
    expect(await page.evaluate(() => document.activeElement === document.body)).toBe(true);

    await page.goto("/");
    await expect(page).toHaveTitle("Leksjoner – MathKX");
    await page.getByRole("link", { name: "Tiervenner" }).focus();
    await page.keyboard.press("Enter");
    await expect(heading).toContainText("Tiervenner");
    await expect(heading).toBeFocused();
    await expectNamed();
    await page.getByTestId("lang-en").click();
    await expect(heading).toContainText("Number bonds");
    await expectNamed();
  });
});
