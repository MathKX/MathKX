// Text links are told from the text around them without hover or focus: Designsystemet's link colour and an underline,
// in light and dark, and they keep their 44 by 44 targets (profiles keyboard walkthrough, 2026-12-17). The app bar's
// navigation, the brand, and the lesson cards keep their own look.
import { expect, test, type Locator, type Page } from "@playwright/test";

const LESSON = "/lessons/number-bonds-to-ten";
const SCHEMES = ["light", "dark"] as const;

/** A link's underline, colour, and size, its contrast with what it stands on, and the colour of the page's text. */
const look = (link: Locator) =>
  link.evaluate((el) => {
    const rgb = (color: string) => (color.match(/[\d.]+/g) ?? []).map(Number);
    const luminance = (color: string) => {
      const [r = 0, g = 0, b = 0] = rgb(color).map((v) => {
        const c = v / 255;
        return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
      });
      return 0.2126 * r + 0.7152 * g + 0.0722 * b;
    };
    let background = "rgb(255, 255, 255)";
    for (let node: Element | null = el; node; node = node.parentElement) {
      const color = getComputedStyle(node).backgroundColor;
      const parts = rgb(color);
      if (parts.length === 3 || (parts.length === 4 && parts[3]! > 0)) {
        background = color;
        break;
      }
    }
    const style = getComputedStyle(el);
    const [light, dark] = [luminance(style.color), luminance(background)].sort((a, b) => b - a);
    const box = el.getBoundingClientRect();
    return {
      underline: style.textDecorationLine.includes("underline"),
      color: style.color,
      text: getComputedStyle(document.body).color,
      contrast: (light! + 0.05) / (dark! + 0.05),
      width: box.width,
      height: box.height,
    };
  });

async function expectTextLink(link: Locator, label: string) {
  await expect(link, label).toBeVisible();
  const l = await look(link);
  expect(l.underline, `${label} is underlined`).toBe(true);
  expect(l.color, `${label} has the link colour, not the text's`).not.toBe(l.text);
  expect(l.contrast, `${label} contrast`).toBeGreaterThanOrEqual(4.5);
  expect(l.width, `${label} width`).toBeGreaterThanOrEqual(44);
  expect(l.height, `${label} height`).toBeGreaterThanOrEqual(44);
}

async function expectOwnLook(link: Locator, label: string) {
  await expect(link, label).toBeVisible();
  expect((await look(link)).underline, `${label} keeps its own look`).toBe(false);
}

const profilesOn = async (page: Page) => ((await (await page.request.get("/api/session")).json()) as { profiles: string }).profiles === "available";

for (const scheme of SCHEMES) {
  test(`text links look like links, and the app bar and the lesson list as they were (${scheme})`, async ({ page }) => {
    await page.emulateMedia({ colorScheme: scheme });
    await page.goto("/");
    await page.evaluate(() => window.localStorage.clear());
    await page.goto("/");
    await expectOwnLook(page.locator(".mkx-brand"), "the brand");
    for (const link of await page.locator(".mkx-nav a").all()) await expectOwnLook(link, "a navigation link");
    await expectOwnLook(page.locator(".mkx-lesson-row__link").first(), "a lesson in the list");

    await page.goto(LESSON);
    await expectTextLink(page.locator("[data-testid^=check-entry-]").first(), "Check my understanding");
    for (const link of await page.getByTestId("lesson-contribute").getByRole("link").all()) await expectTextLink(link, "a contribution link");
    await expectOwnLook(page.locator(".mkx-section-link").first(), "a section's link");

    // The footer, and setup's way to sign in instead, come with profiles.
    if (await profilesOn(page)) {
      await expectTextLink(page.getByTestId("footer").getByRole("link"), "Privacy in the footer");
      await page.goto("/profile/new");
      await expectTextLink(page.getByTestId("setup-privacy"), "Read what MathKX stores");
      await expectTextLink(page.getByTestId("page").getByRole("link", { name: "Jeg har allerede en profil" }), "I have a profile already");
    }
  });
}
