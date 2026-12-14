// A signed-in learner's recovery codes, password, and devices (specs/007 contracts/app.md "Settings"; US5 scenarios 3 to 5,
// FR-010 to FR-013; T070).
import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { App } from "../src/App";
import { LANGUAGE_KEY } from "../src/state/storage";
import { createFakeApi, RECOVERY_CODES } from "./fakeApi";

const ID = "MKX-7K3P9QXD";
const OTHER = "MKX-22222222";
const PASSWORD = "plumtreeriver";
const NEW_PASSWORD = "orchardlantern";

async function openSettings(devices: string[] = ["2026-12-14T09:00:00Z"]) {
  window.localStorage.setItem(LANGUAGE_KEY, "en");
  const api = createFakeApi({ profiles: { learnerId: ID } });
  api.devices.splice(0, 1, ...devices);
  const view = render(<App api={api} initialPath="/settings" />);
  const user = userEvent.setup();
  await screen.findByTestId("devices-count");
  return { api, user, ...view };
}

async function makeCodes(user: ReturnType<typeof userEvent.setup>) {
  await user.type(screen.getByLabelText("Your password"), PASSWORD);
  await user.click(screen.getByRole("button", { name: "Make new codes" }));
}

async function changePassword(user: ReturnType<typeof userEvent.setup>) {
  await user.type(screen.getByLabelText("The password you have now"), PASSWORD);
  await user.type(screen.getByLabelText("New password"), NEW_PASSWORD);
  await user.click(screen.getByRole("button", { name: "Change password" }));
}

const everythingKept = () => JSON.stringify(window.localStorage) + JSON.stringify(window.sessionStorage) + window.location.href;

describe("new recovery codes", () => {
  afterEach(() => vi.restoreAllMocks());

  it("says that the old ones stop working, asks for the password, and shows ten codes once", async () => {
    const { user } = await openSettings();
    expect(screen.getByTestId("settings-page").textContent).toContain("When you make new codes, all the old ones stop working.");

    await makeCodes(user);

    const panel = await screen.findByTestId("recovery-codes");
    expect(within(panel).getAllByTestId("recovery-code").map((code) => code.textContent)).toEqual(RECOVERY_CODES);
    expect(panel.textContent).toContain("Anyone who has the ID and one code can take over the profile.");
    expect(document.activeElement).toBe(panel);
    expect(everythingKept()).not.toContain(RECOVERY_CODES[0]);

    await user.click(within(panel).getByRole("button", { name: "I have saved the codes" }));
    expect(document.body.textContent).not.toContain(RECOVERY_CODES[0]);
    expect((screen.getByLabelText("Your password") as HTMLInputElement).value).toBe("");
    expect(document.activeElement).toBe(screen.getByRole("heading", { name: "Recovery codes" }));
  });

  it("are downloaded as a file with the warning and without the ID, which is the other half", async () => {
    const { user } = await openSettings();
    await makeCodes(user);
    const files: Blob[] = [];
    const names: string[] = [];
    URL.createObjectURL = vi.fn((blob: Blob) => (files.push(blob), "blob:codes"));
    URL.revokeObjectURL = vi.fn();
    vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(function (this: HTMLAnchorElement) {
      names.push(this.download);
    });

    await user.click(await screen.findByRole("button", { name: "Download the codes" }));

    expect(names).toEqual(["mathkx-recovery-codes.txt"]);
    const text = await files[0]!.text();
    for (const code of RECOVERY_CODES) expect(text).toContain(code);
    expect(text).toContain("Anyone who has the ID and one code can take over the profile.");
    expect(text).not.toContain(ID);
  });

  it("stay on screen across a language switch", async () => {
    const { user } = await openSettings();
    await makeCodes(user);
    await screen.findByTestId("recovery-codes");

    await user.click(screen.getByTestId("lang-nb"));

    expect(screen.getAllByTestId("recovery-code")).toHaveLength(10);
    expect(screen.getByText("Jeg har lagret kodene")).toBeTruthy();
  });

  it("says at the field that the password is wrong", async () => {
    const { api, user } = await openSettings();
    api.refuse.set("newRecoveryCodes", [400, "no-match"]);

    await makeCodes(user);

    await waitFor(() => expect(screen.getByTestId("codes-password-alert").textContent).toBe("That is not your password."));
    expect(document.activeElement).toBe(screen.getByLabelText("Your password"));
    expect(screen.queryByTestId("recovery-codes")).toBeNull();
  });

  it("says that the old ones may be gone when there was no answer", async () => {
    const { api, user } = await openSettings();
    api.fail.add("newRecoveryCodes");

    await makeCodes(user);

    expect((await screen.findByTestId("codes-error")).textContent).toBe("There was no answer. The old codes may have stopped working, so make new codes again.");
  });
});

