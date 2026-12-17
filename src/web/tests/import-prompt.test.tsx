// "Add it to the profile" or "Don't add it" (specs/007 US4, FR-028, SC-004; contracts/app.md "Guest work on sign-in"; T062).
// What the service makes of an import is tested in the backend (ImportTests.cs). Setup's part is in setup.test.tsx.
import { act, cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { App } from "../src/App";
import { ApiError } from "../src/api/types";
import { guestRecordOf, workOf } from "../src/state/guestWork";
import { LANGUAGE_KEY, STORAGE_KEY } from "../src/state/storage";
import type { PersistedState } from "../src/state/store";
import { createFakeApi } from "./fakeApi";
import { at, beforeThisFeature, checkRun, correct, delivery, ended } from "./records";

const ID = "MKX-7K3P9QXD";
const OTHER = "MKX-22222222";

/** Every tab of the browser, as `BroadcastChannel` connects them. */
class Channel {
  static open: Channel[] = [];
  onmessage: ((message: { data: unknown }) => void) | null = null;
  constructor(readonly name: string) {
    Channel.open.push(this);
  }
  postMessage(data: unknown) {
    for (const other of Channel.open) if (other !== this && other.name === this.name) act(() => other.onmessage?.({ data }));
  }
  close() {
    Channel.open = Channel.open.filter((c) => c !== this);
  }
}

beforeEach(() => {
  vi.stubGlobal("BroadcastChannel", Channel);
  window.localStorage.setItem(LANGUAGE_KEY, "en");
  window.history.replaceState(null, "", "/");
});

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
  Channel.open = [];
  seen("visible", false);
});

/** The tab is hidden, or seen again. */
function seen(state: "hidden" | "visible", tell = true) {
  Object.defineProperty(document, "visibilityState", { configurable: true, get: () => state });
  if (tell) act(() => void document.dispatchEvent(new Event("visibilitychange")));
}

const guest = (over: Partial<PersistedState> = {}) =>
  ({
    ...beforeThisFeature(),
    deliveries: [delivery({ id: "g1", events: [correct(8)] }), delivery({ id: "g2", events: [ended] })],
    checkRuns: [checkRun({ id: "run", positions: ["correct", "reached"] })],
    lessonViews: [
      { lessonId: "number-bonds-to-ten", language: "en", at: at(1) },
      { lessonId: "number-bonds-to-ten", language: "en", at: at(2) },
    ],
    ...over,
  }) as PersistedState;

const keep = (value: PersistedState) => window.localStorage.setItem(STORAGE_KEY, JSON.stringify({ schema: 1, value }));
const kept = () => (JSON.parse(window.localStorage.getItem(STORAGE_KEY) ?? "null") as { value: PersistedState } | null)?.value ?? null;

type Api = ReturnType<typeof createFakeApi>;

async function signIn(api: Api = createFakeApi({ profiles: "guest" })) {
  render(<App api={api} initialPath="/sign-in" />);
  const user = userEvent.setup();
  await user.type(await screen.findByTestId("sign-in-id"), ID);
  await user.type(screen.getByLabelText("Password"), "plumtreeriver");
  await user.click(screen.getByRole("button", { name: "Sign in" }));
  await screen.findByText("Signed in");
  return { api, user };
}

