// The signed-in learner's record (specs/007 US2, FR-010, FR-021 to FR-025, SC-003, SC-005; T049): read from the service,
// changed there as it happens, the same after a reload, and gone from every tab after signing out.
import { act, cleanup, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { App } from "../src/App";
import { flattenKeys } from "../src/i18n";
import { en } from "../src/i18n/en";
import { nb } from "../src/i18n/nb";
import { LANGUAGE_KEY, STORAGE_KEY } from "../src/state/storage";
import { ApiError, type SessionDto } from "../src/api/types";
import type { Write } from "../src/state/writes";
import { decideLater } from "./importPrompt";
import { createFakeApi, PILOT_CHECK, type FakeOptions } from "./fakeApi";
import { at, beforeThisFeature, checkRun, delivery, correct, ended, everyOutcome } from "./records";

const ID = "MKX-7K3P9QXD";
const PRACTICE = "/practice/numbers.addition-within-20";
const CHECK = `/checks/${PILOT_CHECK.id}`;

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
  vi.useRealTimers();
  vi.unstubAllGlobals();
  Channel.open = [];
  setVisibility("visible", false);
});

function setVisibility(state: "visible" | "hidden", tell = true) {
  Object.defineProperty(document, "visibilityState", { configurable: true, get: () => state });
  if (tell) act(() => void document.dispatchEvent(new Event("visibilitychange")));
}

type Api = ReturnType<typeof createFakeApi>;
const signedIn = (options: FakeOptions = {}) => createFakeApi({ profiles: { learnerId: ID }, ...options });

/** Opens the app in a tab, or reloads it: the service's record is all that is the same. */
function open(api: Api, path: string) {
  cleanup();
  window.history.replaceState(null, "", path);
  render(<App api={api} initialPath={path} />);
  return userEvent.setup();
}

const answerField = async () => (await screen.findByTestId("answer")) as HTMLInputElement;
/** The saves asked for so far, writes and resume states alike, are with the service. */
const saved = (api: Api, call: string) => waitFor(() => expect(api.calls).toContain(call), { timeout: 5000 }); // a draft waits 1 second

/** "My work" as text, with the dates and the questions. */
async function myWork(api: Api) {
  const user = open(api, "/record");
  await screen.findAllByTestId("skill-group");
  for (const summary of screen.queryAllByTestId("progress-questions")) await user.click(summary);
  return screen.getByTestId("record-page").textContent;
}

