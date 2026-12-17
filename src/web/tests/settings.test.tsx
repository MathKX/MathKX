// A signed-in learner's recovery address, recovery codes, password, and devices (specs/007 contracts/app.md "Settings";
// US5 scenarios 1 to 5, FR-010 to FR-013, FR-018, FR-019; T070, T079), and downloading the work and deleting the profile
// (scenarios 6 and 7, FR-031, FR-033; T090).
import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { App } from "../src/App";
import { LANGUAGE_KEY } from "../src/state/storage";
import { createFakeApi, EMAIL_CODE, RECOVERY_CODES } from "./fakeApi";

const ID = "MKX-7K3P9QXD";
const OTHER = "MKX-22222222";
const PASSWORD = "plumtreeriver";
const NEW_PASSWORD = "orchardlantern";

async function openSettings(devices: string[] = ["2026-12-14T09:00:00Z"], email: { verified?: string; pending?: string } = {}) {
  window.localStorage.setItem(LANGUAGE_KEY, "en");
  const api = createFakeApi({ profiles: { learnerId: ID } });
  api.devices.splice(0, 1, ...devices);
  Object.assign(api.email, email);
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

const ADDRESS = "kari@example.no";
const NEW_ADDRESS = "kari.ny@example.no";
const openWithEmail = (email: { verified?: string; pending?: string }) => openSettings(undefined, email);

async function sendCode(user: ReturnType<typeof userEvent.setup>, address: string) {
  const field = screen.getByTestId("email-address");
  await user.clear(field);
  await user.type(field, address);
  await user.click(screen.getByRole("button", { name: "Send code" }));
}

async function confirm(user: ReturnType<typeof userEvent.setup>, code = EMAIL_CODE) {
  await user.clear(await screen.findByLabelText("Code from the email"));
  await user.type(screen.getByLabelText("Code from the email"), code);
  await user.click(screen.getByRole("button", { name: "Confirm" }));
}

/** What was done is said, and has the focus, because the button that did it may be gone. */
async function expectSaid(text: string) {
  await waitFor(() => expect(screen.getByTestId("email-said").textContent).toBe(text));
  expect(document.activeElement).toBe(screen.getByTestId("email-said"));
}

describe("the recovery address", () => {
  it("is added once its code is typed, and says who could use it", async () => {
    const { api, user } = await openSettings();
    expect(screen.getByTestId("settings-page").textContent).toContain("Anyone who can read the email sent to the address can take over the profile.");
    expect(screen.queryByTestId("email-remove")).toBeNull();

    await sendCode(user, ` ${ADDRESS} `);

    await expectSaid(`We have sent a code to ${ADDRESS}.`);
    expect(api.calls).toContain(`requestEmail ${ADDRESS} en`);
    expect(screen.getByTestId("email-pending").textContent).toBe(`${ADDRESS} is not confirmed yet. Type the code we sent to it.`);
    expect(screen.queryByTestId("email-verified")).toBeNull();

    await confirm(user);

    await expectSaid("The email address is confirmed.");
    expect(screen.getByTestId("email-verified").textContent).toBe(`Your recovery address is ${ADDRESS}.`);
    expect(screen.queryByLabelText("Code from the email")).toBeNull();
    expect(everythingKept()).not.toMatch(new RegExp(`${ADDRESS}|${EMAIL_CODE}`));
  });

  it("is refused at its field when it is not an address", async () => {
    const { api, user } = await openSettings();
    api.refuse.set("requestEmail", [400, "invalid-email"]);

    await sendCode(user, "kari");

    await waitFor(() => expect(screen.getByTestId("email-address-alert").textContent).toBe("Write a whole email address, like name@example.com."));
    expect(document.activeElement).toBe(screen.getByLabelText("Email address"));
    expect(screen.queryByTestId("email-said")).toBeNull();
  });

  it("can be corrected on the code screen, or left out", async () => {
    const { api, user } = await openSettings();
    await sendCode(user, "kari@example.n");
    await user.click(await screen.findByRole("button", { name: "Change the address" }));
    const field = screen.getByLabelText("Email address") as HTMLInputElement;
    expect(field.value).toBe("kari@example.n");
    expect(document.activeElement).toBe(field);

    await sendCode(user, ADDRESS);
    await expectSaid(`We have sent a code to ${ADDRESS}.`);

    await user.click(screen.getByRole("button", { name: "Continue without email" }));
    await expectSaid("No email address was added.");
    expect(api.email).toEqual({});
    expect((screen.getByLabelText("Email address") as HTMLInputElement).value).toBe(ADDRESS);
  });

  it("takes a new code after three wrong ones", async () => {
    const { user } = await openSettings();
    await sendCode(user, ADDRESS);
    const alert = () => screen.getByTestId("email-code-alert").textContent;
    for (const text of ["That code is not right.", "That code is not right.", "That code no longer works. Send a new one."]) {
      await confirm(user, "111111");
      await waitFor(() => expect(alert()).toBe(text));
      expect(document.activeElement).toBe(screen.getByLabelText("Code from the email"));
    }

    await confirm(user); // the right code, too late
    await waitFor(() => expect(alert()).toBe("That code no longer works. Send a new one."));
    expect(screen.queryByTestId("email-verified")).toBeNull();

    await user.click(screen.getByRole("button", { name: "Send a new code" }));
    await expectSaid(`We have sent a new code to ${ADDRESS}. The old one no longer works.`);
    expect((screen.getByLabelText("Code from the email") as HTMLInputElement).value).toBe("");
    expect(alert()).toBe("");
    await confirm(user);
    await expectSaid("The email address is confirmed.");
  });

  it("stays in use while a new one waits, and after the change is dropped", async () => {
    const { api, user } = await openWithEmail({ verified: ADDRESS });
    await user.click(screen.getByRole("button", { name: "Change the address" }));
    expect((screen.getByLabelText("New email address") as HTMLInputElement).value).toBe("");
    await sendCode(user, NEW_ADDRESS);

    await expectSaid(`We have sent a code to ${NEW_ADDRESS}.`);
    expect(screen.getByTestId("email-verified").textContent).toContain(ADDRESS);
    expect(screen.getByTestId("email-pending").textContent).toContain("Until then, the old address still works.");

    await user.click(screen.getByRole("button", { name: "Keep the old address" }));
    await expectSaid("The new address is not used. You keep the old one.");
    expect(api.email).toEqual({ verified: ADDRESS });
    expect(screen.queryByTestId("email-pending")).toBeNull();
  });

  it("is replaced by the new one once its code is typed", async () => {
    const { user } = await openWithEmail({ verified: ADDRESS });
    await user.click(screen.getByRole("button", { name: "Change the address" }));
    await sendCode(user, NEW_ADDRESS);
    await confirm(user);
    await expectSaid("The email address is confirmed.");
    expect(screen.getByTestId("email-verified").textContent).toBe(`Your recovery address is ${NEW_ADDRESS}.`);
  });

  it("still waits for its code when the page is opened again", async () => {
    await openWithEmail({ pending: ADDRESS });
    expect(screen.getByTestId("email-pending").textContent).toContain(ADDRESS);
    expect(screen.getByLabelText("Code from the email")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Send a new code" })).toBeTruthy();
  });

  it("is removed only after the learner was told what they lose", async () => {
    const { api, user } = await openWithEmail({ verified: ADDRESS, pending: NEW_ADDRESS });
    await user.click(screen.getByRole("button", { name: "Remove the address" }));

    const panel = screen.getByTestId("email-remove-panel");
    expect(document.activeElement).toBe(panel);
    expect(panel.textContent).toContain("You can then only get back in with your ID and a recovery code. If you lose your ID, the profile cannot be recovered.");
    expect(api.calls).not.toContain("removeEmail");

    await user.click(within(panel).getByRole("button", { name: "Keep the address" }));
    expect(api.calls).not.toContain("removeEmail");
    expect(document.activeElement).toBe(screen.getByRole("heading", { name: "Recovery email" }));

    await user.click(screen.getByRole("button", { name: "Remove the address" }));
    await user.click(within(screen.getByTestId("email-remove-panel")).getByRole("button", { name: "Remove the address" }));
    await expectSaid("The email address is removed.");
    expect(api.email).toEqual({});
    expect(document.body.textContent).not.toContain(ADDRESS);
  });

  it("tells too many sends from too many wrong codes", async () => {
    const { api, user } = await openWithEmail({ pending: ADDRESS });
    api.refuse.set("requestEmail", [429, "too-many-tries"]);
    await user.click(screen.getByRole("button", { name: "Send a new code" }));
    expect((await screen.findByTestId("email-error")).textContent).toBe("Too many codes have been sent. Wait an hour, then try again.");

    api.refuse.set("verifyEmail", [429, "too-many-tries"]);
    await confirm(user);
    await waitFor(() => expect(screen.getByTestId("email-error").textContent).toBe("Too many tries. Wait a minute, then try again."));
  });

  it("shows how it is now when the answer was lost after the change was made", async () => {
    const { api, user } = await openSettings();
    await sendCode(user, ADDRESS);
    const verify = api.verifyEmail.bind(api);
    api.verifyEmail = async (...call) => {
      await verify(...call);
      throw new TypeError("no answer");
    };

    await confirm(user);

    expect((await screen.findByTestId("email-error")).textContent).toContain("There was no answer, so the change may have been made.");
    expect(screen.getByTestId("email-verified").textContent).toContain(ADDRESS);
  });

  it("asks for the code, and not for another send, when only the answer to a change was lost", async () => {
    for (const reload of [false, true]) {
      const { api, user, unmount } = await openWithEmail({ verified: ADDRESS });
      const request = api.requestEmail.bind(api);
      api.requestEmail = async (...call) => {
        await request(...call);
        throw new TypeError("no answer");
      };
      if (reload) api.fail.add("getSettings"); // and then the settings have none either, until they are asked for again
      await user.click(screen.getByRole("button", { name: "Change the address" }));
      await sendCode(user, NEW_ADDRESS);
      if (reload) {
        await screen.findByTestId("email-failed");
        api.fail.clear();
        await user.click(screen.getByTestId("email-retry"));
      }

      await screen.findByLabelText("Code from the email");
      expect(screen.getByTestId("email-error").textContent).toContain("There was no answer");
      expect(screen.queryByTestId("email-address")).toBeNull();
      await confirm(user);
      await expectSaid("The email address is confirmed.");
      expect(api.calls.filter((call) => call.startsWith("requestEmail"))).toHaveLength(1);
      unmount();
    }
  });

  it("stays in the form when the change was not made", async () => {
    const { api, user } = await openWithEmail({ verified: ADDRESS });
    await user.click(screen.getByRole("button", { name: "Change the address" }));
    api.fail.add("requestEmail");

    await sendCode(user, NEW_ADDRESS);

    await screen.findByTestId("email-error");
    expect((screen.getByLabelText("New email address") as HTMLInputElement).value).toBe(NEW_ADDRESS);
  });

  it("does not say that the old one is kept when another tab has confirmed the new one", async () => {
    const { api, user } = await openWithEmail({ verified: ADDRESS, pending: NEW_ADDRESS });
    api.email.verified = NEW_ADDRESS;
    delete api.email.pending;

    await user.click(screen.getByRole("button", { name: "Keep the old address" }));

    await expectSaid("No new address is waiting for a code.");
    expect(screen.getByTestId("email-verified").textContent).toBe(`Your recovery address is ${NEW_ADDRESS}.`);
  });

  it("claims nothing about the address when neither the change nor the settings had an answer", async () => {
    const { api, user } = await openWithEmail({ verified: ADDRESS });
    await user.click(screen.getByRole("button", { name: "Remove the address" }));
    api.fail.add("removeEmail").add("getSettings");
    await user.click(screen.getByTestId("email-remove-yes"));

    await screen.findByTestId("email-failed");
    expect(screen.getByTestId("email-error").textContent).toContain("There was no answer");
    expect(screen.queryByTestId("email-verified")).toBeNull();

    api.fail.clear();
    await user.click(screen.getByTestId("email-retry"));
    await waitFor(() => expect(screen.queryByTestId("email-failed")).toBeNull());
  });

  it("is not changed on another learner's profile when another tab signed them in", async () => {
    const { api, user } = await openSettings();
    api.signInAs(OTHER);

    await sendCode(user, ADDRESS);

    await waitFor(() => expect(window.location.pathname).toBe("/"));
    expect(api.email).toEqual({});
  });

  it("is written in the language of the page, and keeps what was typed across a switch", async () => {
    const { api, user } = await openSettings();
    await user.type(screen.getByLabelText("Email address"), ADDRESS);
    await user.click(screen.getByTestId("lang-nb"));
    expect((screen.getByLabelText("E-postadresse") as HTMLInputElement).value).toBe(ADDRESS);

    await user.click(screen.getByRole("button", { name: "Send kode" }));

    await expectSaid(`Vi har sendt en kode til ${ADDRESS}.`);
    expect(api.calls).toContain(`requestEmail ${ADDRESS} nb`);
  });
});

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
    expect(document.activeElement?.contains(screen.getByTestId("codes-error"))).toBe(true);
    expect(document.activeElement?.getAttribute("role")).toBe("alert");
  });
});

