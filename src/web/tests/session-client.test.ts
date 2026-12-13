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

  it("fetches one new token after a 401, but none after a sign-in that does not match", async () => {
    let code = "no-match";
    const calls = serve((call) => (call.startsWith("GET") ? { status: 200, body: { profiles: "available", signedIn: false, csrf: "token" } } : { status: 401, body: { code } }));
    const api = await client();

    await expect(api.signIn("MKX-7K3P9QXD", "wrong", false)).rejects.toMatchObject({ code: "no-match" });
    await settle();
    expect(calls).toHaveLength(2);

    code = "signed-out";
    await expect(api.signOut()).rejects.toMatchObject({ code: "signed-out" });
    await settle();
    expect(calls.slice(2)).toEqual(["DELETE /api/session token", "GET /api/session"]);
  });
});