describe("a signed-in learner's record", () => {
  it("shows as a guest's does, in 'My work', the summary, a replay, and a check's summary (FR-025)", async () => {
    const deliveries = everyOutcome();
    const run = checkRun({ id: "the-run", positions: ["correct", "wrong", "skipped", "correct"], finishedAt: at(30) });
    const lessonViews = [{ lessonId: "number-bonds-to-ten", language: "en" as const, at: at(20) }];
    const last = { finishedAt: at(40), questions: [{ id: deliveries[0]!.id, repeat: null, events: 1 }] };
    const guest = { ...beforeThisFeature(), deliveries, lessonViews, checkRuns: [run], session: { current: [], last: { ...last, questions: [{ id: deliveries[0]!.id, repeat: null, outcome: "correctFirst" }] } } };
    const api = signedIn();
    api.record.deliveries = deliveries;
    api.record.lessonViews = lessonViews;
    api.record.checkRuns = [{ ...run, resume: null, resumeSeq: 0 }];
    const empty = { draft: "", helpOpen: false, helpStep: -1, explanationOpen: false, explanationStep: -1 };
    api.record.practice = {
      state: { ...empty, skillId: "numbers.addition-within-20", ladder: { current: null, pending: null }, currentDeliveryId: null, shownSubmissionId: null, resumable: null, session: { current: [], last } },
      seq: 1,
    };

    const pages: [path: string, testId: string][] = [
      ["/record", "record-page"],
      ["/session", "session-page"],
      [`/record/${deliveries[6]!.id}`, "replay-page"],
      [`${CHECK}/the-run`, "check-summary"],
    ];
    for (const [path, testId] of pages) {
      const texts: string[] = [];
      for (const as of [createFakeApi(), api]) {
        if (as === api) window.localStorage.removeItem(STORAGE_KEY); // the learner is asked about guest work first
        else window.localStorage.setItem(STORAGE_KEY, JSON.stringify({ schema: 1, value: guest }));
        open(as, path);
        await waitFor(() => expect(as.calls.some((c) => c.startsWith("getSkills") || c.startsWith("getInstance") || c.startsWith("getAnswer"))).toBe(true));
        await act(async () => void (await new Promise((resolve) => setTimeout(resolve, 20))));
        const text = screen.getByTestId(testId).textContent ?? "";
        // What is about the browser, or in settings, is not the record.
        texts.push([en.storage.kept, en.record.clear, en.settings.title].reduce((t, known) => t.replace(known, ""), text));
      }
      expect(texts[1], path).toBe(texts[0]);
      expect(texts[1]!.length).toBeGreaterThan(30);
    }
  });

  it("is the same on another device after practice with help, answers, a skip, a lesson, and a finished session (SC-003)", async () => {
    const api = signedIn();
    const user = open(api, PRACTICE);
    await answerField();
    await user.click(screen.getByTestId("toggle-help"));
    await user.click(await screen.findByTestId("help-next"));
    await screen.findByTestId("help-step-text");
    await user.type(await answerField(), "5");
    await user.click(screen.getByTestId("check"));
    await screen.findByTestId("result");
    await user.clear(await answerField());
    await user.type(await answerField(), "8");
    await user.click(screen.getByTestId("check"));
    await waitFor(() => expect(screen.getByTestId("result").dataset.status).toBe("correct"));
    await user.click(screen.getByTestId("toggle-explanation"));
    await user.click(await screen.findByTestId("explanation-next"));
    await screen.findByTestId("explanation-step-text");
    await user.click(screen.getByTestId("harder"));
    await user.click(screen.getByTestId("another"));
    await waitFor(() => expect(screen.queryByTestId("result")).toBeNull());
    await user.click(screen.getByTestId("another")); // the second question is skipped
    await waitFor(() => expect(api.record.deliveries).toHaveLength(3));
    await user.click(screen.getByTestId("finish-practice"));
    await screen.findAllByTestId("session-summary");
    const summary = screen.getByTestId("session-page").textContent;
    await user.click(screen.getByText("MathKX"));
    await user.click(await screen.findByRole("link", { name: "Number bonds to ten" }));
    await waitFor(() => expect(api.record.lessonViews).toHaveLength(1));
    await user.click(screen.getByText(en.nav.record));
    await screen.findByTestId("record-page");
    for (const toggle of await screen.findAllByTestId("progress-questions")) await user.click(toggle);
    const here = screen.getByTestId("record-page").textContent;

    expect(api.record.deliveries.map((d) => d.events.map((e) => (e.type === "support" ? e.kind : e.type)))).toEqual([
      ["visual-help-opened", "help-step", "submission", "submission", "explanation-open", "explanation-step", "challenge-request", "challenge-request", "challenge-request"],
      ["challenge-request", "skipped"],
      ["ended"],
    ]);
    expect(api.record.deliveries.every((d) => d.provenance === "own")).toBe(true);
    await waitFor(() => expect(api.record.practice?.state.session.last?.questions).toHaveLength(3));
    expect(api.calls.some((c) => c.startsWith("validate"))).toBe(false); // judged and recorded in one request (FR-023)

    expect(await myWork(api)).toBe(here);
    open(api, "/session");
    await screen.findAllByTestId("session-summary");
    expect(screen.getByTestId("session-page").textContent).toBe(summary);
    expect(window.localStorage.getItem(STORAGE_KEY)).toBeNull();
  });

  it("keeps a finished session's summary when its question is resumed and answered later (spec 005)", async () => {
    const api = signedIn();
    let user = open(api, PRACTICE);
    await answerField();
    await user.click(screen.getByTestId("finish-practice"));
    expect((await screen.findByTestId("session-summary")).textContent).toContain("1 unfinished");
    await user.click(screen.getByTestId("session-again"));
    await screen.findByText(en.practice.resumed);
    await user.type(await answerField(), "8");
    await user.click(screen.getByTestId("check"));
    await screen.findByTestId("result");
    await waitFor(() => expect(api.record.practice?.state.shownSubmissionId).not.toBeNull());

    user = open(api, "/session");
    expect((await screen.findByTestId("session-summary")).textContent).toContain("1 unfinished");
    await user.click(screen.getByTestId("session-record"));
    expect((await screen.findByTestId("record-summary")).textContent).toContain("correct");
  });

  it("keeps the summary of a question another device also worked on, or that had something refused later", async () => {
    const api = signedIn();
    let user = open(api, PRACTICE);
    await answerField();
    await waitFor(() => expect(api.record.deliveries).toHaveLength(1));
    const question = api.record.deliveries[0]!.id;
    const help = (writeId: string): Write => ({ writeId, kind: "event", deliveryId: question, event: { type: "support", kind: "visual-help-opened" } });
    api.record.write([help("other-1"), help("other-2")]); // this device does not know of these
    await user.click(screen.getByTestId("finish-practice"));
    await screen.findByTestId("session-summary");
    await waitFor(() => expect(api.record.practice?.state.session.last?.questions).toEqual([{ id: question, repeat: null, events: 3 }]));

    api.record.refuse = (write) => (write.kind === "event" ? "invalid-write" : undefined);
    await user.click(screen.getByTestId("session-again"));
    await screen.findByText(en.practice.resumed);
    await user.click(screen.getByTestId("toggle-help"));
    await screen.findByText(en.profile.savingDropped);
    await waitFor(() => expect(api.record.practice?.state.helpOpen).toBe(true));

    user = open(api, "/session");
    expect((await screen.findByTestId("session-summary")).textContent).toContain("1 unfinished");
  });

  it("restores the question with its draft, help, and steps, recording nothing again", async () => {
    const api = signedIn();
    let user = open(api, PRACTICE);
    await answerField();
    await user.click(screen.getByTestId("toggle-help"));
    await user.click(await screen.findByTestId("help-next"));
    const step = (await screen.findByTestId("help-step-text")).textContent;
    await user.type(await answerField(), "12");
    await saved(api, "savePracticeState 12");
    const before = structuredClone(api.record.deliveries);

    user = open(api, PRACTICE);
    expect((await answerField()).value).toBe("12");
    expect(screen.getByTestId("help-step-text").textContent).toBe(step);
    await act(async () => void (await new Promise((resolve) => setTimeout(resolve, 50))));
    expect(api.record.deliveries).toEqual(before);
  });

  it("restores feedback and input guidance from the service, without judging again", async () => {
    for (const typed of ["4", "four"]) {
      const api = signedIn();
      const user = open(api, PRACTICE);
      await user.type(await answerField(), typed);
      await user.click(screen.getByTestId("check"));
      const feedback = (await screen.findByTestId("result")).textContent;
      expect(feedback).toContain(typed);
      await waitFor(() => expect(api.record.practice?.state.shownSubmissionId).not.toBeNull());
      const asked = api.calls.filter((c) => c.startsWith("submitAnswer") || c.startsWith("validate")).length;

      open(api, PRACTICE);
      expect((await screen.findByTestId("result")).textContent).toBe(feedback);
      expect(api.calls.filter((c) => c.startsWith("submitAnswer") || c.startsWith("validate"))).toHaveLength(asked);
    }
  });

  it("lets a question that cannot be fetched be resumed later, and one that has changed go", async () => {
    const api = signedIn();
    const user = open(api, PRACTICE);
    await user.type(await answerField(), "12");
    await saved(api, "savePracticeState 12");
    const first = api.record.deliveries[0]!.id;

    api.fail.add("getInstance");
    open(api, "/record");
    await screen.findByTestId("record-continue");
    api.fail.clear();
    await userEvent.setup().click(screen.getByTestId("record-continue"));
    await screen.findByText(en.practice.resumed);
    expect((await answerField()).value).toBe("12");

    api.record.deliveries[0]!.instance.b = 3; // the content now gives this identity another question
    open(api, PRACTICE);
    expect((await answerField()).value).toBe("");
    await waitFor(() => expect(api.record.deliveries).toHaveLength(2));
    expect(api.record.deliveries[0]!.id).toBe(first);
  });

  // One test for each language: together they open the app twenty times, near the time limit on a busy machine.
  it.each(["en", "nb"] as const)("renders no text about this browser, and no clearing (%s)", async (language) => {
    const aboutBrowser = flattenKeys(en).filter((key) => [en, nb].some((dictionary) => /this browser|denne nettleseren/i.test(textAt(dictionary, key))));
    expect(aboutBrowser).toEqual(expect.arrayContaining(["record.confirmClear", "replay.notFound", "check.runNotFound", "storage.kept", "storage.notKept"]));
    const api = signedIn();
    api.record.deliveries = [delivery({ id: "known", startedAt: at(1), events: [correct(8)] })];
    const dictionary = language === "en" ? en : nb;
    const texts = aboutBrowser.map((key) => textAt(dictionary, key));
    for (const path of ["/", "/record", "/record/known", "/record/unknown", "/session", PRACTICE, CHECK, `${CHECK}/unknown`, "/settings", "/lessons/number-bonds-to-ten"]) {
      window.localStorage.setItem(LANGUAGE_KEY, language);
      open(api, path);
      await waitFor(() => expect(screen.getByTestId("app-root").textContent).not.toBe(textAt(dictionary, "lesson.loading")));
      await act(async () => void (await new Promise((resolve) => setTimeout(resolve, 10))));
      for (const text of texts) expect(document.body.textContent, path).not.toContain(text);
      expect(screen.queryByTestId("clear")).toBeNull();
    }
    open(api, "/record");
    expect((await screen.findByTestId("record-settings")).getAttribute("href")).toBe("/settings");
  });

  it("says so when the record cannot be loaded, and loads it when tried again", async () => {
    const api = signedIn();
    api.record.deliveries = [delivery({ startedAt: at(1), events: [correct(8)] })];
    api.fail.add("getRecord");
    const user = open(api, "/record");
    await screen.findByTestId("record-failed");
    expect(screen.queryByTestId("record-empty")).toBeNull(); // not as if there were no work
    const notice = screen.getByRole("alert");
    expect(document.activeElement).toBe(notice);

    const asked = api.calls.filter((call) => call === "getRecord").length;
    await user.click(screen.getByTestId("record-failed-retry"));
    await waitFor(() => expect(api.calls.filter((call) => call === "getRecord").length).toBeGreaterThan(asked));
    await waitFor(() => expect(document.activeElement).toBe(notice)); // it did not help, and the button had lost the focus

    api.fail.clear();
    await user.click(screen.getByTestId("record-failed-retry"));
    await screen.findByTestId("record-summary");
    await waitFor(() => expect(document.activeElement).toBe(screen.getByRole("heading", { level: 1 })));
  });

  it("is never another learner's, when another tab signed them in before it was tried again", async () => {
    const api = signedIn();
    api.record.deliveries = [delivery({ id: "the-others-work", startedAt: at(1), events: [correct(8)] })];
    api.fail.add("getRecord");
    const user = open(api, "/record");
    await screen.findByTestId("record-failed");
    api.fail.clear();
    api.signInAs("MKX-22222222");

    await user.click(screen.getByTestId("record-failed-retry"));

    await screen.findByTestId("session-ended");
    expect(document.body.innerHTML).not.toContain("the-others-work");
  });
});

