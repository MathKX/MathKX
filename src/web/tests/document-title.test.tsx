// The document's title names the page, then the app, in the selected language, and never holds learner data
// (profiles keyboard walkthrough, 2026-12-17).
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { App } from "../src/App";
import { documentTitle } from "../src/documentTitle";
import { LANGS } from "../src/i18n";
import type { Route } from "../src/router";
import { LANGUAGE_KEY } from "../src/state/storage";
import { createFakeApi, PILOT_CHECK } from "./fakeApi";

afterEach(() => {
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
  document.title = "MathKX";
});

const ROUTES: readonly Route["name"][] = ["lessons", "lesson", "practice", "record", "replay", "session", "check", "checkRun", "setup", "signIn", "recover", "settings", "privacy", "unknown"];

describe("documentTitle", () => {
  it.each(LANGS)("names every route, then MathKX (%s)", (lang) => {
    for (const route of ROUTES) {
      const title = documentTitle(lang, route);
      expect(title, route).toMatch(/^\S.* – MathKX$/u);
      expect(title, route).not.toMatch(/[{}]/);
    }
  });

  it("names the pages in the selected language", () => {
    expect(documentTitle("nb", "lessons")).toBe("Leksjoner – MathKX");
    expect(documentTitle("en", "lessons")).toBe("Lessons – MathKX");
    expect(documentTitle("nb", "record")).toBe("Mitt arbeid – MathKX");
    expect(documentTitle("en", "settings")).toBe("Settings – MathKX");
    expect(documentTitle("en", "setup")).toBe("Create a profile – MathKX");
    // A question in the record is named without its date.
    expect(documentTitle("nb", "replay")).toBe("Oppgave fra Mitt arbeid – MathKX");
  });

  it("uses a page's own title when it has one, and the route's name until then", () => {
    expect(documentTitle("en", "lesson", "Number bonds to ten")).toBe("Number bonds to ten – MathKX");
    expect(documentTitle("en", "lesson", null)).toBe("Lesson – MathKX");
    // Braces in content are text, not placeholders.
    expect(documentTitle("en", "lesson", "{page}")).toBe("{page} – MathKX");
  });
});

describe("the document's title in the app", () => {
  it("follows navigation and a language switch", async () => {
    const user = userEvent.setup();
    render(<App api={createFakeApi()} initialPath="/" />);
    await waitFor(() => expect(document.title).toBe("Leksjoner – MathKX"));

    await user.click(screen.getByTestId("lang-en"));
    await waitFor(() => expect(document.title).toBe("Lessons – MathKX"));

    // A lesson is named by its own title once it has loaded, and that follows the language too.
    await user.click(await screen.findByRole("link", { name: "Number bonds to ten" }));
    await screen.findByTestId("lesson-page");
    await waitFor(() => expect(document.title).toBe("Number bonds to ten – MathKX"));
    await user.click(screen.getByTestId("lang-nb"));
    await waitFor(() => expect(document.title).toBe("Tiervenner – MathKX"));

    // The lesson's title does not outlive the lesson.
    await user.click(screen.getByRole("link", { name: "Mitt arbeid" }));
    await waitFor(() => expect(document.title).toBe("Mitt arbeid – MathKX"));
  });

  it("names a check by its title", async () => {
    window.localStorage.setItem(LANGUAGE_KEY, "en");
    render(<App api={createFakeApi()} initialPath={`/checks/${PILOT_CHECK.id}`} />);
    await screen.findByTestId("check-scope");
    await waitFor(() => expect(document.title).toBe("Check your understanding: Number bonds and addition – MathKX"));
  });

  it("holds neither the learner ID nor the email address on a signed-in learner's settings", async () => {
    const id = "MKX-7K3P9QXD";
    const address = "kari@example.no";
    window.localStorage.setItem(LANGUAGE_KEY, "en");
    const api = createFakeApi({ profiles: { learnerId: id } });
    Object.assign(api.email, { verified: address });
    render(<App api={api} initialPath="/settings" />);
    await screen.findByTestId("devices-count");
    expect(document.body.textContent).toContain(address);
    await waitFor(() => expect(document.title).toBe("Settings – MathKX"));
    expect(document.title).not.toContain(id);
    expect(document.title).not.toContain(address);
  });
});