describe("changing the password", () => {
  it("keeps this device signed in, says that the others are not, and shows the devices anew", async () => {
    const { api, user } = await openSettings(["2026-12-14T09:00:00Z", "2026-12-02T09:00:00Z"]);
    expect(screen.getByTestId("settings-page").textContent).toContain("When you change your password, you are signed out on every other device.");

    await changePassword(user);

    await waitFor(() => expect(screen.getByTestId("password-status").textContent).toBe("The password is changed. You are signed out on every other device."));
    expect(document.activeElement).toBe(screen.getByTestId("password-said"));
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

/** The files the page hands over, in place of the browser's own download. */
function catchFiles() {
  const files: { name: string; blob: Blob }[] = [];
  let latest: Blob;
  URL.createObjectURL = vi.fn((blob: Blob) => ((latest = blob), "blob:file"));
  URL.revokeObjectURL = vi.fn();
  vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(function (this: HTMLAnchorElement) {
    files.push({ name: this.download, blob: latest });
  });
  return files;
}

describe("downloading the work", () => {
  afterEach(() => vi.restoreAllMocks());

  it("saves the service's file, named with the date only", async () => {
    const { api, user } = await openSettings();
    const files = catchFiles();

    await user.click(screen.getByRole("button", { name: "Download my work" }));

    await waitFor(() => expect(screen.getByTestId("download-status").textContent).toBe("The file with your work is ready."));
    expect(files.map((file) => file.name)).toEqual(["mathkx-2026-12-16.json"]);
    expect(files[0]!.blob.type).toContain("application/json");
    expect(await files[0]!.blob.text()).toBe((await api.getExport(ID)).text);
    expect(document.activeElement).toBe(screen.getByTestId("download"));
  });

  it("waits for work that is not saved yet, and gives no file without it", async () => {
    const { api, user } = await openSettings();
    const files = catchFiles();
    await user.click(screen.getByRole("link", { name: "MathKX" }));
    api.hold("sendWrites");
    await user.click(await screen.findByRole("link", { name: "Number bonds to ten" }));
    await waitFor(() => expect(api.calls.some((call) => call.startsWith("sendWrites"))).toBe(true));
    await user.click(screen.getByRole("link", { name: "My work" }));
    await user.click(await screen.findByTestId("record-settings"));

    await user.click(await screen.findByTestId("download"));
    expect(screen.getByTestId("download").textContent).toBe("Getting your work…");
    expect(api.calls).not.toContain("getExport");

    api.release("sendWrites");
    await waitFor(() => expect(files).toHaveLength(1));
    expect(JSON.parse(await files[0]!.blob.text()).lessonViews).toHaveLength(1);
  });

  it("says that some work would be missing when it cannot be saved", async () => {
    const { api, user } = await openSettings();
    const files = catchFiles();
    await user.click(screen.getByRole("link", { name: "MathKX" }));
    api.fail.add("sendWrites");
    await user.click(await screen.findByRole("link", { name: "Number bonds to ten" }));
    await waitFor(() => expect(api.calls.some((call) => call.startsWith("sendWrites"))).toBe(true));
    await user.click(screen.getByRole("link", { name: "My work" }));
    await user.click(await screen.findByTestId("record-settings"));

    await user.click(await screen.findByTestId("download"));

    expect((await screen.findByTestId("download-error", {}, { timeout: 7000 })).textContent).toBe("Some of your work is not saved yet, so it would be missing from the file. Try again in a moment.");
    expect(files).toEqual([]);

    // It does not keep the profile from being deleted.
    await user.click(screen.getByTestId("delete-open"));
    await user.type(screen.getByTestId("delete-password"), PASSWORD);
    await user.click(screen.getByTestId("delete-yes"));
    await waitFor(() => expect(api.deleting.size).toBe(1), { timeout: 7000 });
    await waitFor(() => expect(screen.getByTestId("deletion-status").textContent).toContain("In 7 days it is deleted."));
  }, 20_000);

  it("says so when the file could not be fetched, and can be tried again", async () => {
    const { api, user } = await openSettings();
    const files = catchFiles();
    api.fail.add("getExport");
    await user.click(screen.getByTestId("download"));
    expect((await screen.findByTestId("download-error")).textContent).toBe("Your work could not be downloaded just now. Try again.");
    expect(files).toEqual([]);

    api.fail.clear();
    await user.click(screen.getByTestId("download"));
    await waitFor(() => expect(files).toHaveLength(1));
    expect(screen.queryByTestId("download-error")).toBeNull();
  });

  it("never saves another learner's work, when another tab signed them in", async () => {
    const { api, user } = await openSettings();
    const files = catchFiles();
    api.signInAs(OTHER);

    await user.click(screen.getByTestId("download"));

    await waitFor(() => expect(window.location.pathname).toBe("/"));
    expect(files).toEqual([]);
  });
});

describe("deleting the profile", () => {
  const ask = async (user: ReturnType<typeof userEvent.setup>) => {
    await user.click(screen.getByRole("button", { name: "Delete my profile" }));
    return screen.getByTestId("delete-panel");
  };
  const confirmDeletion = async (user: ReturnType<typeof userEvent.setup>) => {
    const panel = within(screen.getByTestId("delete-panel"));
    await user.clear(panel.getByLabelText("Your password"));
    await user.type(panel.getByLabelText("Your password"), PASSWORD);
    await user.click(panel.getByRole("button", { name: "Delete the profile" }));
  };
  const signInAgain = async (user: ReturnType<typeof userEvent.setup>, learnerId = ID) => {
    await user.type(await screen.findByTestId("sign-in-id"), learnerId);
    await user.type(screen.getByTestId("sign-in-password"), PASSWORD);
    await user.click(screen.getByTestId("sign-in-submit"));
  };
  const status = () => screen.getByTestId("deletion-status").textContent;

  it("says first what happens, when, and how to cancel it, and can be left", async () => {
    const { api, user } = await openSettings();

    const panel = await ask(user);

    expect(document.activeElement).toBe(within(panel).getByTestId("delete-what"));
    expect(document.activeElement?.contains(within(panel).getByLabelText("Your password"))).toBe(false);
    expect(panel.getAttribute("aria-describedby")).toBeNull(); // it would be read again with a refused password (T098)
    expect(within(panel).getAllByRole("listitem").map((item) => item.textContent)).toEqual([
      "The profile is hidden at once, and you are signed out on every device.",
      `If you change your mind, sign in again within 7 days. Then nothing is deleted. You need your ID, ${ID}, and your password.`,
      "After 7 days, the profile and all your work are deleted.",
      "The backups that have the profile are gone within 7 more days.",
    ]);

    await user.click(within(panel).getByRole("button", { name: "Keep the profile" }));
    expect(screen.queryByTestId("delete-panel")).toBeNull();
    expect(document.activeElement).toBe(screen.getByRole("heading", { name: "Delete my profile" }));
    expect(api.calls).not.toContain("deleteProfile");
  });

  it("signs the learner out, says how to cancel it, and leaves nothing of the profile", async () => {
    const { api, user } = await openSettings();
    await ask(user);

    await confirmDeletion(user);

    await waitFor(() => expect(status()).toContain("In 7 days it is deleted. If you change your mind, sign in again before then."));
    expect(document.activeElement).toBe(screen.getByTestId("deletion-status"));
    expect(window.location.pathname).toBe("/");
    expect(screen.getByRole("link", { name: "Sign in" })).toBeTruthy();
    expect(api.deleting).toEqual(new Set([ID]));
    expect(document.body.innerHTML + everythingKept()).not.toMatch(new RegExp(`${ID}|${PASSWORD}|requested`));

    await user.click(screen.getByTestId("deletion-dismiss"));
    expect(status()).toBe("");
    expect(document.activeElement).toBe(screen.getByRole("heading", { level: 1 })); // the pressed button is gone
  });

  it("says nothing about it to another learner who signs in next", async () => {
    const { api, user } = await openSettings();
    await ask(user);
    await confirmDeletion(user);
    await user.click(await screen.findByRole("link", { name: "Sign in" }));

    await signInAgain(user, OTHER);

    await screen.findByRole("button", { name: "Sign out" });
    expect(status()).toBe("");
    expect(api.deleting).toEqual(new Set([ID]));
  });

  it("is cancelled by signing in again, which says so", async () => {
    const { api, user } = await openSettings();
    await ask(user);
    await confirmDeletion(user);
    await user.click(await screen.findByRole("link", { name: "Sign in" }));

    await signInAgain(user);

    await waitFor(() => expect(status()).toContain("That was cancelled when you signed in, so nothing is deleted."));
    expect(status()).toContain("change your password");
    expect(api.deleting.size).toBe(0);

    await user.click(screen.getByRole("button", { name: "Sign out" })); // and says nothing to the next learner
    await user.click(await screen.findByRole("link", { name: "Sign in" }));
    await signInAgain(user, OTHER);
    await screen.findByRole("button", { name: "Sign out" });
    expect(status()).toBe("");
  });

  it("says at the field that the password is wrong, and keeps the learner signed in", async () => {
    const { api, user } = await openSettings();
    await ask(user);
    api.refuse.set("deleteProfile", [400, "no-match"]);

    await confirmDeletion(user);

    await waitFor(() => expect(screen.getByTestId("delete-password-alert").textContent).toBe("That is not your password."));
    expect(document.activeElement).toBe(screen.getByTestId("delete-password"));

    api.refuse.set("deleteProfile", [429, "too-many-tries"]);
    await confirmDeletion(user);
    expect((await screen.findByTestId("delete-error")).textContent).toBe("Too many tries. Wait a minute, then try again.");
    expect(screen.getByRole("button", { name: "Sign out" })).toBeTruthy();

    api.expire(); // refused both times, so this is an ordinary end of the session
    await confirmDeletion(user);
    expect((await screen.findByTestId("session-ended")).textContent).toContain("You were signed out.");
  });

  it("is not claimed, or denied, when the answer was lost and the session is over", async () => {
    const { api, user } = await openSettings();
    const remove = api.deleteProfile.bind(api);
    api.deleteProfile = async (...call) => {
      await remove(...call);
      throw new TypeError("no answer");
    };
    await ask(user);

    await confirmDeletion(user);

    expect((await screen.findByTestId("session-ended")).textContent).toContain("there was no answer about deleting the profile");
    await user.click(screen.getByTestId("session-ended-sign-in"));
    await signInAgain(user);

    await waitFor(() => expect(status()).toContain("nothing is deleted"));
    expect(window.location.pathname).toBe("/settings"); // where it can be asked for again
  });

  it("says that it is not done when there was no answer and the session is alive", async () => {
    const { api, user } = await openSettings();
    await ask(user);
    api.fail.add("deleteProfile");

    await confirmDeletion(user);

    expect((await screen.findByTestId("delete-error")).textContent).toBe("There was no answer. You are still signed in, so the profile is not being deleted. Try again.");
    api.fail.clear();
    await confirmDeletion(user);
    await waitFor(() => expect(status()).toContain("In 7 days it is deleted."));
  });

  it("does not guess when the service does not say whether the session is alive", async () => {
    const { api, user } = await openSettings();
    await ask(user);
    api.fail.add("deleteProfile").add("getSession");

    await confirmDeletion(user);

    await screen.findByTestId("cover-failed");
    api.fail.clear();
    api.expire(); // it was taken after all
    await user.click(screen.getByTestId("cover-failed-retry"));
    expect((await screen.findByTestId("session-ended")).textContent).toContain("there was no answer about deleting the profile");
  });

  it("is confirmed also when the tab was hidden and seen again before the answer came", async () => {
    const { api, user } = await openSettings();
    await ask(user);
    const remove = api.deleteProfile.bind(api);
    let answer = () => undefined as void;
    api.deleteProfile = async (...call) => {
      await remove(...call);
      await new Promise<void>((resolve) => (answer = resolve));
    };
    await confirmDeletion(user);
    await waitFor(() => expect(api.deleting.size).toBe(1));
    const visibility = vi.spyOn(document, "visibilityState", "get").mockReturnValue("hidden");
    document.dispatchEvent(new Event("visibilitychange"));
    visibility.mockReturnValue("visible");
    document.dispatchEvent(new Event("visibilitychange"));
    await screen.findByTestId("session-ended");

    answer();

    await waitFor(() => expect(status()).toContain("In 7 days it is deleted."));
    expect(screen.queryByTestId("session-ended")).toBeNull();
    visibility.mockRestore();
  });

  it("never deletes another learner's profile, when another tab signed them in", async () => {
    const { api, user } = await openSettings();
    await ask(user);
    api.signInAs(OTHER);

    await confirmDeletion(user);

    await waitFor(() => expect(window.location.pathname).toBe("/"));
    expect(api.deleting.size).toBe(0);
    expect(status()).toBe("");
  });
});

it("has nothing about an address where the service sends no email (research R8)", async () => {
  window.localStorage.setItem(LANGUAGE_KEY, "en");
  render(<App api={createFakeApi({ profiles: { learnerId: ID }, noEmail: true })} initialPath="/settings" />);
  await screen.findByTestId("devices-count");
  expect(screen.getByRole("heading", { level: 2, name: "Recovery codes" })).toBeTruthy();
  expect(screen.getByTestId("settings-page").textContent).not.toMatch(/email/i);
});