function textAt(dictionary: object, key: string): string {
  const found = flat(dictionary).find(([path]) => path === key);
  return found?.[1] ?? "";
}
const flat = (value: object, prefix = ""): [string, string][] =>
  Object.entries(value).flatMap(([k, v]): [string, string][] => (typeof v === "string" ? [[`${prefix}${k}`, v]] : flat(v as object, `${prefix}${k}.`)));

describe("a check in a profile", () => {
  async function startCheck(api = signedIn()) {
    const user = open(api, CHECK);
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    return { api, user };
  }
  const address = () => window.location.pathname;
  const atPosition = (n: number) => waitFor(() => expect(screen.getByTestId("check-position").textContent).toContain(`${n} of 4`));

  it("moves on with each answer, keeps the draft, and has the same summary on another device", async () => {
    const { api, user } = await startCheck();
    const path = address();
    await user.type(await answerField(), "10");
    await user.click(screen.getByTestId("check-save"));
    await atPosition(2);
    await user.click(screen.getByTestId("check-skip"));
    await atPosition(3);
    await user.type(await answerField(), "1");
    await saved(api, "saveCheckResume 1");

    open(api, path);
    await atPosition(3);
    expect((await answerField()).value).toBe("1");
    await user.click(screen.getByTestId("check-need-help"));
    await user.click(await screen.findByTestId("check-switch-yes"));
    await screen.findByTestId("supported-question");
    await user.click(screen.getByTestId("toggle-help"));
    await user.click(screen.getByTestId("check")); // 1 is not 8 + 5
    const feedback = (await screen.findByTestId("result")).textContent;
    await waitFor(() => expect(api.record.checkRuns[0]!.resume?.shownSubmissionId).toBeTruthy());

    open(api, path);
    expect((await screen.findByTestId("result")).textContent).toBe(feedback);
    expect(screen.getByTestId("help-panel")).toBeTruthy();
    await user.click(screen.getByTestId("check-next"));
    await atPosition(4);
    await user.type(await answerField(), "13");
    await user.click(screen.getByTestId("check"));
    await user.click(await screen.findByTestId("check-finish"));
    await screen.findByTestId("check-summary");
    await waitFor(() => expect(screen.queryAllByTestId("check-correct-answer").length).toBeGreaterThan(0));
    const summary = screen.getByTestId("check-summary").textContent;

    await waitFor(() => expect(api.record.checkRuns[0]!.finishedAt).toBeDefined());
    expect(screen.getByTestId("saving-status").textContent).toBe("");
    open(api, path);
    await screen.findByTestId("check-summary");
    await waitFor(() => expect(screen.getByTestId("check-summary").textContent).toBe(summary));
  });

  it("records an answer whose result comes after the page was left, and goes on from there", async () => {
    const { api, user } = await startCheck();
    const path = address();
    api.hold("submitAnswer");
    await user.type(await answerField(), "10");
    await user.click(screen.getByTestId("check-save"));
    await user.click(screen.getByText(en.nav.record));
    await user.click(await screen.findByTestId("check-run-continue"));
    await atPosition(1);
    await waitFor(() => expect((screen.getByTestId("check-save") as HTMLButtonElement).disabled).toBe(true)); // not a second answer
    api.release("submitAnswer");
    await atPosition(2);
    expect(address()).toBe(path);
    expect(api.record.checkRuns[0]!.deliveries).toHaveLength(2);
  });

  it("takes over the question another tab was first to open", async () => {
    const { api, user } = await startCheck();
    await waitFor(() => expect(api.record.checkRuns[0]!.deliveries).toHaveLength(1));
    const run = api.record.checkRuns[0]!;
    const { definitionId, version, seed } = run.questions[1]!;
    const identity = { definitionId, version, ...(seed === undefined ? {} : { seed }) };
    const real = api.sendWrites;
    api.sendWrites = async (learnerId, writes) => {
      if (writes.some((w) => w.kind === "delivery")) {
        api.sendWrites = real;
        api.record.write([{ writeId: "other", kind: "delivery", id: "other-tabs", purpose: "check", identity, startedAt: at(1), checkRunId: run.id, position: 2 }]);
      }
      return real(learnerId, writes);
    };
    await user.type(await answerField(), "10");
    await user.click(screen.getByTestId("check-save"));
    await atPosition(2);
    await screen.findByText(en.profile.savingDropped);
    await waitFor(() => expect((screen.getByTestId("answer") as HTMLInputElement).disabled).toBe(false));
    await user.type(await answerField(), "9");
    await user.click(screen.getByTestId("check-save"));
    await atPosition(3);
    const now = api.record.checkRuns[0]!;
    expect(now.deliveries[1]!.id).toBe("other-tabs");
    expect(now.deliveries[1]!.events).toHaveLength(1);
  });

  it("shows the run as it is when another tab has moved it on", async () => {
    const { api, user } = await startCheck();
    const run = api.record.checkRuns[0]!;
    await waitFor(() => expect(run.deliveries).toHaveLength(1));
    await api.submitAnswer(ID, run.deliveries[0]!.id, "other-tab", "10");

    await user.type(await answerField(), "9");
    await user.click(screen.getByTestId("check-save"));

    await screen.findByText(en.profile.savingDropped);
    await atPosition(2);
    expect((await answerField()).value).toBe("");
    await user.click(screen.getByTestId("saving-dismiss"));
    expect(document.activeElement?.tagName).toBe("H1"); // the pressed button is gone
    expect(screen.getByTestId("saving-status").textContent).toBe("");
    await user.type(await answerField(), "9");
    await user.click(screen.getByTestId("check-save"));
    await atPosition(3);
    expect(api.record.checkRuns[0]!.deliveries[1]!.events).toHaveLength(1);
  });
});

