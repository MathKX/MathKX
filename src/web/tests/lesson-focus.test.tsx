// A lesson's heading takes the focus when the lesson is opened inside the app, as other pages' headings do (specs/004
// FR-016; profiles keyboard walkthrough, 2026-12-17), but not on the app's first load, and not when the address names a
// section of the lesson, which is where that link lands. The router remembers an in-app navigation for the module's
// life, so the first-load case runs first in this file.
import { act, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { App } from "../src/App";
import { createFakeApi } from "./fakeApi";

const LESSON = "/lessons/number-bonds-to-ten";

afterEach(() => {
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

describe("the lesson's heading", () => {
  it("leaves the focus where the browser put it on the first load", async () => {
    window.history.replaceState(null, "", LESSON);
    render(<App api={createFakeApi()} initialPath={LESSON} />);
    const heading = await screen.findByRole("heading", { level: 1, name: "Tiervenner" });
    await screen.findByRole("heading", { level: 2, name: /Hva er tiervenner\?/ });
    expect(heading.getAttribute("tabindex")).toBe("-1");
    expect(document.activeElement).toBe(document.body);
  });

  it("takes the focus when the lesson is opened from the lesson list", async () => {
    const user = userEvent.setup();
    render(<App api={createFakeApi()} initialPath="/" />);
    await user.click(await screen.findByRole("link", { name: "Tiervenner" }));
    const heading = await screen.findByRole("heading", { level: 1, name: "Tiervenner" });
    expect(document.activeElement).toBe(heading);
  });

  it("leaves the focus alone when the address names a section, as going back to a section link does", async () => {
    render(<App api={createFakeApi()} initialPath="/" />);
    await screen.findByRole("link", { name: "Tiervenner" });
    act(() => {
      window.history.pushState(null, "", `${LESSON}#why`);
      window.dispatchEvent(new PopStateEvent("popstate"));
    });
    const heading = await screen.findByRole("heading", { level: 1, name: "Tiervenner" });
    await screen.findByRole("heading", { level: 2, name: /Hva er tiervenner\?/ });
    expect(document.activeElement).not.toBe(heading);
  });
});
