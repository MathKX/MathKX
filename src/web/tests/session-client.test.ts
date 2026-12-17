// The client's session calls (specs/007 R4; T038): the anti-forgery token, and when it is fetched again.
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

const ID = "MKX-7K3P9QXD";

type Answer = { status: number; body?: unknown };

/** Serves each request from `answer`, and logs its method, address, and anti-forgery header. */
function serve(answer: (call: string) => Answer): string[] {
  const calls: string[] = [];
  vi.stubGlobal("fetch", async (input: string, init?: RequestInit) => {
    const call = `${init?.method ?? "GET"} ${input}`;
    const token = (init?.headers as Record<string, string> | undefined)?.["X-MathKX-CSRF"];
    calls.push(token === undefined ? call : `${call} ${token}`);
    await new Promise((resolve) => setTimeout(resolve)); // a real turn, so a request loop fails the test instead of hanging it
    const { status, body } = answer(call);
    return new Response(body === undefined ? null : JSON.stringify(body), { status });
  });
  return calls;
}

const settle = () => new Promise((resolve) => setTimeout(resolve, 20));

describe("the session client", () => {
  beforeEach(() => void vi.resetModules()); // the token is the module's own
  afterEach(() => vi.unstubAllGlobals());

  const client = async () => (await import("../src/api/client")).practiceApi;

  it("does not ask for the session again when the session call itself is refused", async () => {
    const calls = serve(() => ({ status: 401, body: { code: "refused" } }));

    await expect((await client()).getSession()).rejects.toMatchObject({ status: 401 });
    await settle();

    expect(calls).toEqual(["GET /api/session"]);
  });

  it("fetches a token before the first state-changing call, and again after it", async () => {
    let n = 0;
    const calls = serve((call) => (call.startsWith("GET") ? { status: 200, body: { profiles: "available", signedIn: false, csrf: `token-${++n}` } } : { status: 200, body: { learnerId: "MKX-7K3P9QXD", cancelledDeletion: false } }));

    await (await client()).signIn("MKX-7K3P9QXD", "plumtreeriver", false);

    expect(calls).toEqual(["GET /api/session", "POST /api/session token-1", "GET /api/session"]);
  });

  it("sends an address added in setup with the token of the session that the confirmation began (R4)", async () => {
    let signedIn = false;
    const calls = serve((call) => {
      if (call.startsWith("GET")) return { status: 200, body: { profiles: "available", csrf: signedIn ? "theirs" : "guest", ...(signedIn ? { signedIn, learnerId: ID } : { signedIn }) } };
      if (!call.endsWith("/confirm")) return { status: 202 };
      signedIn = true;
      return { status: 200, body: { learnerId: ID, import: { added: 0, leftOut: 0 } } };
    });
    const api = await client();

    await api.confirmSetup("setup-token", false);
    expect(calls.at(-1)).toBe("GET /api/session"); // before setup goes on
    await api.requestEmail(ID, "kari@example.no", "nb");

    expect(calls).toEqual(["GET /api/session", "POST /api/setups/confirm guest", "GET /api/session", expect.stringMatching(/ theirs$/)]);
  });

  it("fetches a new token after a reset and after signing out everywhere, which end sessions", async () => {
    const calls = serve((call) => (call.startsWith("GET") ? { status: 200, body: { profiles: "available", signedIn: true, learnerId: "MKX-7K3P9QXD", csrf: "token" } } : { status: 204 }));
    const api = await client();

    await api.resetByCode("MKX-7K3P9QXD", "7K3P9-QXD24", "orchardlantern", "nb");
    await api.endAllSessions("MKX-7K3P9QXD");

    expect(calls).toEqual(["GET /api/session", "POST /api/recovery/code token", "GET /api/session", "POST /api/profile/sessions/end-all token", "GET /api/session"]);
  });

  it("sends nothing about a profile in another learner's session, or in nobody's", async () => {
    let session: object = { signedIn: true, learnerId: "MKX-22222222" };
    const calls = serve((call) => (call.startsWith("GET") ? { status: 200, body: { profiles: "available", csrf: "token", ...session } } : { status: 204 }));
    const api = await client();
    const all = [
      () => api.signOut("MKX-7K3P9QXD"),
      () => api.endAllSessions("MKX-7K3P9QXD"),
      () => api.changePassword("MKX-7K3P9QXD", "plumtreeriver", "orchardlantern"),
      () => api.newRecoveryCodes("MKX-7K3P9QXD", "plumtreeriver"),
      () => api.requestEmail("MKX-7K3P9QXD", "kari@example.no", "nb"),
      () => api.verifyEmail("MKX-7K3P9QXD", "246810"),
      () => api.cancelPendingEmail("MKX-7K3P9QXD"),
      () => api.removeEmail("MKX-7K3P9QXD"),
    ];

    for (const call of all) await expect(call()).rejects.toMatchObject({ status: 400, code: "csrf" });
    session = { signedIn: false };
    for (const call of all) await expect(call()).rejects.toMatchObject({ status: 401, code: "signed-out" });
    expect(calls.filter((call) => !call.startsWith("GET"))).toEqual([]);

    session = { signedIn: true, learnerId: "MKX-7K3P9QXD" }; // theirs again: the old token is not held against them
    await api.changePassword("MKX-7K3P9QXD", "plumtreeriver", "orchardlantern");
    expect(calls.at(-1)).toBe("POST /api/profile/password token");
  });

  it("takes the service's empty answers to the email calls, and puts nothing about the learner in an address", async () => {
    const session = { profiles: "available", signedIn: true, learnerId: "MKX-7K3P9QXD", csrf: "token" };
    // As the service answers: 202 to what sends a message, 200 to a right code, and 204 to the rest, none with a body.
    const calls = serve((call) => (call.startsWith("GET") ? { status: 200, body: session } : { status: call.endsWith("/verify") ? 200 : call.startsWith("DELETE") || call.endsWith("/recovery/email") ? 204 : 202 }));
    const api = await client();

    await api.sendResetCode("MKX-7K3P9QXD", "nb");
    await api.sendForgottenIds("kari@example.no", "nb");
    await api.resetByEmail("MKX-7K3P9QXD", "246810", "orchardlantern", "nb");
    await api.requestEmail("MKX-7K3P9QXD", "kari@example.no", "nb");
    await api.verifyEmail("MKX-7K3P9QXD", "246810");
    await api.cancelPendingEmail("MKX-7K3P9QXD");
    await api.removeEmail("MKX-7K3P9QXD");

    expect(calls).toEqual([
      "GET /api/session",
      "POST /api/recovery/email-code token",
      "POST /api/recovery/forgotten-id token",
      "POST /api/recovery/email token",
      "GET /api/session", // a reset ends sessions, so the token may be another's
      "POST /api/profile/email token",
      "POST /api/profile/email/verify token",
      "DELETE /api/profile/email/pending token",
      "DELETE /api/profile/email token",
    ]);
  });

  it("gives the work as the service wrote it, and another learner's to nobody", async () => {
    const file = { learnerId: ID, exportedAt: "2026-12-16T09:00:00Z", deliveries: [] };
    const calls = serve(() => ({ status: 200, body: file }));
    const api = await client();

    expect(await api.getExport(ID)).toEqual({ exportedAt: file.exportedAt, text: JSON.stringify(file) });
    await expect(api.getExport("MKX-22222222")).rejects.toMatchObject({ status: 400, code: "csrf" });
    expect(calls).toEqual(["GET /api/profile/export", "GET /api/profile/export"]);
  });

  it("asks for a deletion in this learner's session only, and fetches a new token after it", async () => {
    const calls = serve((call) => (call.startsWith("GET") ? { status: 200, body: { profiles: "available", signedIn: true, learnerId: ID, csrf: "token" } } : { status: 204 }));
    const api = await client();

    await api.deleteProfile(ID, "plumtreeriver");
    await expect(api.deleteProfile("MKX-22222222", "plumtreeriver")).rejects.toMatchObject({ status: 400, code: "csrf" });

    expect(calls).toEqual(["GET /api/session", "POST /api/profile/deletion token", "GET /api/session", "GET /api/session"]);
  });

  it("fails when an answer that should say something is empty", async () => {
    const session = { profiles: "available", signedIn: true, learnerId: "MKX-7K3P9QXD", csrf: "token" };
    serve((call) => ({ status: 200, ...(call === "GET /api/session" ? { body: session } : {}) }));
    const api = await client();

    await expect(api.getSettings()).rejects.toThrow();
    await expect(api.newRecoveryCodes("MKX-7K3P9QXD", "plumtreeriver")).rejects.toThrow();
  });

  it("fetches one new token after a 401, but none after a sign-in that does not match", async () => {
    let code = "no-match";
    const calls = serve((call) => (call.startsWith("GET") ? { status: 200, body: { profiles: "available", signedIn: true, learnerId: "MKX-7K3P9QXD", csrf: "token" } } : { status: 401, body: { code } }));
    const api = await client();

    await expect(api.signIn("MKX-7K3P9QXD", "wrong", false)).rejects.toMatchObject({ code: "no-match" });
    await settle();
    expect(calls).toHaveLength(2);

    code = "signed-out";
    await expect(api.signOut("MKX-7K3P9QXD")).rejects.toMatchObject({ code: "signed-out" });
    await settle();
    expect(calls.slice(2)).toEqual(["DELETE /api/session token", "GET /api/session"]);
  });
});