describe("signing in with guest work in the browser", () => {
  it("asks, says how much there is, and prefers neither answer", async () => {
    keep(guest());
    const { api, user } = await signIn();

    const prompt = await screen.findByRole("dialog", { name: "Do you want to add the work in this browser?" });
    expect(screen.getByTestId("import-work").textContent).toBe("This browser has 2 questions, 1 check, and 1 lesson, done without being signed in.");
    expect(document.activeElement).toBe(prompt);
    const [add, dont] = [screen.getByRole("button", { name: "Add it to the profile" }), screen.getByRole("button", { name: "Don't add it" })];
    expect(add.dataset.variant).toBe(dont.dataset.variant);
    expect(screen.queryByTestId("lesson-list")).toBeNull(); // no page before the answer

    await user.keyboard("{Escape}{Enter}");

    expect(screen.getByTestId("import-prompt")).toBeTruthy();
    expect(api.calls).not.toContain("importGuest");
    expect(kept()?.deliveries).toHaveLength(2);
  });

  it("does not ask without guest work", async () => {
    keep(guest({ deliveries: [], checkRuns: [], lessonViews: [] }));
    await signIn();

    await screen.findByTestId("lesson-list");
    expect(screen.queryByTestId("import-prompt")).toBeNull();
  });

  it("adds it, removes it from the browser only once the service has confirmed, and shows it as the profile's", async () => {
    keep(guest());
    const { api, user } = await signIn();
    api.hold("importGuest");

    await user.click(await screen.findByTestId("import-add"));

    await waitFor(() => expect(api.calls).toContain("importGuest"));
    expect(kept()?.deliveries).toHaveLength(2);
    expect((screen.getByTestId("import-discard") as HTMLButtonElement).disabled).toBe(true);
    api.release("importGuest");
    await screen.findByTestId("lesson-list");
    expect(kept()).toBeNull();
    expect(screen.getByTestId("left-out-status").textContent).toBe("");
    await user.click(screen.getByText("My work"));
    expect(await screen.findAllByTestId("record-item")).toHaveLength(2);
    expect(api.record.deliveries.map((d) => d.provenance)).toEqual(["guest-import", "guest-import"]);
    for (const item of screen.getAllByTestId("record-item")) expect(within(item).getByText("Guest work")).toBeTruthy();
  });

  it("says how many could not be added, until that is read", async () => {
    keep(guest());
    const api = createFakeApi({ profiles: "guest" });
    api.record.leaveOut = 1;
    const { user } = await signIn(api);

    await user.click(await screen.findByTestId("import-add"));

    expect((await screen.findByTestId("left-out-status")).textContent).toContain("1 thing from this browser could not be added to the profile.");
    await user.click(screen.getByTestId("left-out-dismiss"));
    expect(screen.getByTestId("left-out-status").textContent).toBe("");
    expect(document.activeElement).toBe(screen.getByRole("heading", { level: 1 })); // the pressed button is gone
  });

  it("removes it from the browser when the learner does not add it", async () => {
    keep(guest());
    const { api, user } = await signIn();

    await user.click(await screen.findByTestId("import-discard"));

    await screen.findByTestId("lesson-list");
    expect(kept()).toBeNull();
    expect(api.calls).not.toContain("importGuest");
    expect(api.record.deliveries).toEqual([]);
    await user.click(screen.getByRole("button", { name: "Sign out" }));
    await screen.findByRole("link", { name: "Sign in" });
    expect(kept()?.deliveries ?? []).toEqual([]);
  });

  it("keeps it, and says so, when the service cannot be reached, and tries again with the same write ID", async () => {
    keep(guest());
    const { api, user } = await signIn();
    const imports = vi.spyOn(api.record, "importGuest");
    const answer = api.importGuest;
    let lost = true;
    api.importGuest = async (...args) => {
      const result = await answer(...args);
      if (!lost) return result;
      lost = false;
      throw new ApiError(0, "unreachable", "The answer was lost.");
    };

    await user.click(await screen.findByTestId("import-add"));

    expect((await screen.findByTestId("import-failed")).textContent).toBe("The work could not be added just now. It is still in this browser. Try again.");
    expect(kept()?.deliveries).toHaveLength(2);
    await user.click(screen.getByTestId("import-add"));
    await screen.findByTestId("lesson-list");
    expect(kept()).toBeNull();
    expect(imports.mock.calls).toHaveLength(2);
    expect(imports.mock.calls[0]![0]).toBe(imports.mock.calls[1]![0]);
    expect(api.record.deliveries).toHaveLength(2);
  });

  it("keeps it, and says so, when there is too much, and asks again after a reload", async () => {
    keep(guest());
    const { api, user } = await signIn();
    api.importGuest = () => Promise.reject(new ApiError(413, "import-too-large", "Too large."));

    await user.click(await screen.findByTestId("import-add"));

    expect((await screen.findByTestId("import-failed")).textContent).toBe("There is too much work to add. It is still in this browser.");
    expect(screen.queryByTestId("import-add")).toBeNull(); // the same request fails again
    await user.click(screen.getByTestId("import-later"));
    await screen.findByTestId("lesson-list");
    expect(kept()?.deliveries).toHaveLength(2);

    cleanup();
    render(<App api={api} initialPath="/" />);
    await screen.findByTestId("import-prompt");
  });

  it("still has it when the session ends while it is added", async () => {
    keep(guest());
    const { api, user } = await signIn();
    await screen.findByTestId("import-prompt");
    api.expire();

    await user.click(screen.getByTestId("import-add"));

    await screen.findByTestId("session-ended");
    expect(screen.queryByTestId("import-prompt")).toBeNull();
    expect(kept()?.deliveries).toHaveLength(2);
  });

  it("says the record could not be loaded when only that fails after the import, and does not ask again", async () => {
    keep(guest());
    const api = createFakeApi({ profiles: "guest" });
    api.record.leaveOut = 1;
    const { user } = await signIn(api);
    await screen.findByTestId("import-prompt");
    api.fail.add("getRecord");

    await user.click(screen.getByTestId("import-add"));

    await screen.findByTestId("record-failed");
    api.fail.clear();
    await user.click(screen.getByTestId("record-failed-retry"));
    await screen.findByTestId("lesson-list");
    expect(screen.queryByTestId("import-prompt")).toBeNull();
    expect(screen.getByTestId("left-out-status").textContent).toContain("1 thing");
  });

  it("does not come back from a tab that was still a guest's", async () => {
    keep(guest());
    const api = createFakeApi({ profiles: "guest" });
    const other = render(<App api={api} initialPath="/record" />);
    await waitFor(() => expect(other.getAllByTestId("record-item")).toHaveLength(2));
    const mine = render(<App api={api} initialPath="/sign-in" />);
    const user = userEvent.setup();
    await user.type(await mine.findByTestId("sign-in-id"), ID);
    await user.type(mine.getByLabelText("Password"), "plumtreeriver");
    await user.click(mine.getByRole("button", { name: "Sign in" }));

    await user.click(await mine.findByTestId("import-discard"));

    await waitFor(() => expect(other.container.ownerDocument.querySelectorAll('[data-testid="lesson-list"]')).toHaveLength(2));
    await waitFor(() => expect(screen.getAllByText("Signed in")).toHaveLength(2)); // the other tab is the learner's too now
    expect(workOf(kept())).toBeNull();
    expect(screen.queryByTestId("import-prompt")).toBeNull();
  });
});

