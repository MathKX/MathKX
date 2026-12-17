// Sign-in, the account bar, and the modes (specs/007 contracts/app.md "Modes", "Routes", and "Signed in"; US2;
// T025).
import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { App } from "../src/App";
import { DEVICE_KEY, LANGUAGE_KEY, STORAGE_KEY } from "../src/state/storage";
import { createFakeApi } from "./fakeApi";
import { decideLater } from "./importPrompt";
import { beforeThisFeature, correct, delivery } from "./records";

const ID = "MKX-7K3P9QXD";

function english() {
  window.localStorage.setItem(LANGUAGE_KEY, "en");
}

async function openSignIn(api = createFakeApi({ profiles: "guest" })) {
  english();
  render(<App api={api} initialPath="/" />);
  const user = userEvent.setup();
  await user.click(await screen.findByRole("link", { name: "Sign in" }));
  await screen.findByRole("heading", { level: 1, name: "Sign in" });
  return { api, user };
}

async function fillIn(user: ReturnType<typeof userEvent.setup>, learnerId: string, password: string) {
  await user.clear(screen.getByLabelText("Your ID"));
  await user.type(screen.getByLabelText("Your ID"), learnerId);
  await user.clear(screen.getByLabelText("Password"));
  await user.type(screen.getByLabelText("Password"), password);
  await user.click(screen.getByRole("button", { name: "Sign in" }));
}

describe("sign-in", () => {
  it("signs a guest in from the app bar, and the bar names the learner on their own pages only", async () => {
    const { api, user } = await openSignIn();
    expect(window.location.pathname).toBe("/sign-in");

    await fillIn(user, ID, "plumtreeriver");

    const bar = await screen.findByTestId("account-bar");
    await within(bar).findByText("Signed in");
    // The lessons' address can be shared, so the page does not show the ID (contracts/app.md "Signed in").
    expect(document.body.textContent).not.toContain(ID);
    expect(within(bar).getByRole("button", { name: "Sign out" })).toBeTruthy();
    expect(within(bar).queryByRole("link", { name: "Sign in" })).toBeNull();
    expect(api.calls).toContain(`signIn ${ID} false`);
    expect(window.location.pathname).toBe("/");
    expect(window.location.href).not.toContain(ID);

    await user.click(screen.getByText("My work"));
    await within(bar).findByText(`Signed in as ${ID}`);
  });

  it("says the same for a wrong ID and a wrong password", async () => {
    const { user } = await openSignIn(createFakeApi({ profiles: "guest", signInFails: "no-match" }));

    await fillIn(user, "MKX-22222222", "plumtreeriver");
    const first = await screen.findByTestId("sign-in-error");
    expect(first.textContent).toBe("That ID and password don't match.");
    // The button that was pressed had lost the focus while it was disabled.
    expect(document.activeElement).toBe(first.closest("[role=alert]"));

    await fillIn(user, ID, "not the password");
    await waitFor(() => expect(document.activeElement).toBe(screen.getByTestId("sign-in-error").closest("[role=alert]")));
    await waitFor(() => expect(screen.getByTestId("sign-in-error").textContent).toBe("That ID and password don't match."));
    expect(screen.queryByTestId("account-bar")?.textContent).not.toContain("Signed in");
  });

  it("says when there have been too many tries", async () => {
    const { user } = await openSignIn(createFakeApi({ profiles: "guest", signInFails: "too-many-tries" }));

    await fillIn(user, ID, "plumtreeriver");

    expect((await screen.findByTestId("sign-in-error")).textContent).toBe("Too many tries. Wait a minute, then try again.");
  });

  it("keeps the password typed and the error shown across a language switch", async () => {
    const { user } = await openSignIn(createFakeApi({ profiles: "guest", signInFails: "no-match" }));
    await fillIn(user, ID, "plumtreeriver");
    await screen.findByTestId("sign-in-error");

    await user.click(screen.getByTestId("lang-nb"));

    expect((screen.getByLabelText("Passord") as HTMLInputElement).value).toBe("plumtreeriver");
    expect((screen.getByLabelText("Din ID") as HTMLInputElement).value).toBe(ID);
    expect(screen.getByTestId("sign-in-error").textContent).toBe("ID-en og passordet passer ikke sammen.");
  });

  it("leaves 'Keep me signed in' unchecked on a new device, and remembers the last choice", async () => {
    const { api, user } = await openSignIn();
    const keep = screen.getByLabelText("Keep me signed in on this device") as HTMLInputElement;
    expect(keep.checked).toBe(false);

    await user.click(keep);
    await fillIn(user, ID, "plumtreeriver");
    await screen.findByText("Signed in");

    expect(api.calls).toContain(`signIn ${ID} true`);
    expect(JSON.parse(window.localStorage.getItem(DEVICE_KEY) ?? "null")).toEqual({ keepSignedIn: true });
  });

  it("starts 'Keep me signed in' checked when the device says so", async () => {
    window.localStorage.setItem(DEVICE_KEY, JSON.stringify({ keepSignedIn: true }));
    await openSignIn();

    expect((screen.getByLabelText("Keep me signed in on this device") as HTMLInputElement).checked).toBe(true);
  });
});