describe("the resume state's saves", () => {
  const saves = (api: Api) => api.calls.filter((c) => c.startsWith("savePracticeState"));

  it("come 1 second after the last keystroke, at once on a help change, and when the page is hidden or left", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"], shouldAdvanceTime: true });
    const api = signedIn();
    open(api, PRACTICE);
    const field = await answerField();
    await waitFor(() => expect(api.record.practice?.state.currentDeliveryId).toBeTruthy());
    const start = saves(api).length;

    fireEvent.change(field, { target: { value: "1" } });
    await act(() => vi.advanceTimersByTimeAsync(600));
    fireEvent.change(field, { target: { value: "12" } });
    await act(() => vi.advanceTimersByTimeAsync(600));
    expect(saves(api)).toHaveLength(start);
    await act(() => vi.advanceTimersByTimeAsync(400));
    expect(saves(api).slice(start)).toEqual(["savePracticeState 12"]);

    fireEvent.change(field, { target: { value: "123" } });
    fireEvent.click(screen.getByTestId("toggle-help"));
    await act(async () => undefined);
    await waitFor(() => expect(saves(api).slice(start + 1)).toEqual(["savePracticeState 123"]));
    expect(api.record.practice!.state.helpOpen).toBe(true);

    fireEvent.change(field, { target: { value: "1234" } });
    act(() => void window.dispatchEvent(new Event("pagehide")));
    expect(saves(api).slice(start + 2)).toEqual(["savePracticeState 1234"]); // in the same turn: the page is going away
    await act(async () => undefined);

    fireEvent.change(field, { target: { value: "5" } });
    setVisibility("hidden");
    await waitFor(() => expect(saves(api).slice(start + 3)).toEqual(["savePracticeState 5"]));
    act(() => void window.dispatchEvent(new Event("pagehide"))); // nothing changed since
    await act(() => vi.advanceTimersByTimeAsync(2000));
    expect(saves(api)).toHaveLength(start + 4);
  });

  it("take the stored number after a 409, and save again, so the device being typed on wins", async () => {
    const api = signedIn();
    const user = open(api, PRACTICE);
    const field = await answerField();
    await waitFor(() => expect(api.record.practice?.state.currentDeliveryId).toBeTruthy());
    const other = api.record.practice!;
    api.record.savePractice(other.seq, { ...other.state, draft: "77" }); // the same question, on another device

    act(() => void window.dispatchEvent(new Event("pagehide")));
    await act(async () => void (await new Promise((resolve) => setTimeout(resolve, 20))));
    expect(api.record.practice!.state.draft).toBe("77"); // nothing typed here, so nothing is saved over it

    await user.type(field, "8");
    await waitFor(() => expect(api.record.practice!.state.draft).toBe("8"), { timeout: 3000 });
    expect(api.record.practice!.seq).toBe(other.seq + 2);
  });

  it("reach the service when the page closes while another is on its way", async () => {
    for (const held of ["savePracticeState", "sendWrites"] as const) {
      const api = signedIn();
      open(api, PRACTICE);
      const field = await answerField();
      await waitFor(() => expect(api.record.practice?.state.currentDeliveryId).toBeTruthy());
      // The request under way arrives, but its answer never does: the page is gone by then.
      const real = api[held] as (...args: unknown[]) => Promise<unknown>;
      let first = true;
      Object.assign(api, {
        [held]: async (...args: unknown[]) => {
          const lost = first;
          first = false;
          const result = await real(...args);
          return lost ? new Promise(() => undefined) : result;
        },
      });
      fireEvent.click(screen.getByTestId("toggle-help"));
      await act(async () => undefined);
      fireEvent.change(field, { target: { value: "12" } });
      act(() => void window.dispatchEvent(new Event("pagehide")));
      cleanup(); // nothing after this is sent by the page

      await waitFor(() => expect(api.record.practice?.state.draft, held).toBe("12"));
      expect(api.record.practice!.state.helpOpen).toBe(true);
      expect(api.record.deliveries[0]!.events).toHaveLength(1);
    }
  });

  /** Opens practice, then keeps every save on its way until `arrive` lets it reach the service. */
  const withSavesOnTheirWay = async () => {
    const api = signedIn();
    open(api, PRACTICE);
    const field = await answerField();
    await waitFor(() => expect(api.record.practice?.state.currentDeliveryId).toBeTruthy());
    const real = api.savePracticeState;
    const onTheirWay: (() => Promise<unknown>)[] = [];
    api.savePracticeState = (...args) => {
      onTheirWay.push(() => real(...args).catch(() => undefined)); // the page is gone: nobody reads the answer
      return new Promise(() => undefined);
    };
    const leave = () => act(() => void window.dispatchEvent(new Event("pagehide")));
    const type = (value: string) => fireEvent.change(field, { target: { value } });
    return { api, onTheirWay, leave, type };
  };

  it("keep the last draft in whatever order they arrive, when the page closes while one is on its way", async () => {
    const ordersOf = (items: number[]): number[][] => (items.length === 0 ? [[]] : items.flatMap((item) => ordersOf(items.filter((i) => i !== item)).map((rest) => [item, ...rest])));
    for (let at = 0, orders = 1; at < orders; at++) {
      const { api, onTheirWay, leave, type } = await withSavesOnTheirWay();
      fireEvent.click(screen.getByTestId("toggle-help"));
      await act(async () => undefined);
      type("12");
      leave();
      cleanup();

      const all = ordersOf(onTheirWay.map((_, i) => i));
      expect(onTheirWay.length).toBeGreaterThan(1);
      orders = all.length;
      for (const i of all[at]!) await onTheirWay[i]!();
      expect(api.record.practice!.state.draft, `in the order ${all[at]!.join()}`).toBe("12");
    }
  });

  it("keep the last draft when the page is hidden, seen again, and closed while one is on its way", async () => {
    const { api, onTheirWay, leave, type } = await withSavesOnTheirWay();
    fireEvent.click(screen.getByTestId("toggle-help"));
    await act(async () => undefined);
    type("1");
    leave();
    type("12");
    leave();
    cleanup();

    for (const arrive of onTheirWay) await arrive();
    expect(api.record.practice!.state.draft).toBe("12");
  });

  it("keep the last draft when the page closes after the answer to an earlier one was lost", async () => {
    const api = signedIn();
    open(api, PRACTICE);
    const field = await answerField();
    await waitFor(() => expect(api.record.practice?.state.currentDeliveryId).toBeTruthy());
    const real = api.savePracticeState;
    api.savePracticeState = async (...args) => {
      api.savePracticeState = real;
      await real(...args);
      throw new ApiError(0, "unreachable", "");
    };
    fireEvent.click(screen.getByTestId("toggle-help"));
    await waitFor(() => expect(screen.getByTestId("saving-status").textContent).not.toBe(""));
    fireEvent.change(field, { target: { value: "12" } });
    act(() => void window.dispatchEvent(new Event("pagehide")));
    cleanup();

    await act(async () => void (await new Promise((resolve) => setTimeout(resolve, 20))));
    expect(api.record.practice!.state.draft).toBe("12");
  });

  it("are sent again when the answer to an earlier one was lost, also when the draft is back to what it was", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"], shouldAdvanceTime: true });
    const api = signedIn();
    open(api, PRACTICE);
    const field = await answerField();
    const typeAndWait = async (value: string) => {
      fireEvent.change(field, { target: { value } });
      await act(() => vi.advanceTimersByTimeAsync(1000));
    };
    await typeAndWait("1");
    await waitFor(() => expect(api.record.practice?.state.draft).toBe("1"));
    const real = api.savePracticeState;
    let lose = () => undefined as void;
    api.savePracticeState = async (...args) => {
      api.savePracticeState = real;
      await real(...args); // kept, but the answer is lost
      return new Promise((_, reject) => (lose = () => reject(new ApiError(0, "unreachable", ""))));
    };
    await typeAndWait("12");
    expect(api.record.practice!.state.draft).toBe("12");
    await typeAndWait("1");
    lose();
    await act(() => vi.advanceTimersByTimeAsync(1100));
    await waitFor(() => expect(api.record.practice!.state.draft).toBe("1"));
    expect(screen.getByTestId("saving-status").textContent).toBe("");
  });

  it("take no more text than the service keeps", async () => {
    open(signedIn(), PRACTICE);
    expect((await answerField()).maxLength).toBe(1000);
  });

  it("name nothing the service refused, so they go on being kept", async () => {
    const api = signedIn();
    api.record.refuse = (write) => (write.kind === "delivery" ? "unresolvable" : undefined);
    const user = open(api, PRACTICE);
    await answerField();
    await screen.findByText(en.profile.savingDropped);
    api.record.refuse = null;
    await user.click(screen.getByTestId("another"));
    await waitFor(() => expect(api.record.deliveries).toHaveLength(1));
    await waitFor(() => expect(api.record.practice?.state.currentDeliveryId).toBe(api.record.deliveries[0]!.id));
    expect(api.record.practice!.state.session.current).toEqual([api.record.deliveries[0]!.id]);
  });
});