describe("the prompt and whose session it is", () => {
  const signedIn = () => createFakeApi({ profiles: { learnerId: ID } });

  it("is hidden with the rest of the page until the service has said who is signed in", async () => {
    keep(guest());
    const api = signedIn();
    render(<App api={api} initialPath="/" />);
    const prompt = await screen.findByTestId("import-prompt");
    expect(prompt.closest(".mkx-covered")).toBeNull();

    seen("hidden");
    api.fail.add("getSession");
    seen("visible");

    const retry = await screen.findByTestId("cover-failed");
    expect(screen.getByTestId("import-prompt").closest(".mkx-covered")).not.toBeNull();
    api.fail.clear();
    await userEvent.setup().click(within(retry).getByRole("button"));
    await waitFor(() => expect(screen.getByTestId("import-prompt").closest(".mkx-covered")).toBeNull());
  });

  it("goes when the tab is seen again and the work has been dealt with elsewhere", async () => {
    keep(guest());
    const api = signedIn();
    render(<App api={api} initialPath="/" />);
    await screen.findByTestId("import-prompt");

    seen("hidden");
    window.localStorage.removeItem(STORAGE_KEY);
    api.record.deliveries = [delivery({ id: "g1", events: [correct(8)] })];
    seen("visible");

    await screen.findByTestId("lesson-list");
    expect(screen.queryByTestId("import-prompt")).toBeNull();
    await userEvent.setup().click(screen.getByText("My work"));
    expect(await screen.findAllByTestId("record-item")).toHaveLength(1); // the record was read again
  });

  it("never shows another learner's record as this one's when the work is dealt with in another tab", async () => {
    keep(guest());
    const api = signedIn();
    const mine = render(<App api={api} initialPath="/record" />);
    const stale = render(<App api={api} initialPath="/record" />);
    await waitFor(() => expect(screen.getAllByTestId("import-prompt")).toHaveLength(2));
    api.signInAs(OTHER); // in a third tab
    api.record.deliveries = [delivery({ id: "theirs", events: [correct(8)] })];
    const before = api.calls.length;

    await userEvent.setup().click(within(mine.container).getByTestId("import-discard"));

    await waitFor(() => expect(api.calls.slice(before).filter((c) => /getSession|getRecord/.test(c))).toEqual(["getSession", "getRecord"]));
    await within(stale.container).findByTestId("lesson-list");
    await userEvent.setup().click(within(stale.container).getByText("My work"));
    await within(stale.container).findByText(`Signed in as ${OTHER}`);
    expect(stale.container.textContent).not.toContain(ID);
  });

  it("takes the work from a tab that could not reach the service at first, too", async () => {
    keep(guest());
    const api = signedIn();
    api.fail.add("getSession");
    const offline = render(<App api={api} initialPath="/record" />);
    await waitFor(() => expect(within(offline.container).getAllByTestId("record-item")).toHaveLength(2));
    api.fail.clear();
    const mine = render(<App api={api} initialPath="/" />);
    api.fail.add("getSession"); // and still cannot

    await userEvent.setup().click(await within(mine.container).findByTestId("import-discard"));
    await userEvent.setup().click(within(offline.container).getByRole("button", { name: "Norsk bokmål" }));

    expect(workOf(kept())).toBeNull();
    expect(within(offline.container).queryByTestId("record-item")).toBeNull();
  });
});

