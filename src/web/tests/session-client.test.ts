// The client's session calls (specs/007 R4; T038): the anti-forgery token, and when it is fetched again.
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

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
    ];

    for (const call of all) await expect(call()).rejects.toMatchObject({ status: 400, code: "csrf" });
    session = { signedIn: false };
    for (const call of all) await expect(call()).rejects.toMatchObject({ status: 401, code: "signed-out" });
    expect(calls.filter((call) => !call.startsWith("GET"))).toEqual([]);

    session = { signedIn: true, learnerId: "MKX-7K3P9QXD" }; // theirs again: the old token is not held against them
    await api.changePassword("MKX-7K3P9QXD", "plumtreeriver", "orchardlantern");
    expect(calls.at(-1)).toBe("POST /api/profile/password token");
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

  it("lets a save outlive the page, unless its body is larger than a browser allows for that", async () => {
    const saves: [call: string, keepalive: boolean | undefined, signal: boolean, body: unknown][] = [];
    vi.stubGlobal("fetch", async (input: string, init?: RequestInit) => {
      if (init?.method === undefined) return new Response(JSON.stringify({ profiles: "available", signedIn: true, csrf: "token" }));
      saves.push([`${init.method} ${input}`, init.keepalive, init.signal instanceof AbortSignal, JSON.parse(init.body as string)]);
      return new Response(JSON.stringify({ seq: 2, applied: [] }));
    });
    const { practiceApi } = await import("../src/api/client");
    const resume = (draft: string) => ({ position: 1, draft }) as Parameters<typeof practiceApi.saveCheckResume>[2];

    await expect(practiceApi.saveCheckResume("a run", 1, resume("7"))).resolves.toMatchObject({ seq: 2 });
    await practiceApi.saveCheckResume("a run", 2, resume("7".repeat(70_000)));
    await practiceApi.saveCheckResume("a run", 3, resume("七".repeat(24_000))); // 24,000 characters, but 72,000 bytes
    await practiceApi.submitAnswer("d", "s", "8");
    await practiceApi.sendWrites([]);

    expect(saves.map(([call, keepalive, signal]) => [call, keepalive, signal])).toEqual([
      ["PUT /api/profile/check-runs/a%20run/resume", true, true],
      ["PUT /api/profile/check-runs/a%20run/resume", false, true],
      ["PUT /api/profile/check-runs/a%20run/resume", false, true],
      ["POST /api/profile/submissions", true, true],
      ["POST /api/profile/writes", true, true],
    ]);
    expect(saves[0]![3]).toEqual({ baseSeq: 1, resume: { position: 1, draft: "7" } });
    expect(saves[3]![3]).toEqual({ deliveryId: "d", submissionId: "s", originalText: "8" });
  });
});