describe("an answer on its way", () => {
  it("counts as given when it was given: help opened meanwhile comes after it, here and on the service", async () => {
    const api = signedIn();
    const user = open(api, PRACTICE);
    api.hold("submitAnswer");
    await user.type(await answerField(), "8");
    await user.click(screen.getByTestId("check"));
    await user.click(screen.getByTestId("toggle-help"));
    api.release("submitAnswer");
    await screen.findByTestId("result");
    await waitFor(() => expect(api.record.deliveries[0]!.events).toHaveLength(2));
    await user.click(screen.getByText(en.nav.record));
    for (const toggle of await screen.findAllByTestId("progress-questions")) await user.click(toggle);
    const here = screen.getByTestId("record-page").textContent;
    expect(here).toContain(en.outcome.correctFirst);
    expect(await myWork(api)).toBe(here);
  });

  it("belongs to the session it was given in, when the session is finished before the result", async () => {
    const api = signedIn();
    const user = open(api, PRACTICE);
    api.hold("submitAnswer");
    await user.type(await answerField(), "8");
    await user.click(screen.getByTestId("check"));
    await user.click(screen.getByTestId("finish-practice"));
    await screen.findByTestId("session-summary");
    api.release("submitAnswer");
    await waitFor(() => expect(screen.getByTestId("session-summary").textContent).toContain("1 correct on first response"));
    await waitFor(() => expect(api.record.practice?.state.session.last?.questions[0]?.events).toBe(2));
    expect(api.record.practice!.state.resumable).toBeNull();
  });

  it("is tried again with the same ID while the service does not answer, and recorded once", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"], shouldAdvanceTime: true });
    const api = signedIn();
    open(api, PRACTICE);
    const field = await answerField();
    const submit = api.submitAnswer;
    let lost = true;
    api.submitAnswer = async (...args) => {
      const result = await submit(...args);
      if (!lost) return result;
      lost = false;
      throw new TypeError("the answer was lost");
    };
    fireEvent.change(field, { target: { value: "8" } });
    fireEvent.click(screen.getByTestId("check"));
    await screen.findByText(en.profile.savingRetrying);
    await act(() => vi.advanceTimersByTimeAsync(1000));
    await screen.findByTestId("result");
    expect(screen.getByTestId("saving-status").textContent).toBe("");
    expect(api.record.deliveries[0]!.events).toHaveLength(1);
  });
});