describe("guest work that is not as the app writes it", () => {
  it("does not keep the learner from their profile, and only what can be read is sent", async () => {
    keep(guest({ lessonViews: [null, 3] as never, checkRuns: "none" as never, ladder: undefined as never }));
    const { api, user } = await signIn();
    const imports = vi.spyOn(api.record, "importGuest");

    expect((await screen.findByTestId("import-work")).textContent).toBe("This browser has 2 questions, done without being signed in.");
    await user.click(screen.getByTestId("import-add"));

    await screen.findByTestId("lesson-list");
    expect(imports.mock.calls[0]![1]).toMatchObject({ lessonViews: [], checkRuns: [], ladder: { current: null, pending: null } });
  });
});

describe("what is sent", () => {
  it("is what the service reads, and no content, language, or picture", () => {
    const record = guestRecordOf(guest({ language: "nb", draft: "4" }));

    expect(Object.keys(record).sort()).toEqual(
      ["checkRuns", "currentDeliveryId", "deliveries", "draft", "explanationOpen", "explanationStep", "helpOpen", "helpStep", "ladder", "lessonViews", "resumable", "result", "session", "skillId"].sort(),
    );
    expect(Object.keys(record.ladder)).toEqual(["current", "pending"]);
  });

  it("gives a record from before lesson views, sessions, and checks its empty ones", () => {
    const { lessonViews: _views, session: _session, checkRuns: _runs, ...old } = guest();

    const record = guestRecordOf(old as PersistedState);

    expect(record.lessonViews).toEqual([]);
    expect(record.checkRuns).toEqual([]);
    expect(record.session).toEqual({ current: ["g1", "g2"], last: null });
    expect(workOf(old as PersistedState)).toEqual({ questions: 2, checks: 0, lessons: 0 });
  });
});