describe("changing the password", () => {
  it("keeps this device signed in, says that the others are not, and shows the devices anew", async () => {
    const { api, user } = await openSettings(["2026-12-14T09:00:00Z", "2026-12-02T09:00:00Z"]);
    expect(screen.getByTestId("settings-page").textContent).toContain("When you change your password, you are signed out on every other device.");

    await changePassword(user);

    await waitFor(() => expect(screen.getByTestId("password-status").textContent).toBe("The password is changed. You are signed out on every other device."));
    await waitFor(() => expect(screen.getByTestId("devices-count").textContent).toBe("You are signed in on 1 device, the one you are using now."));
    expect((screen.getByLabelText("The password you have now") as HTMLInputElement).value).toBe("");
    expect((screen.getByLabelText("New password") as HTMLInputElement).value).toBe("");
    expect(api.calls.filter((call) => call === "changePassword")).toHaveLength(1);
    expect(everythingKept()).not.toMatch(new RegExp(`${PASSWORD}|${NEW_PASSWORD}`));
  });

  it("shows each refusal at the field it is about, with the focus there", async () => {
    const { api, user } = await openSettings();
    for (const [code, text, label, field] of [
      ["no-match", "That is not your password.", "The password you have now", "password-current"],
      ["too-short", "The password must have at least 8 characters.", "New password", "password-new"],
      ["too-common", "That password is too common. Choose another one.", "New password", "password-new"],
    ] as const) {
      api.refuse.set("changePassword", [400, code]);
      await changePassword(user);
      await waitFor(() => expect(screen.getByTestId(`${field}-alert`).textContent).toBe(text));
      expect(screen.getByLabelText(label).closest(".ds-field")!.textContent).toContain(text);
      expect(document.activeElement).toBe(screen.getByLabelText(label));
      expect(screen.getByTestId("password-status").textContent).toBe("");
    }
  });

  it("announces a refusal when Enter left the focus in the field", async () => {
    const { api, user } = await openSettings();
    const region = screen.getByTestId("password-new-alert");
    expect(region.getAttribute("role")).toBe("alert"); // there before the text, so the text is announced
    api.refuse.set("changePassword", [400, "too-common"]);

    await user.type(screen.getByLabelText("The password you have now"), PASSWORD);
    await user.type(screen.getByLabelText("New password"), "password1{Enter}");

    await waitFor(() => expect(region.textContent).toBe("That password is too common. Choose another one."));
    expect(screen.getByTestId("password-new-alert")).toBe(region);
  });

  it("says when there have been too many tries, and when there was no answer", async () => {
    const { api, user } = await openSettings();
    api.refuse.set("changePassword", [429, "too-many-tries"]);
    await changePassword(user);
    expect((await screen.findByTestId("password-error")).textContent).toBe("Too many tries. Wait a minute, then try again.");

    api.fail.add("changePassword");
    await user.click(screen.getByRole("button", { name: "Change password" }));
    await waitFor(() => expect(screen.getByTestId("password-error").textContent).toContain("the password may have been changed"));
  });

  it("is sent again with a new token when another tab changed the session", async () => {
    const { api, user } = await openSettings();
    api.refuse.set("changePassword", [400, "csrf"]);

    await changePassword(user);

    await waitFor(() => expect(screen.getByTestId("password-status").textContent).toContain("The password is changed."));
    expect(api.calls.slice(-4)).toEqual(["changePassword", "getSession", "changePassword", "getSettings"]);
  });

  it("is not made on another learner's profile when another tab signed them in", async () => {
    const { api, user } = await openSettings();
    api.signInAs(OTHER);

    await changePassword(user);

    await waitFor(() => expect(window.location.pathname).toBe("/"));
    expect(api.calls).not.toContain("changePassword");
  });

  it("tells a learner whose session has ended, and keeps nothing on screen", async () => {
    const { api, user } = await openSettings();
    api.expire();

    await changePassword(user);

    await screen.findByTestId("session-ended");
    expect(screen.queryByTestId("settings-page")).toBeNull();
    expect(document.body.innerHTML).not.toContain(ID);
  });
});

