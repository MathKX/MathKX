// The front page against the real service and content (specs/105).
import { expect, test } from "@playwright/test";

const AREAS = ["Hele tall", "Brøk", "Desimaltall", "Prosent", "Negative tall", "Potenser og røtter", "Algebra og funksjoner", "Geometri", "Måling, fart og forhold", "Statistikk og sannsynlighet"];

test.beforeEach(async ({ page }) => {
  await page.goto("/");
  await page.evaluate(() => window.localStorage.clear());
  await page.goto("/");
  await expect(page.getByTestId("lesson-area")).toHaveCount(AREAS.length);
});

test("every lesson is under one area, in the areas' order, and open on a wide screen", async ({ page }) => {
  expect(await page.locator(".mkx-area__name").allTextContents()).toEqual(AREAS);
  const served = ((await (await page.request.get("/api/lessons")).json()) as { id: string }[]).map((l) => l.id);
  expect(await page.getByTestId("lesson-row").evaluateAll((rows) => rows.map((r) => (r as HTMLElement).dataset.lesson))).toEqual(served);
  await expect(page.getByRole("link", { name: "Hva er en brøk?" })).toBeVisible();
  await expect(page.getByTestId("left-off")).toHaveCount(0);
});

test("turning the tablet closes and opens the areas, but not one the learner has chosen", async ({ page }) => {
  await page.setViewportSize({ width: 768, height: 1024 });
  const fractions = page.getByRole("button", { name: /^Brøk/ });
  await expect(fractions).toHaveAttribute("aria-expanded", "false");
  await fractions.click();
  await page.setViewportSize({ width: 1024, height: 768 });
  await expect(page.getByRole("button", { name: /^Prosent/ })).toHaveAttribute("aria-expanded", "true");
  await fractions.click();
  await expect(fractions).toHaveAttribute("aria-expanded", "false");
  await page.setViewportSize({ width: 768, height: 1024 });
  await expect(page.getByRole("button", { name: /^Prosent/ })).toHaveAttribute("aria-expanded", "false");
  await page.setViewportSize({ width: 1024, height: 768 });
  await expect(page.getByRole("button", { name: /^Prosent/ })).toHaveAttribute("aria-expanded", "true");
  await expect(fractions).toHaveAttribute("aria-expanded", "false");
});

test("on a phone the areas are closed, and one opens with the keyboard", async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await expect(page.getByRole("link", { name: "Hva er en brøk?" })).toBeHidden();
  const toggle = page.getByRole("button", { name: /^Brøk/ });
  await toggle.focus();
  await page.keyboard.press("Enter");
  await expect(page.getByRole("link", { name: "Hva er en brøk?" })).toBeVisible();
  await expect(toggle).toHaveAttribute("aria-expanded", "true");
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
  for (const target of [toggle, page.getByRole("listitem").filter({ hasText: "Hva er en brøk?" })]) expect((await target.boundingBox())!.height).toBeGreaterThanOrEqual(44);
});

test("a search opens a lesson, and the way back leads to the same search and to the lesson", async ({ page }) => {
  await page.getByLabel("Søk i leksjonene").fill("standardform");
  await expect(page.getByTestId("lesson-found")).toHaveText("Én leksjon passer til søket.");
  await page.getByRole("link", { name: "Tall på standardform" }).click();
  await expect(page.getByTestId("lesson-content")).toBeVisible();
  await expect(page.getByTestId("lesson-status")).toHaveText("Utkast");
  await page.goBack();
  await expect(page.getByLabel("Søk i leksjonene")).toHaveValue("standardform");
  await expect(page.getByTestId("left-off-link")).toHaveText("Åpne leksjonen: Tall på standardform");
  await expect(page.getByTestId("lesson-mark")).toHaveText("Åpnet");
});

test("in English, and after practice the way back leads to it", async ({ page }) => {
  await page.goto("/practice/numbers.addition-within-20");
  await expect(page.getByTestId("prompt")).toBeVisible();
  await page.goto("/");
  await page.getByTestId("lang-en").click();
  await expect(page.getByRole("button", { name: /^Whole numbers/ })).toBeVisible();
  await page.getByTestId("left-off-link").click();
  await expect(page).toHaveURL(/\/practice\/numbers\.addition-within-20$/);
  await expect(page.getByTestId("prompt")).toBeVisible();
});