describe("signing out", () => {
  const storages = () => [window.localStorage, window.sessionStorage].flatMap((s) => Object.keys(s).map((key) => `${key} ${s.getItem(key)}`)).join("\n");

  it("waits for work to be saved, what leaving records too", async () => {
    const api = signedIn();
    const user = open(api, PRACTICE);
    await user.type(await answerField(), "7");
    await user.click(screen.getByTestId("sign-out"));
    await screen.findByRole("link", { name: "Sign in" });
    expect(api.calls.filter((c) => !c.startsWith("get")).at(-1)).toBe("signOut");
    expect(api.record.deliveries[0]!.events).toEqual([ended]);
    expect(api.record.practice!.state.draft).toBe("7");
    expect(api.record.practice!.state.resumable?.draft).toBe("7");
  });

  it("says how many changes are not saved after 5 seconds, and lets the learner try again or leave them", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"], shouldAdvanceTime: true });
    const api = signedIn();
    open(api, PRACTICE);
    await answerField();
    await waitFor(() => expect(api.record.practice?.state.currentDeliveryId).toBeTruthy());
    for (const method of ["sendWrites", "savePracticeState"] as const) api.fail.add(method);
    fireEvent.click(screen.getByTestId("toggle-help"));
    await screen.findByText(en.profile.savingRetrying);

    fireEvent.click(screen.getByTestId("sign-out"));
    await act(() => vi.advanceTimersByTimeAsync(5100));
    const dialog = await screen.findByTestId("unsaved-work");
    expect(dialog.textContent).toContain("3 changes are not saved."); // help opened, the question left, and the screen
    expect(document.activeElement).toBe(dialog);
    expect(screen.queryByTestId("practice-page")).toBeNull();
    expect(api.calls).not.toContain("signOut");

    fireEvent.click(screen.getByTestId("unsaved-retry"));
    await act(() => vi.advanceTimersByTimeAsync(5100));
    await screen.findByTestId("unsaved-work");
    fireEvent.click(screen.getByTestId("unsaved-anyway"));
    await screen.findByRole("link", { name: "Sign in" });
    expect(api.record.deliveries[0]!.events).toEqual([]);
    const calls = api.calls.length;
    await act(() => vi.advanceTimersByTimeAsync(20_000));
    expect(api.calls.slice(calls).filter((c) => !c.startsWith("get"))).toEqual([]); // the queue is gone too
  });

  it("leaves nothing of the learner in any tab, storage, or address (SC-005)", async () => {
    const api = signedIn();
    api.record.deliveries = [delivery({ id: "a-delivery-id", startedAt: at(1), events: [correct(8)] })];
    window.history.replaceState(null, "", "/record");
    const first = render(<App api={api} initialPath="/record" />);
    const second = render(<App api={api} initialPath="/record" />);
    for (const tab of [first, second]) {
      await within(tab.container).findByTestId("record-summary");
      expect(tab.container.innerHTML).toContain(ID);
      expect(tab.container.innerHTML).toContain("a-delivery-id");
    }

    fireEvent.click(within(first.container).getByTestId("sign-out"));

    for (const tab of [first, second]) await within(tab.container).findByRole("link", { name: "Sign in" });
    const everything = `${document.documentElement.outerHTML}\n${storages()}\n${window.location.href}`;
    expect(everything).not.toContain(ID);
    expect(everything).not.toContain("a-delivery-id");
    expect(window.location.pathname).toBe("/");
    expect(within(second.container).queryByTestId("record-page")).toBeNull();
  });

  it("leaves nothing of the recovery address in a tab with the settings open (SC-005)", async () => {
    const api = signedIn();
    const addresses = ["a-recovery-address@example.no", "a-waiting-address@example.no"];
    api.email.verified = addresses[0]!;
    api.email.pending = addresses[1]!;
    window.history.replaceState(null, "", "/settings");
    const first = render(<App api={api} initialPath="/record" />);
    const second = render(<App api={api} initialPath="/settings" />);
    await within(second.container).findByTestId("email-pending");
    for (const address of addresses) expect(second.container.textContent).toContain(address);
    fireEvent.change(within(second.container).getByTestId("email-code"), { target: { value: "135790" } });

    fireEvent.click(await within(first.container).findByTestId("sign-out"));

    for (const tab of [first, second]) await within(tab.container).findByRole("link", { name: "Sign in" });
    const everything = `${document.documentElement.outerHTML}\n${storages()}\n${window.location.href}`;
    for (const gone of [...addresses, "135790", ID]) expect(everything).not.toContain(gone);
    expect(within(second.container).queryByTestId("settings-page")).toBeNull();
  });
});