describe("the record's client", () => {
  beforeEach(() => void vi.resetModules());
  afterEach(() => vi.unstubAllGlobals());

  it("saves nothing in another learner's session, also when their token is the newest, and gives nobody their record", async () => {
    const other = { profiles: "available", signedIn: true, learnerId: "MKX-22222222", csrf: "token-of-22222222" };
    const calls = serve((call) => ({ status: 200, body: call === "GET /api/session" ? other : call === "GET /api/profile/record" ? { learnerId: "MKX-22222222", deliveries: [] } : {} }));
    const { practiceApi: api } = await import("../src/api/client");
    const state = {} as Parameters<typeof api.savePracticeState>[2];
    await api.getSession(); // as when the tab is hidden again before the answer, so nothing else was done with it

    for (const save of [
      () => api.sendWrites(ID, []),
      () => api.submitAnswer(ID, "d", "s", "8"),
      () => api.savePracticeState(ID, 1, state),
      () => api.saveCheckResume(ID, "r", 1, { position: 1 } as Parameters<typeof api.saveCheckResume>[3]),
      () => api.importGuest(ID, "w", {} as Parameters<typeof api.importGuest>[2]),
    ]) {
      await expect(save()).rejects.toMatchObject({ status: 400, code: "csrf" });
    }
    expect(calls.filter((call) => !call.startsWith("GET"))).toEqual([]);
    await expect(api.getRecord(ID)).rejects.toMatchObject({ status: 401, code: "signed-out" });
    await expect(api.getRecord("MKX-22222222")).resolves.toMatchObject({ learnerId: "MKX-22222222" });
  });

  it("drops the token when the record is another learner's, so signing in again fetches one for the session now", async () => {
    let session: object = { signedIn: true, learnerId: ID, csrf: "token-of-first" };
    const calls = serve((call) => ({
      status: 200,
      body: call === "GET /api/session" ? { profiles: "available", ...session } : call === "GET /api/profile/record" ? { learnerId: "MKX-22222222" } : { learnerId: ID, cancelledDeletion: false },
    }));
    const { practiceApi: api } = await import("../src/api/client");
    await api.getSession();
    session = { signedIn: true, learnerId: "MKX-22222222", csrf: "token-of-other" }; // another tab signed them in

    await expect(api.getRecord(ID)).rejects.toMatchObject({ status: 401 });
    await api.signIn(ID, "plumtreeriver", false);

    expect(calls.find((call) => call.startsWith("POST /api/session"))).toBe("POST /api/session token-of-other");
  });

  it("gives up a save at its deadline, also while it asks whose session it is", async () => {
    const deadline = new AbortController();
    vi.spyOn(AbortSignal, "timeout").mockReturnValue(deadline.signal);
    vi.stubGlobal("fetch", (_input: string, init?: RequestInit) =>
      new Promise((_resolve, reject) => init?.signal?.addEventListener("abort", () => reject(new DOMException("Timed out.", "TimeoutError")))),
    ); // the service does not answer
    const { practiceApi: api } = await import("../src/api/client");

    const saving = api.sendWrites(ID, []);
    deadline.abort();

    await expect(saving).rejects.toMatchObject({ status: 0, code: "unreachable" });
    vi.restoreAllMocks();
  });

  it("lets a save outlive the page, unless its body is larger than a browser allows for that", async () => {
    const saves: [call: string, keepalive: boolean | undefined, signal: boolean, body: unknown][] = [];
    vi.stubGlobal("fetch", async (input: string, init?: RequestInit) => {
      if (init?.method === undefined) return new Response(JSON.stringify({ profiles: "available", signedIn: true, learnerId: ID, csrf: "token" }));
      saves.push([`${init.method} ${input}`, init.keepalive, init.signal instanceof AbortSignal, JSON.parse(init.body as string)]);
      return new Response(JSON.stringify({ seq: 2, applied: [] }));
    });
    const { practiceApi } = await import("../src/api/client");
    const resume = (draft: string) => ({ position: 1, draft }) as Parameters<typeof practiceApi.saveCheckResume>[3];

    await expect(practiceApi.saveCheckResume(ID, "a run", 1, resume("7"))).resolves.toMatchObject({ seq: 2 });
    await practiceApi.saveCheckResume(ID, "a run", 2, resume("7".repeat(70_000)));
    await practiceApi.saveCheckResume(ID, "a run", 3, resume("七".repeat(24_000))); // 24,000 characters, but 72,000 bytes
    await practiceApi.submitAnswer(ID, "d", "s", "8");
    await practiceApi.sendWrites(ID, []);
    await practiceApi.saveCheckResume(ID, "a run", 4, resume("7"), 5);
    await practiceApi.savePracticeState(ID, 4, {} as Parameters<typeof practiceApi.savePracticeState>[2], 5);

    expect(saves.map(([call, keepalive, signal]) => [call, keepalive, signal])).toEqual([
      ["PUT /api/profile/check-runs/a%20run/resume", true, true],
      ["PUT /api/profile/check-runs/a%20run/resume", false, true],
      ["PUT /api/profile/check-runs/a%20run/resume", false, true],
      ["POST /api/profile/submissions", true, true],
      ["POST /api/profile/writes", true, true],
      ["PUT /api/profile/check-runs/a%20run/resume", true, true],
      ["PUT /api/profile/practice-state", true, true],
    ]);
    expect(saves[5]![3]).toEqual({ baseSeq: 4, upToSeq: 5, resume: { position: 1, draft: "7" } });
    expect(saves[6]![3]).toEqual({ baseSeq: 4, upToSeq: 5, state: {} });
    expect(saves[0]![3]).toEqual({ baseSeq: 1, resume: { position: 1, draft: "7" } });
    expect(saves[3]![3]).toEqual({ deliveryId: "d", submissionId: "s", originalText: "8" });
  });
});