describe("the signed-in devices", () => {
  it("shows how many there are and the date each was last used, and nothing else", async () => {
    const { user } = await openSettings(["2026-12-14T12:00:00", "2026-12-02T12:00:00"]); // local times, so the dates hold in any time zone

    expect(screen.getByTestId("devices-count").textContent).toBe("You are signed in on 2 devices, including the one you are using now.");
    expect(within(screen.getByTestId("devices")).getAllByRole("listitem").map((item) => item.textContent)).toEqual(["Last used 14 December 2026", "Last used 2 December 2026"]);

    await user.click(screen.getByTestId("lang-nb"));
    expect(within(screen.getByTestId("devices")).getAllByRole("listitem")[0]!.textContent).toBe("Sist brukt 14. desember 2026");
  });

  it("are never another learner's, when another tab signed them in", async () => {
    window.localStorage.setItem(LANGUAGE_KEY, "en");
    const api = createFakeApi({ profiles: { learnerId: ID } });
    api.devices.push("2026-12-02T12:00:00");
    api.hold("getSettings");
    render(<App api={api} initialPath="/settings" />);
    await waitFor(() => expect(api.calls).toContain("getSettings"));
    const shown: string[] = [];
    const watch = new MutationObserver(() => shown.push(document.body.textContent ?? ""));
    watch.observe(document.body, { childList: true, subtree: true, characterData: true });

    api.signInAs(OTHER);
    api.release("getSettings");

    await waitFor(() => expect(window.location.pathname).toBe("/"));
    watch.disconnect();
    expect(shown.join()).not.toContain("You are signed in on");
  });

  it("offers to try again when they could not be loaded, and the rest of the page works", async () => {
    window.localStorage.setItem(LANGUAGE_KEY, "en");
    const api = createFakeApi({ profiles: { learnerId: ID } });
    api.fail.add("getSettings");
    render(<App api={api} initialPath="/settings" />);
    const user = userEvent.setup();
    await screen.findByTestId("devices-failed");
    expect(screen.getByRole("button", { name: "Make new codes" })).toBeTruthy();

    api.fail.clear();
    await user.click(screen.getByTestId("devices-retry"));

    await screen.findByTestId("devices-count");
  });
});

describe("signing out everywhere", () => {
  it("ends every session, this one included, and leaves nothing of the profile", async () => {
    const { api, user } = await openSettings();
    await makeCodes(user);
    await screen.findByTestId("recovery-codes");

    await user.click(screen.getByRole("button", { name: "Sign out everywhere" }));

    await screen.findByRole("link", { name: "Sign in" });
    expect(api.calls).toContain("endAllSessions");
    expect(api.calls).not.toContain("signOut");
    expect(window.location.pathname).toBe("/");
    expect(document.body.innerHTML + everythingKept()).not.toMatch(new RegExp(`${ID}|${RECOVERY_CODES[0]}`));
  });

  it("is still everywhere when it is tried again", async () => {
    const { api, user } = await openSettings();
    api.fail.add("endAllSessions");
    await user.click(screen.getByRole("button", { name: "Sign out everywhere" }));
    await screen.findByTestId("sign-out-failed");

    api.fail.clear();
    await user.click(screen.getByRole("button", { name: "Try again" }));

    await screen.findByRole("link", { name: "Sign in" });
    expect(api.calls.filter((call) => call === "endAllSessions")).toHaveLength(2);
    expect(api.calls).not.toContain("signOut");
  });

  it("is not claimed when this session had ended already, because the others may not have", async () => {
    const { api, user } = await openSettings();
    api.expire();

    await user.click(screen.getByRole("button", { name: "Sign out everywhere" }));

    expect((await screen.findByTestId("session-ended")).textContent).toContain("your other devices may still be signed in");
  });

  it("is not claimed when there was no answer and this session is over", async () => {
    const { api, user } = await openSettings();
    api.fail.add("endAllSessions");
    api.expire();

    await user.click(screen.getByRole("button", { name: "Sign out everywhere" }));

    expect((await screen.findByTestId("session-ended")).textContent).toContain("your other devices may still be signed in");
    expect(screen.queryByTestId("sign-out-failed")).toBeNull();
  });

  it("never signs out another learner, also when it is tried again", async () => {
    const { api, user } = await openSettings();
    api.fail.add("endAllSessions");
    await user.click(screen.getByRole("button", { name: "Sign out everywhere" }));
    await screen.findByTestId("sign-out-failed");
    const tries = api.calls.filter((call) => call === "endAllSessions").length;

    api.fail.clear();
    api.signInAs(OTHER); // in another tab
    await user.click(screen.getByRole("button", { name: "Try again" }));

    await screen.findByTestId("session-ended");
    expect(api.calls.filter((call) => call === "endAllSessions")).toHaveLength(tries);
    expect((await api.getSession()).learnerId).toBe(OTHER);
  });
});

describe("signing out, when another tab has signed in someone else", () => {
  it("shows that learner their own profile, and does not sign them out", async () => {
    const { api, user } = await openSettings();
    api.signInAs(OTHER);

    await user.click(screen.getByRole("button", { name: "Sign out" }));

    await waitFor(() => expect(window.location.pathname).toBe("/"));
    expect(api.calls).not.toContain("signOut");
    expect((await api.getSession()).learnerId).toBe(OTHER);
    await screen.findByRole("button", { name: "Sign out" });
    expect(document.body.innerHTML).not.toContain(ID);
  });
});