describe("a tab that is seen again", () => {
  it("keeps the record out of sight until the service says it is the same learner's session, and then goes on where it was", async () => {
    const api = signedIn();
    const user = open(api, PRACTICE);
    const field = await answerField();
    await user.type(field, "1");
    setVisibility("hidden");
    expect(screen.getByTestId("page").className).toBe("mkx-covered");
    api.hold("getSession");
    setVisibility("visible");
    expect(screen.getByTestId("page").className).toBe("mkx-covered");
    api.release("getSession");
    await waitFor(() => expect(screen.getByTestId("page").className).toBe(""));
    expect((screen.getByTestId("answer") as HTMLInputElement).value).toBe("1");
    expect(api.record.deliveries[0]!.events).toEqual([]); // looking away is not leaving the question
  });

  it("clears when the session has ended, or is another learner's, whose record it then shows", async () => {
    const api = signedIn();
    api.record.deliveries = [delivery({ id: "a-delivery-id", startedAt: at(1), events: [correct(8)] })];
    open(api, "/record");
    await screen.findByTestId("record-summary");
    setVisibility("hidden");
    api.expire();
    setVisibility("visible");
    await screen.findByRole("link", { name: "Sign in" });
    expect(document.body.innerHTML).not.toContain("a-delivery-id");
    expect(window.location.pathname).toBe("/");

    api.signInAs(ID);
    const user = open(api, "/record");
    await screen.findByTestId("record-summary");
    setVisibility("hidden");
    api.signInAs("MKX-22222222");
    api.record.deliveries = [];
    setVisibility("visible");
    await screen.findByText("Signed in");
    await user.click(screen.getByText(en.nav.record));
    await screen.findByText("Signed in as MKX-22222222");
    await screen.findByTestId("record-empty");
  });

  // The lesson list may stay on the screen through all of it (specs/105): its search goes with the learner.
  it("takes the search in the lesson list away from the next learner", async () => {
    const api = signedIn();
    for (const next of [() => api.signInAs("MKX-22222222"), () => api.expire()]) {
      api.signInAs(ID);
      const user = open(api, "/");
      await user.type(await screen.findByTestId("lesson-search"), "bonds");
      setVisibility("hidden");
      next();
      setVisibility("visible");
      await waitFor(() => expect((screen.getByTestId("lesson-search") as HTMLInputElement).value).toBe(""));
    }
  });

  it("is shown by the newest check only, when an older one is answered late", async () => {
    const api = signedIn();
    api.record.deliveries = [delivery({ id: "a-delivery-id", startedAt: at(1), events: [correct(8)] })];
    open(api, "/record");
    await screen.findByTestId("record-summary");
    const answers: ((value: SessionDto) => void)[] = [];
    api.getSession = () => new Promise((resolve) => answers.push(resolve));
    for (let i = 0; i < 2; i++) {
      setVisibility("hidden");
      setVisibility("visible");
    }
    expect(answers).toHaveLength(2);
    await act(async () => answers[0]!({ profiles: "available", signedIn: true, learnerId: ID }));
    expect(screen.getByTestId("page").className).toBe("mkx-covered"); // it was that learner's then
    await act(async () => answers[1]!({ profiles: "available", signedIn: false }));
    await screen.findByRole("link", { name: "Sign in" });
    expect(document.body.innerHTML).not.toContain("a-delivery-id");
  });

  it("stays out of sight when the service does not answer, until it does", async () => {
    const api = signedIn();
    const user = open(api, PRACTICE);
    await answerField();
    api.fail.add("getSession");
    setVisibility("hidden");
    setVisibility("visible");
    await screen.findByTestId("cover-failed");
    expect(screen.getByTestId("page").className).toBe("mkx-covered");
    api.fail.clear();
    await user.click(screen.getByTestId("cover-failed-retry"));
    await waitFor(() => expect(screen.queryByTestId("cover-failed")).toBeNull());
    expect(screen.getByTestId("page").className).toBe("");
  });
});