describe("the modes", () => {
  it("shows no profile controls anywhere when profiles are unavailable", async () => {
    for (const language of ["en", "nb"]) {
      window.localStorage.setItem(LANGUAGE_KEY, language);
      const { unmount } = render(<App api={createFakeApi()} initialPath="/sign-in" />);
      await screen.findByTestId("lesson-list");
      expect(document.body.textContent).not.toMatch(/Sign in|Create a profile|Logg inn|Opprett en profil/);
      expect(screen.queryByTestId("account-bar")).toBeNull();
      unmount();
    }
  });

  it("starts a signed-in learner with an empty record in memory, leaves the guest record alone, and gives it back after signing out", async () => {
    const guestRecord = JSON.stringify({ schema: 1, value: { ...beforeThisFeature(), language: "en", deliveries: [delivery({ id: "guest-question", events: [correct(8)] })] } });
    window.localStorage.setItem(STORAGE_KEY, guestRecord);
    const api = createFakeApi({ profiles: { learnerId: ID } });
    render(<App api={api} initialPath="/record" />);
    const user = userEvent.setup();

    const bar = await screen.findByTestId("account-bar");
    await within(bar).findByText(`Signed in as ${ID}`);
    await decideLater(api, user);
    expect((await screen.findByTestId("record-empty")).textContent).toContain("No questions yet.");
    expect(screen.queryAllByTestId("record-item")).toHaveLength(0);
    // The guest record keeps its work; nothing of the signed-in learner's goes there.
    const stored = JSON.parse(window.localStorage.getItem(STORAGE_KEY) ?? "null") as { value: { deliveries: unknown[] } };
    expect(stored.value.deliveries).toEqual(JSON.parse(guestRecord).value.deliveries);
    for (const key of Object.keys(window.localStorage)) expect(window.localStorage.getItem(key)).not.toContain(ID);

    await user.click(within(bar).getByRole("button", { name: "Sign out" }));

    await within(bar).findByRole("link", { name: "Sign in" });
    expect(api.calls).toContain("signOut");
    expect(window.location.pathname).toBe("/");
    expect(document.body.textContent).not.toContain(ID);
    await user.click(screen.getByText("My work"));
    expect((await screen.findAllByTestId("record-item")).length).toBe(1);
  });

  it("shows and saves no record until the session has answered, then starts a signed-in learner's practice", async () => {
    english();
    const guestRecord = JSON.stringify({ schema: 1, value: { ...beforeThisFeature(), deliveries: [delivery({ id: "guest-question", events: [correct(8)] })] } });
    window.localStorage.setItem(STORAGE_KEY, guestRecord);
    const api = createFakeApi({ profiles: { learnerId: ID } });
    api.hold("getSession");
    render(<App api={api} initialPath="/practice/numbers.addition-within-20" />);

    await waitFor(() => expect(api.calls).toContain("getSession"));
    expect(screen.queryByTestId("answer")).toBeNull();
    expect(api.calls).toEqual(["getSession"]);

    api.release("getSession");
    await decideLater(api, userEvent.setup());
    await screen.findByTestId("answer");
    expect(window.localStorage.getItem(STORAGE_KEY)).toBe(guestRecord);
    expect(screen.queryByTestId("storage-note")).toBeNull();
  });

  it("offers a signed-in learner no clearing and no 'this browser' note, which are the guest record's", async () => {
    english();
    render(<App api={createFakeApi({ profiles: { learnerId: ID } })} initialPath="/record" />);

    await screen.findByTestId("record-empty");
    expect(screen.queryByTestId("clear")).toBeNull();
    expect(screen.queryByTestId("storage-note")).toBeNull();
  });
});

describe("a sign-out the service does not confirm", () => {
  async function signOutWhileUnreachable() {
    english();
    const api = createFakeApi({ profiles: { learnerId: ID } });
    render(<App api={api} initialPath="/record" />);
    const user = userEvent.setup();
    await screen.findByTestId("record-empty");
    api.fail.add("signOut");
    api.fail.add("getSession");
    await user.click(screen.getByRole("button", { name: "Sign out" }));
    const alert = await screen.findByTestId("sign-out-failed");
    return { api, user, alert };
  }

  it("says so, hides the record, and signs out when tried again", async () => {
    const { api, user, alert } = await signOutWhileUnreachable();
    expect(alert.textContent).toContain("You are still signed in");
    expect(document.activeElement).toBe(alert); // the page with the pressed button is gone
    expect(screen.queryByTestId("record-page")).toBeNull();
    expect(screen.queryByRole("link", { name: "Sign in" })).toBeNull();

    api.fail.clear();
    await user.click(screen.getByRole("button", { name: "Try again" }));

    await screen.findByRole("link", { name: "Sign in" });
    expect(screen.queryByTestId("sign-out-failed")).toBeNull();
    expect(window.location.pathname).toBe("/");
  });

  it("is signed out when only the answer was lost", async () => {
    english();
    const api = createFakeApi({ profiles: { learnerId: ID } });
    const end = api.signOut;
    api.signOut = async (learnerId) => {
      await end(learnerId);
      throw new Error("the answer was lost");
    };
    render(<App api={api} initialPath="/record" />);
    await userEvent.setup().click(await screen.findByRole("button", { name: "Sign out" }));

    await screen.findByRole("link", { name: "Sign in" });
    expect(screen.queryByTestId("sign-out-failed")).toBeNull();
  });
});
