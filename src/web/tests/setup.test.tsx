// "Create a profile" (specs/007 contracts/app.md "Setup"; US1, FR-001 to FR-005, FR-018, FR-028; T024, T079). What the
// service makes of each step is tested in the backend (SetupTests.cs).
import { act, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { StrictMode } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { App } from "../src/App";
import * as files from "../src/saveTextFile";
import { workOf } from "../src/state/guestWork";
import { DEVICE_KEY, LANGUAGE_KEY, STORAGE_KEY } from "../src/state/storage";
import type { PersistedState } from "../src/state/store";
import { createFakeApi, EMAIL_CODE, RECOVERY_CODES, type FakeOptions } from "./fakeApi";
import { beforeThisFeature, correct, delivery } from "./records";

const ID = "MKX-7K3P9QXD";
const NEW_ID = "MKX-22222222";
const PASSWORD = "plumtreeriver";
const ADDRESS = "kari@example.no";

beforeEach(() => {
  window.localStorage.setItem(LANGUAGE_KEY, "en");
  window.history.replaceState(null, "", "/");
});
afterEach(() => vi.restoreAllMocks());

type User = ReturnType<typeof userEvent.setup>;

async function open(options: FakeOptions = {}, prepare: (api: ReturnType<typeof createFakeApi>) => void = () => undefined) {
  const api = createFakeApi({ profiles: "guest", ...options });
  prepare(api);
  const view = render(<App api={api} initialPath="/profile/new" />);
  const user = userEvent.setup();
  await screen.findByTestId("setup-page");
  return { api, user, ...view };
}

async function choosePassword(user: User, password = PASSWORD, again = password) {
  await screen.findByTestId("setup-id");
  await user.clear(screen.getByLabelText("Password"));
  await user.type(screen.getByLabelText("Password"), password);
  await user.clear(screen.getByLabelText("The password once more"));
  await user.type(screen.getByLabelText("The password once more"), again);
  await user.click(screen.getByTestId("setup-next"));
}

async function toStep2(options: FakeOptions = {}) {
  const opened = await open(options);
  await choosePassword(opened.user);
  await screen.findByTestId("setup-step-2");
  return opened;
}

async function confirm(user: User) {
  const saved = screen.getByLabelText("I have saved my ID") as HTMLInputElement;
  if (!saved.checked) await user.click(saved);
  await user.click(screen.getByTestId("setup-confirm"));
}

async function toStep3(options: FakeOptions = {}) {
  const opened = await toStep2(options);
  await confirm(opened.user);
  await screen.findByTestId("setup-step-3");
  return opened;
}

const guest = () => ({ ...beforeThisFeature(), deliveries: [delivery({ id: "g1", events: [correct(8)] }), delivery({ id: "g2", events: [correct(8)] })] }) as PersistedState;
const keep = (value: PersistedState) => window.localStorage.setItem(STORAGE_KEY, JSON.stringify({ schema: 1, value }));
const kept = () => (JSON.parse(window.localStorage.getItem(STORAGE_KEY) ?? "null") as { value: PersistedState } | null)?.value ?? null;
const everythingKept = () => JSON.stringify(window.localStorage) + JSON.stringify(window.sessionStorage) + window.location.href;

const isBefore = (first: HTMLElement, second: HTMLElement) => (first.compareDocumentPosition(second) & Node.DOCUMENT_POSITION_FOLLOWING) !== 0;

describe("step 1, choosing a password", () => {
  it("is reached from the app bar, and shows the ID, what it is, and the rules before the field", async () => {
    render(<App api={createFakeApi({ profiles: "guest" })} initialPath="/" />);
    await userEvent.setup().click(await screen.findByRole("link", { name: "Create a profile" }));

    const id = await screen.findByTestId("setup-id");
    expect(id.textContent).toContain(ID);
    expect(id.textContent).toContain("The ID is not secret");
    const rules = screen.getByText(/at least 8 characters/);
    expect(screen.getByLabelText("Password").getAttribute("aria-describedby")?.split(" ")).toContain(rules.id); // read with the field
    expect(isBefore(id, rules)).toBe(true);
    expect(isBefore(rules, screen.getByLabelText("Password"))).toBe(true);
    expect(document.activeElement).toBe(screen.getByRole("heading", { level: 1, name: "Step 1 of 4 Choose a password" }));
    expect(screen.getByTestId("setup-privacy").getAttribute("href")).toBe("/privacy");
    expect(window.location.href).not.toContain(ID);
  });

  it("asks for one ID only, also when React runs effects twice", async () => {
    const api = createFakeApi({ profiles: "guest" });
    render(
      <StrictMode>
        <App api={api} initialPath="/profile/new" />
      </StrictMode>,
    );
    await screen.findByTestId("setup-id");
    expect(api.calls.filter((call) => call === "startSetup")).toHaveLength(1);
  });

  it("says nothing about work when there is none, and how much when there is", async () => {
    const { unmount } = await open();
    expect(screen.queryByTestId("setup-work")).toBeNull();
    unmount();

    keep(guest());
    await open();
    expect(screen.getByTestId("setup-work").textContent).toBe("This browser has 2 questions. It will be added to the new profile, marked as guest work.");
  });

  it.each([
    ["too-short", "The password must have at least 8 characters."],
    ["too-common", "That password is too common. Choose another one."],
  ] as const)("shows a password refused as %s at its field, which takes the focus", async (passwordRefused, text) => {
    const { user } = await open({ passwordRefused });
    await choosePassword(user);

    await waitFor(() => expect(screen.getByTestId("setup-password-alert").textContent).toBe(text));
    expect(document.activeElement).toBe(screen.getByLabelText("Password"));
    expect(screen.queryByTestId("setup-step-2")).toBeNull();
  });

  it("stops a slip in the password before it is sent, and says it again the second time", async () => {
    const { api, user } = await open();
    await choosePassword(user, PASSWORD, "plumtreerivet");

    await waitFor(() => expect(screen.getByTestId("setup-password-again-alert").textContent).toBe("The two passwords are not the same."));
    expect(document.activeElement).toBe(screen.getByLabelText("The password once more"));
    await user.click(screen.getByTestId("setup-next"));
    await waitFor(() => expect(document.activeElement).toBe(screen.getByLabelText("The password once more")));
    expect(api.calls.some((call) => call.startsWith("setPassword"))).toBe(false);
  });

  it("shows what is typed when asked to", async () => {
    const { user } = await open();
    const type = () => [screen.getByLabelText("Password"), screen.getByLabelText("The password once more")].map((field) => (field as HTMLInputElement).type);
    await screen.findByTestId("setup-id");
    expect(type()).toEqual(["password", "password"]);
    await user.click(screen.getByLabelText("Show the password"));
    expect(type()).toEqual(["text", "text"]);
  });

  it("replaces an ID that was taken, says so, and goes on with the new one", async () => {
    const { api, user } = await open({ idTaken: NEW_ID });
    await choosePassword(user);

    expect((await screen.findByTestId("setup-new-id")).textContent).toBe("That ID was taken in the meantime, so you have a new one.");
    expect(screen.getByTestId("setup-new-id").closest("[role=alert]")).not.toBeNull();
    expect(screen.getByTestId("setup-id").textContent).toContain(NEW_ID);
    expect((screen.getByLabelText("Password") as HTMLInputElement).value).toBe(PASSWORD);

    await user.click(screen.getByTestId("setup-next"));
    await screen.findByTestId("setup-step-2");
    expect(api.calls).toContain("setPassword offer-2");
    expect(screen.getByTestId("setup-id").textContent).toContain(NEW_ID);
  });

  it("gets a new ID when the page was open for longer than the first one lasts", async () => {
    const { api, user } = await open({}, (fake) => fake.refuse.set("setPassword", [404, "setup-expired"]));
    await choosePassword(user);

    expect((await screen.findByTestId("setup-new-id")).textContent).toContain("you have a new ID");
    expect(api.calls.filter((call) => call === "startSetup")).toHaveLength(2);
    await user.click(screen.getByTestId("setup-next"));
    await screen.findByTestId("setup-step-2");
  });

  it("says why there is no ID, and asks again", async () => {
    const { user } = await open({}, (fake) => fake.refuse.set("startSetup", [429, "too-many-tries"]));
    expect((await screen.findByTestId("setup-not-offered")).textContent).toContain("in the last hour");
    expect(screen.queryByTestId("setup-password")).toBeNull();

    await user.click(screen.getByTestId("setup-ask-again"));
    expect((await screen.findByTestId("setup-id")).textContent).toContain(ID);
    expect(screen.queryByTestId("setup-not-offered")).toBeNull();
    expect(document.activeElement).toBe(screen.getByTestId("setup-step-1")); // the pressed button is gone
  });

  it("keeps what is typed when the service does not answer", async () => {
    const { api, user } = await open();
    api.fail.add("setPassword");
    await choosePassword(user);

    expect((await screen.findByTestId("setup-error")).textContent).toBe("MathKX could not be reached. Try again.");
    expect((screen.getByLabelText("Password") as HTMLInputElement).value).toBe(PASSWORD);
  });
});

describe("step 2, keeping the sign-in details", () => {
  it("offers the ID reminder and the recovery codes as two files, neither with what the other is for", async () => {
    const save = vi.spyOn(files, "saveTextFile").mockImplementation(() => undefined);
    const { user } = await toStep2();
    expect(document.activeElement).toBe(screen.getByTestId("setup-step-2"));

    await user.click(screen.getByRole("button", { name: "Download the ID reminder" }));
    await user.click(screen.getByRole("button", { name: "Download the codes" }));

    const [reminder, codes] = save.mock.calls;
    expect(reminder![0]).toBe("mathkx-id.txt");
    expect(reminder![1]).toContain(ID);
    expect(reminder![1]).toContain(`${window.location.origin}/sign-in`);
    expect(reminder![1]).not.toContain(PASSWORD);
    for (const code of RECOVERY_CODES) expect(reminder![1]).not.toContain(code);
    expect(codes![0]).toBe("mathkx-recovery-codes.txt");
    for (const code of RECOVERY_CODES) expect(codes![1]).toContain(code);
    expect(codes![1]).toContain("Anyone who has the ID and one code can take over the profile.");
    expect(codes![1]).not.toContain(ID);
    expect(screen.getAllByTestId("recovery-code").map((code) => code.textContent)).toEqual(RECOVERY_CODES);
  });

  it("copies the ID, and says when it cannot", async () => {
    const { user } = await toStep2();
    const write = vi.spyOn(navigator.clipboard, "writeText");

    await user.click(screen.getByRole("button", { name: "Copy the ID" }));
    await waitFor(() => expect(screen.getByTestId("setup-copied").textContent).toBe("The ID is copied."));
    expect(write).toHaveBeenCalledWith(ID);

    write.mockRejectedValue(new Error("refused"));
    await user.click(screen.getByRole("button", { name: "Copy the ID" }));
    await waitFor(() => expect(screen.getByTestId("setup-copied").textContent).toBe("The ID could not be copied. Write it down instead."));
  });

  it("says what cannot be recovered, and what an unused profile comes to", async () => {
    await toStep2();
    expect(screen.getByTestId("setup-honest").textContent).toMatch(/cannot be recovered if you lose the ID, or if you lose both the password and the codes/);
    expect(screen.getByTestId("setup-page").textContent).toContain("If nobody signs in for 3 years, the profile is deleted.");
  });

  it("goes no further before the learner says that the ID is saved", async () => {
    const { api, user } = await toStep2();
    await user.click(screen.getByTestId("setup-confirm"));

    const saved = screen.getByLabelText("I have saved my ID");
    expect(document.activeElement).toBe(saved);
    expect(screen.getByTestId("setup-page").textContent).toContain("Save the ID first, then check this box.");
    expect(api.calls.some((call) => call.startsWith("confirmSetup"))).toBe(false);
  });

  it("keeps the learner signed in only when asked, and remembers the choice", async () => {
    const { api, user } = await toStep2();
    const box = screen.getByLabelText("Keep me signed in on this device") as HTMLInputElement;
    expect(box.checked).toBe(false);
    await user.click(box);
    await confirm(user);
    await screen.findByTestId("setup-step-3");

    expect(api.calls).toContain("confirmSetup setup-token true");
    expect(JSON.parse(window.localStorage.getItem(DEVICE_KEY) ?? "null")).toEqual({ keepSignedIn: true });
  });

  it("does not take another choice while the profile is being made", async () => {
    const { api, user } = await toStep2();
    await user.click(screen.getByLabelText("Keep me signed in on this device"));
    api.hold("confirmSetup");
    await confirm(user);
    const box = screen.getByLabelText("Keep me signed in on this device") as HTMLInputElement;
    await user.click(box);
    expect([box.disabled, box.checked]).toEqual([true, true]);

    await act(async () => api.release("confirmSetup"));
    await screen.findByTestId("setup-step-3");
  });

  it("starts with the device's last choice", async () => {
    window.localStorage.setItem(DEVICE_KEY, JSON.stringify({ keepSignedIn: true }));
    await toStep2();
    expect((screen.getByLabelText("Keep me signed in on this device") as HTMLInputElement).checked).toBe(true);
  });

  it("starts again when the setup waited too long", async () => {
    const { api, user } = await toStep2();
    api.refuse.set("confirmSetup", [404, "setup-expired"]);
    await confirm(user);

    expect((await screen.findByTestId("setup-expired")).textContent).toBe("This setup has expired. Start again.");
    expect(document.activeElement).toBe(screen.getByTestId("setup-step-1"));
    expect(screen.queryByTestId("recovery-codes")).toBeNull();
    await screen.findByTestId("setup-id");
  });

  it("does not claim that the profile is made when an answer was lost, and leads to sign-in or a new start", async () => {
    const { api, user } = await toStep2();
    api.fail.add("confirmSetup");
    await confirm(user);
    expect((await screen.findByTestId("setup-error")).textContent).toBe("There was no answer. Try again.");

    api.fail.delete("confirmSetup");
    api.refuse.set("confirmSetup", [404, "setup-expired"]);
    await user.click(screen.getByTestId("setup-confirm"));

    await waitFor(() => expect(screen.getByTestId("setup-error").textContent).toContain("We don't know whether the profile was made."));
    expect(screen.getByTestId("setup-id").textContent).toContain(ID); // it is needed to sign in
    expect(screen.queryByTestId("setup-confirm")).toBeNull();
    expect(screen.getByTestId("setup-sign-in").getAttribute("href")).toBe("/sign-in");
    await user.click(screen.getByRole("button", { name: "Start again" }));
    expect(document.activeElement).toBe(await screen.findByTestId("setup-step-1"));
    await choosePassword(user);
    await screen.findByTestId("setup-step-2");
    await confirm(user);
    await screen.findByTestId("setup-step-3");
  });

  it("goes on when the answer was lost and the browser is signed in to the new profile", async () => {
    const { api, user } = await toStep2();
    api.fail.add("confirmSetup");
    api.signInAs(ID);
    await confirm(user);
    await screen.findByTestId("setup-step-3");
  });
});

describe("the work in the browser", () => {
  it("is sent with the confirmation, and is gone from the browser afterwards, also after signing out", async () => {
    keep(guest());
    const { api, user } = await toStep3();

    expect(api.calls).toContain("confirmSetup setup-token false with work");
    expect(api.record.deliveries.map((d) => d.id)).toEqual(["g1", "g2"]);
    expect(workOf(kept())).toBeNull();
    expect(screen.queryByTestId("import-prompt")).toBeNull();

    await user.click(screen.getByTestId("email-without"));
    await user.click(await screen.findByTestId("setup-record"));
    expect(await screen.findAllByTestId("record-item")).toHaveLength(2);
    await user.click(screen.getByTestId("sign-out"));
    await screen.findByRole("link", { name: "Create a profile" });
    expect(workOf(kept())).toBeNull();
  });

  it("does not come back if the language changes while the new profile is loaded", async () => {
    keep(guest());
    const { api, user } = await toStep2();
    api.hold("getRecord");
    await confirm(user);
    await waitFor(() => expect(workOf(kept())).toBeNull());
    await user.click(screen.getByTestId("lang-nb"));
    expect(workOf(kept())).toBeNull();

    await act(async () => api.release("getRecord"));
    await screen.findByTestId("setup-step-3");
    expect(screen.queryByTestId("import-prompt")).toBeNull();
  });

  it("stays in the browser while no profile has it", async () => {
    keep(guest());
    const { unmount } = await toStep2();
    unmount();
    expect(kept()?.deliveries).toHaveLength(2);
  });

  it.each([
    [413, "import-too-large"],
    [422, "invalid-write"],
  ])("can be left behind when the service refuses it (%i)", async (status, code) => {
    keep(guest());
    const { api, user } = await toStep2();
    api.refuse.set("confirmSetup", [status, code]);
    await confirm(user);

    expect((await screen.findByTestId("setup-error")).textContent).toContain("could not be added to the profile");
    await user.click(screen.getByRole("button", { name: "Continue without the work" }));

    await screen.findByTestId("setup-step-3");
    expect(api.calls).toContain("confirmSetup setup-token false");
    expect(kept()?.deliveries).toHaveLength(2);
    expect(screen.queryByTestId("import-prompt")).toBeNull(); // the learner has just answered that
  });

  it("is asked about when another tab added to it meanwhile, and setup then goes on", async () => {
    keep(guest());
    const { api, user } = await toStep2();
    api.hold("confirmSetup");
    await confirm(user);
    keep({ ...guest(), deliveries: [...guest().deliveries, delivery({ id: "g3", events: [correct(8)] })] });
    await act(async () => api.release("confirmSetup"));

    await user.click(await screen.findByTestId("import-add"));
    await screen.findByTestId("setup-step-3");
    expect(api.record.deliveries.map((d) => d.id)).toContain("g3");
  });

  it("is not asked about again when the record must be loaded twice", async () => {
    keep(guest());
    const { api, user } = await toStep2();
    api.refuse.set("confirmSetup", [422, "invalid-write"]);
    await confirm(user);
    api.fail.add("getRecord");
    await user.click(await screen.findByRole("button", { name: "Continue without the work" }));
    for (const still of [true, false]) {
      const again = await screen.findByRole("button", { name: "Try again" });
      if (!still) api.fail.delete("getRecord");
      await user.click(again);
    }

    await screen.findByTestId("setup-step-3");
    expect(screen.queryByTestId("import-prompt")).toBeNull();
    expect(kept()?.deliveries).toHaveLength(2);
  });

  it("is sent from the screen when the browser is too full to hold the newest of it", async () => {
    keep(guest());
    const { api, user } = await open();
    const older = window.localStorage.getItem(STORAGE_KEY)!;
    vi.spyOn(Storage.prototype, "setItem").mockImplementation(() => {
      throw new Error("QuotaExceededError");
    });
    await user.click(screen.getByRole("link", { name: "Lessons" }));
    await user.click((await within(await screen.findByTestId("lesson-list")).findAllByRole("link"))[0]!); // a lesson view more
    await screen.findByTestId("lesson-content");
    expect(window.localStorage.getItem(STORAGE_KEY)).toBe(older);
    await user.click(screen.getByRole("link", { name: "Create a profile" }));
    expect((await screen.findByTestId("setup-work")).textContent).toContain("1 lesson");
    await choosePassword(user);
    await screen.findByTestId("setup-step-2");
    await confirm(user);

    await screen.findByTestId("setup-step-3");
    expect(api.record.lessonViews).toHaveLength(1);
    expect(api.record.deliveries).toHaveLength(2);
  });

  it("is sent again when the answer was lost, so what could not be added is still said", async () => {
    keep(guest());
    const { api, user } = await toStep2();
    api.fail.add("confirmSetup");
    api.signInAs(ID);
    api.record.leaveOut = 1;
    await confirm(user);

    await screen.findByTestId("setup-step-3");
    expect((await screen.findByTestId("left-out-status")).textContent).toContain("1 thing from this browser could not be added");
    expect(workOf(kept())).toBeNull();
  });

  it("stays, and is asked about, when nobody can say what became of it", async () => {
    keep(guest());
    const { api, user } = await toStep2();
    api.fail.add("confirmSetup").add("importGuest");
    api.signInAs(ID);
    await confirm(user);

    await screen.findByTestId("import-prompt");
    expect(kept()?.deliveries).toHaveLength(2);
    api.fail.clear();
    await user.click(screen.getByTestId("import-add"));
    await screen.findByTestId("setup-step-3");
    expect(workOf(kept())).toBeNull();
  });

  it("says how much of it could not be added", async () => {
    keep(guest());
    const { api, user } = await toStep2();
    api.record.leaveOut = 1;
    await confirm(user);
    await screen.findByTestId("setup-step-3");
    expect((await screen.findByTestId("left-out-status")).textContent).toContain("1 thing from this browser could not be added to the profile.");
  });
});

describe("step 3, the optional address", () => {
  async function sendTo(user: User, address: string) {
    const field = screen.getByLabelText("Email address");
    await user.clear(field);
    await user.type(field, address);
    await user.click(screen.getByRole("button", { name: "Send code" }));
  }
  async function typeCode(user: User, code: string) {
    await user.clear(await screen.findByLabelText("Code from the email"));
    await user.type(screen.getByLabelText("Code from the email"), code);
    await user.click(screen.getByRole("button", { name: "Confirm" }));
  }
  const without = () => screen.getByRole("button", { name: "Continue without email" });

  it("confirms an address with its code, and says so when done", async () => {
    const { user } = await toStep3();
    expect(document.activeElement).toBe(screen.getByTestId("setup-step-3"));
    await sendTo(user, ADDRESS);
    await typeCode(user, EMAIL_CODE);

    expect(document.activeElement).toBe(await screen.findByTestId("setup-step-4"));
    expect(screen.getByTestId("setup-email").textContent).toBe(`Your recovery address is ${ADDRESS}.`);
    expect(everythingKept()).not.toContain(ADDRESS);
  });

  it("sends a new code, and takes a corrected address on the code screen", async () => {
    const { api, user } = await toStep3();
    await sendTo(user, "kari@example.n");
    await user.click(await screen.findByRole("button", { name: "Send a new code" }));
    await waitFor(() => expect(screen.getByTestId("email-said").textContent).toContain("new code"));

    await user.click(screen.getByRole("button", { name: "Change the address" }));
    expect(without()).toBeTruthy();
    await sendTo(user, ADDRESS);
    await waitFor(() => expect(api.email.pending).toBe(ADDRESS));
    await typeCode(user, EMAIL_CODE);
    await screen.findByTestId("setup-step-4");
    expect(api.email.verified).toBe(ADDRESS);
  });

  it("takes three wrong codes, then asks for a new one", async () => {
    const { api, user } = await toStep3();
    await sendTo(user, ADDRESS);
    for (let i = 0; i < 2; i++) {
      await typeCode(user, "000000");
      await waitFor(() => expect(screen.getByTestId("email-code-alert").textContent).toBe("That code is not right."));
    }
    await typeCode(user, "000000");
    await waitFor(() => expect(screen.getByTestId("email-code-alert").textContent).toBe("That code no longer works. Send a new one."));
    expect(api.email.verified).toBeUndefined();
    expect(screen.queryByTestId("setup-step-4")).toBeNull();

    await user.click(screen.getByRole("button", { name: "Send a new code" }));
    await screen.findByTestId("email-said");
    await typeCode(user, EMAIL_CODE);
    await screen.findByTestId("setup-step-4");
  });

  // One test for each: setup is gone through every time, and three times in one test came close to its time limit.
  it.each(["at once", "on the code screen", "while the address is changed"] as const)("can be left without an address %s", async (stage) => {
    const { api, user } = await toStep3();
    if (stage !== "at once") {
      await sendTo(user, ADDRESS);
      await screen.findByTestId("email-pending");
    }
    if (stage === "while the address is changed") await user.click(screen.getByRole("button", { name: "Change the address" }));
    await user.click(without());

    await screen.findByTestId("setup-step-4");
    expect(screen.getByTestId("setup-email").textContent).toContain("You have not added an email address.");
    expect(api.email).toEqual({}); // none is left waiting
  });

  it("leaves no address waiting when it cannot be read whether one is, and stays until that is so", async () => {
    const { api, user } = await toStep3();
    api.fail.add("getSettings").add("cancelPendingEmail");
    await sendTo(user, ADDRESS);
    await screen.findByTestId("email-failed");
    await user.click(without());
    await screen.findByTestId("email-error");
    expect(screen.queryByTestId("setup-step-4")).toBeNull();

    api.fail.delete("cancelPendingEmail");
    await user.click(without());
    await screen.findByTestId("setup-step-4");
    expect(api.email).toEqual({});
  });

  it("is where setup goes on when the record could not be loaded at first", async () => {
    const { api, user } = await toStep2();
    api.fail.add("getRecord");
    await confirm(user);
    await user.click(await screen.findByRole("button", { name: "Try again" }).then((button) => (api.fail.delete("getRecord"), button)));

    await screen.findByTestId("setup-step-3");
    expect(await screen.findByLabelText("Email address")).toBeTruthy();
    expect(api.calls.filter((call) => call === "startSetup")).toHaveLength(1);
  });
});

describe("done", () => {
  it("is signed in, and leads to practice and to the work", async () => {
    const { user } = await toStep3();
    await user.click(screen.getByTestId("email-without"));
    const page = within(await screen.findByTestId("setup-page"));

    expect(page.getByRole("link", { name: "Practise" })).toBeTruthy();
    expect(within(screen.getByTestId("account-bar")).getByText("Signed in")).toBeTruthy();
    await user.click(page.getByRole("link", { name: "Go to My work" }));
    await screen.findByText(`Signed in as ${ID}`);

    // Setup is over: its address is not a signed-in learner's.
    act(() => {
      window.history.replaceState(null, "", "/profile/new");
      window.dispatchEvent(new PopStateEvent("popstate"));
    });
    await screen.findByTestId("lesson-list");
    expect(screen.queryByTestId("setup-page")).toBeNull();
  });

  it("is never shown to a learner who was signed in already, or where there are no profiles", async () => {
    for (const profiles of [{ learnerId: ID }, "unavailable"] as const) {
      const api = createFakeApi({ profiles });
      const { unmount } = render(<App api={api} initialPath="/profile/new" />);
      await screen.findByTestId("lesson-list");
      expect(screen.queryByTestId("setup-page")).toBeNull();
      expect(api.calls).not.toContain("startSetup");
      unmount();
    }
  });
});

describe("throughout setup", () => {
  it("keeps the step and what is typed when the language changes", async () => {
    const { api, user } = await open();
    await screen.findByTestId("setup-id");
    await user.type(screen.getByLabelText("Password"), PASSWORD);
    await user.click(screen.getByTestId("lang-nb"));

    expect(screen.getByRole("heading", { level: 1, name: "Steg 1 av 4 Velg et passord" })).toBeTruthy();
    expect((screen.getByLabelText("Passord") as HTMLInputElement).value).toBe(PASSWORD);
    expect(screen.getByTestId("setup-id").textContent).toContain(ID);

    await user.type(screen.getByLabelText("Passordet en gang til"), PASSWORD);
    await user.click(screen.getByTestId("setup-next"));
    await screen.findByTestId("setup-step-2");
    await user.click(screen.getByTestId("lang-en"));
    expect(screen.getByRole("heading", { level: 1, name: "Step 2 of 4 Keep your sign-in details" })).toBeTruthy();
    expect(screen.getAllByTestId("recovery-code")).toHaveLength(10);

    await confirm(user);
    await screen.findByTestId("setup-step-3");
    await user.type(screen.getByLabelText("Email address"), ADDRESS);
    await user.click(screen.getByTestId("lang-nb"));
    expect((screen.getByLabelText("E-postadresse") as HTMLInputElement).value).toBe(ADDRESS);
    expect(api.calls.filter((call) => call === "startSetup")).toHaveLength(1);
  });

  it("leaves nothing in the browser's storage or the address", async () => {
    const { user } = await toStep2();
    const secrets = [ID, PASSWORD, ...RECOVERY_CODES, "setup-token", "offer-1"];
    for (const secret of secrets) expect(everythingKept()).not.toContain(secret);
    await confirm(user);
    await screen.findByTestId("setup-step-3");
    for (const secret of secrets) expect(everythingKept()).not.toContain(secret);
    for (const secret of [PASSWORD, ...RECOVERY_CODES]) expect(document.body.innerHTML).not.toContain(secret);
  });

  it("never points to support, in either language", async () => {
    const { user } = await toStep2();
    for (const language of ["lang-nb", "lang-en"]) {
      await user.click(screen.getByTestId(language));
      expect(screen.getByTestId("setup-page").textContent).not.toMatch(/support|contact|kontakt|hjelp deg/i);
    }
  });
});

describe("setup where the service sends no email (research R8)", () => {
  it("has three steps, and none of them mentions an address that could be added", async () => {
    const { api, user } = await open({ noEmail: true });
    expect(screen.getByRole("heading", { level: 1, name: "Step 1 of 3 Choose a password" })).toBeTruthy();
    await choosePassword(user);

    await screen.findByTestId("setup-step-2");
    expect(screen.getByTestId("setup-honest").textContent).toBe("The profile cannot be recovered if you lose the ID, or if you lose both the password and the codes. Keep them safe.");
    expect(screen.getByTestId("setup-page").textContent).not.toMatch(/email/i);
    await confirm(user);

    const done = await screen.findByRole("heading", { level: 1, name: "Step 3 of 3 Your profile is ready" });
    expect(document.activeElement).toBe(done);
    expect(screen.getByTestId("setup-page").textContent).not.toMatch(/email/i);
    expect(api.calls.filter((call) => /email|settings/i.test(call))).toEqual([]);
  });
});