describe("a session the service has ended", () => {
  async function signInAgain(user: ReturnType<typeof userEvent.setup>, learnerId = ID) {
    await user.click(await screen.findByTestId("session-ended-sign-in"));
    await user.type(await screen.findByLabelText("Your ID"), learnerId);
    await user.type(screen.getByLabelText("Password"), "plumtreeriver");
    await user.click(screen.getByTestId("sign-in-submit"));
  }

  it("is said, and after signing in again the learner is back where they were, with nothing lost", async () => {
    const api = signedIn();
    const user = open(api, PRACTICE);
    const field = await answerField();
    await waitFor(() => expect(api.record.practice?.state.currentDeliveryId).toBeTruthy());
    const question = api.record.deliveries[0]!.id;
    await user.type(field, "12");
    api.expire();
    await user.click(screen.getByTestId("toggle-help"));
    expect((await screen.findByTestId("session-ended")).textContent).toContain("You were signed out.");
    expect(screen.queryByTestId("practice-page")).toBeNull();
    expect(document.body.innerHTML).not.toContain(ID);

    await signInAgain(user);
    expect((await answerField()).value).toBe("12");
    expect(window.location.pathname).toBe(PRACTICE);
    expect(screen.getByTestId("help-panel")).toBeTruthy();
    expect(api.record.deliveries.map((d) => d.id)).toEqual([question]);
    expect(api.record.deliveries[0]!.events).toEqual([{ type: "support", kind: "visual-help-opened" }]); // made before, stored now
  });

  it("shows no record until the work that waited is saved", async () => {
    const api = signedIn();
    const user = open(api, PRACTICE);
    await answerField();
    await waitFor(() => expect(api.record.practice?.state.currentDeliveryId).toBeTruthy());
    api.expire();
    await user.click(screen.getByTestId("toggle-help"));
    await user.click(await screen.findByTestId("session-ended-sign-in"));
    api.hold("sendWrites");
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"], shouldAdvanceTime: true });
    fireEvent.change(await screen.findByLabelText("Your ID"), { target: { value: ID } });
    fireEvent.change(screen.getByLabelText("Password"), { target: { value: "plumtreeriver" } });
    fireEvent.click(screen.getByTestId("sign-in-submit"));
    await act(() => vi.advanceTimersByTimeAsync(5100));
    await screen.findByTestId("record-failed");
    expect(window.location.pathname).toBe(PRACTICE);
    expect(screen.queryByTestId("answer")).toBeNull();

    api.release("sendWrites");
    fireEvent.click(screen.getByTestId("record-failed-retry"));
    await answerField();
    expect(screen.getByTestId("help-panel")).toBeTruthy();
    expect(api.record.deliveries).toHaveLength(1);
    expect(api.record.deliveries[0]!.events).toHaveLength(1);
  });

  it("takes another learner to the lessons, not to the address of the first one's check", async () => {
    const api = signedIn();
    const user = open(api, CHECK);
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    const address = window.location.pathname;
    expect(address).toContain(api.record.checkRuns[0]!.id);
    api.expire();
    await user.click(screen.getByTestId("check-skip"));
    await screen.findByTestId("session-ended");
    await signInAgain(user, "MKX-22222222");
    await screen.findByTestId("lesson-list");
    expect(window.location.pathname).toBe("/");
  });

  it("is not saved to another learner's record, when another tab signed them in", async () => {
    const api = signedIn();
    open(api, PRACTICE);
    const field = await answerField();
    await waitFor(() => expect(api.record.practice?.state.currentDeliveryId).toBeTruthy());
    const before = JSON.stringify([api.record.deliveries, api.record.practice]);
    api.signInAs("MKX-22222222");

    fireEvent.change(field, { target: { value: "8" } });
    fireEvent.click(screen.getByTestId("toggle-help"));

    await screen.findByTestId("session-ended");
    expect(JSON.stringify([api.record.deliveries, api.record.practice])).toBe(before);
  });

  it("gives another learner none of it", async () => {
    const api = signedIn();
    const user = open(api, PRACTICE);
    await user.type(await answerField(), "12");
    await waitFor(() => expect(api.record.practice?.state.currentDeliveryId).toBeTruthy());
    api.expire();
    await user.click(screen.getByTestId("toggle-help"));
    await screen.findByTestId("session-ended");
    api.record.deliveries = []; // another learner's record
    api.record.practice = null;
    await signInAgain(user, "MKX-22222222");
    await screen.findByTestId("lesson-list");
    act(() => {
      window.history.pushState(null, "", PRACTICE);
      window.dispatchEvent(new PopStateEvent("popstate"));
    });
    expect((await answerField()).value).toBe("");
    await waitFor(() => expect(api.record.deliveries).toHaveLength(1));
    expect(api.record.deliveries[0]!.events).toEqual([]);
  });

  it("is not said again once the learner has gone on as a guest, and leaves the guest's record alone", async () => {
    const guest = { ...beforeThisFeature(), deliveries: [delivery({ id: "guest-question", startedAt: at(1), events: [correct(8)] })] };
    const stored = JSON.stringify({ schema: 1, value: guest });
    window.localStorage.setItem(STORAGE_KEY, stored);
    const api = signedIn();
    const user = open(api, PRACTICE);
    await decideLater(api, user);
    await answerField();
    api.expire();
    await user.click(screen.getByTestId("toggle-help"));
    await screen.findByTestId("session-ended");
    await user.click(screen.getByText(en.nav.record));
    expect(await screen.findAllByTestId("skill-group")).toHaveLength(1);
    expect(JSON.parse(window.localStorage.getItem(STORAGE_KEY)!).value.deliveries).toEqual(guest.deliveries);
    await user.click(screen.getByText("MathKX"));
    await screen.findByTestId("lesson-list");
    expect(screen.queryByTestId("session-ended")).toBeNull();
  });
});
