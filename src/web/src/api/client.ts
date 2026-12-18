import {
  ApiError,
  type AnswerDto,
  type CheckDto,
  type EqualFractionsExplorerDto,
  type FractionExplorerDto,
  type PercentBarExplorerDto,
  type PercentExplorerDto,
  type RectangleExplorerDto,
  type SquareExplorerDto,
  type Identity,
  type ImportResultDto,
  type InstanceDto,
  type LessonContentDto,
  type LessonDetail,
  type LessonSummary,
  type PoolDto,
  type PracticeApi,
  type ProfileRecordDto,
  type ProfileSettingsDto,
  type SessionDto,
  type SetupAcceptedDto,
  type SetupConfirmedDto,
  type SetupOfferDto,
  type SignInResultDto,
  type SkillDto,
  type StepDto,
  type StepKind,
  type NumberLineExplorerDto,
  type TenFrameExplorerDto,
  type BalanceExplorerDto,
  type SharingExplorerDto,
  type TwoStepExplorerDto,
  type BothSidesExplorerDto,
  type ValidationResponse,
  type VisualStepsDto,
  type WorkExport,
} from "./types";

const NO_SEED = "-";

/** The anti-forgery header (specs/007 R4). */
export const CSRF_HEADER = "X-MathKX-CSRF";

/** The anti-forgery token from the last `GET /api/session`, in memory only: never stored, never in a URL. */
let csrfToken: string | null = null;
/** Whose session that token belongs to; null when nobody was signed in. */
let csrfLearner: string | null = null;

/** `empty`: a success has no body, whatever its status. Elsewhere a missing body is a failure, as a 204 is the only answer without one. */
interface Call extends RequestInit {
  empty?: boolean;
  /** Gives the body as it was written. */
  text?: boolean;
}
const EMPTY: Call = { empty: true };

/** `renewOn401` is false for the session call itself, which would otherwise ask for itself again without end. */
async function request<T>(input: string, { empty = false, text = false, ...init }: Call = {}, renewOn401 = true): Promise<T> {
  let response: Response;
  try {
    response = await fetch(input, { ...init, headers: { accept: "application/json", ...(init.headers ?? {}) } });
  } catch (error) {
    throw new ApiError(0, "unreachable", error instanceof Error ? error.message : String(error));
  }
  if (!response.ok) {
    let code = "error";
    let detail = response.statusText;
    let extensions: Record<string, unknown> = {};
    try {
      const problem = (await response.json()) as { code?: string; detail?: string; title?: string } & Record<string, unknown>;
      const { code: problemCode, detail: problemDetail, title, type: _type, status: _status, instance: _instance, ...rest } = problem;
      code = problemCode ?? title ?? code;
      detail = problemDetail ?? detail;
      extensions = rest;
    } catch {
      // not a problem-details body
    }
    // The session ended on the server: the token belonged to it, so fetch one for the identity now in force.
    if (renewOn401 && response.status === 401 && code !== "no-match") void renewToken();
    throw new ApiError(response.status, code, detail, extensions);
  }
  if (empty || response.status === 204) return undefined as T;
  return (await (text ? response.text() : response.json())) as T;
}

/** `GET /api/session`, keeping its anti-forgery token for the next state-changing calls. `signal` gives up waiting. */
export async function refreshSession(signal?: AbortSignal | null): Promise<SessionDto> {
  const session = await request<SessionDto>("/api/session", signal ? { signal } : undefined, false);
  csrfToken = session.csrf ?? null;
  csrfLearner = (session.signedIn && session.learnerId) || null;
  return session;
}

/**
 * Fetches the token for the identity now in force, after a sign-in, a confirmation, or a sign-out. If that fails, the
 * old token is dropped, and the next state-changing call fetches one first.
 */
async function renewToken(): Promise<void> {
  try {
    await refreshSession();
  } catch {
    csrfToken = null;
  }
}

/** A state-changing profile call: JSON, with the anti-forgery header, fetching a token first when there is none. */
async function send<T>(method: "POST" | "PUT" | "DELETE", input: string, body?: unknown, init?: Call): Promise<T> {
  if (csrfToken === null) await refreshSession(init?.signal); // within the call's own deadline
  return request<T>(input, {
    ...init,
    method,
    headers: { "content-type": "application/json", [CSRF_HEADER]: csrfToken ?? "" },
    ...(body === undefined ? {} : { body: JSON.stringify(body) }),
  });
}

/**
 * As `send`, but only in this learner's session. Another tab can have signed in someone else, and a token fetched since
 * then is valid for them: without this, a change to one profile could be made to another.
 */
async function sendAs<T>(learnerId: string, method: "POST" | "PUT" | "DELETE", input: string, body?: unknown, init?: Call): Promise<T> {
  if (csrfToken === null || csrfLearner !== learnerId) await refreshSession(init?.signal); // a save waits no longer for it
  if (csrfLearner === null) throw new ApiError(401, "signed-out", "Signed out.");
  if (csrfLearner !== learnerId) throw new ApiError(400, "csrf", "Another learner is signed in.");
  return send<T>(method, input, body, init);
}

/** Browsers refuse a `keepalive` body over 64 KiB, counted in bytes. */
const KEEPALIVE_LIMIT = 60_000;
/** A save that has had no answer by then is tried again (specs/007 R11). */
const SAVE_TIMEOUT_MS = 20_000;

/** An import can be 2 MiB, on a slow line. */
const IMPORT_TIMEOUT_MS = 120_000;

/** A change to the record. `keepalive` lets it outlive the page, so the last one before leaving is saved too. */
const save = <T>(learnerId: string, method: "POST" | "PUT", input: string, body: unknown): Promise<T> =>
  sendAs<T>(learnerId, method, input, body, { keepalive: new TextEncoder().encode(JSON.stringify(body)).length < KEEPALIVE_LIMIT, signal: AbortSignal.timeout(SAVE_TIMEOUT_MS) });

const seedSegment = (identity: Identity) => identity.seed ?? NO_SEED;

/** The real client. No retries: a retry of a validation would duplicate a submission; the store and its queue decide. */
export const practiceApi: PracticeApi = {
  getLessons: () => request<LessonSummary[]>("/api/lessons"),
  getLesson: (id) => request<LessonDetail>(`/api/lessons/${encodeURIComponent(id)}`),
  getSkills: () => request<SkillDto[]>("/api/skills"),
  getSkill: (id) => request<SkillDto>(`/api/skills/${encodeURIComponent(id)}`),
  getInstance: (definitionId, version, seed) =>
    request<InstanceDto>(`/api/instances/${encodeURIComponent(definitionId)}/${version}/${seed ?? NO_SEED}`),
  getPool: (definitionId, version) => request<PoolDto>(`/api/definitions/${encodeURIComponent(definitionId)}/${version}/pool`),
  getStep: (identity, kind: StepKind, index) =>
    request<StepDto>(`/api/instances/${encodeURIComponent(identity.definitionId)}/${identity.version}/${seedSegment(identity)}/steps/${kind}/${index}`),
  validate: (identity, originalText, submissionId, kind) =>
    request<ValidationResponse>("/api/validations", {
      method: "POST",
      headers: { "content-type": "application/json" },
      body: JSON.stringify({ identity, artifact: { kind, originalText }, submissionId }),
    }),
  getLessonContent: (id, lang) => request<LessonContentDto>(`/api/lessons/${encodeURIComponent(id)}/content/${encodeURIComponent(lang)}`),
  getVisualSteps: (type, a, b, c, d) => request<VisualStepsDto>(`/api/visuals/${encodeURIComponent(type)}?a=${a}&b=${b}${c === undefined ? "" : `&c=${c}`}${d === undefined ? "" : `&d=${d}`}`),
  getFractionExplorer: (parts) => request<FractionExplorerDto>(`/api/visuals/fraction-explorer?parts=${parts}`),
  getEqualFractionsExplorer: (a, b) => request<EqualFractionsExplorerDto>(`/api/visuals/equal-fractions-explorer?a=${a}&b=${b}`),
  getPercentExplorer: (coloured) => request<PercentExplorerDto>(`/api/visuals/percent-explorer?coloured=${coloured}`),
  getPercentBarExplorer: (whole) => request<PercentBarExplorerDto>(`/api/visuals/percent-bar-explorer?whole=${whole}`),
  getRectangleExplorer: (measure, width, height) => request<RectangleExplorerDto>(`/api/visuals/${measure}-explorer?width=${width}&height=${height}`),
  getSquareExplorer: (side) => request<SquareExplorerDto>(`/api/visuals/square-explorer?side=${side}`),
  getTenFrameExplorer: () => request<TenFrameExplorerDto>("/api/visuals/ten-frame-explorer"),
  getNumberLineExplorer: (start) => request<NumberLineExplorerDto>(`/api/visuals/number-line-explorer?start=${start}`),
  getBalanceExplorer: (a, b) => request<BalanceExplorerDto>(`/api/visuals/balance-explorer?a=${a}&b=${b}`),
  getSharingExplorer: (a, b) => request<SharingExplorerDto>(`/api/visuals/balance-sharing-explorer?a=${a}&b=${b}`),
  getTwoStepExplorer: (a, c, b) => request<TwoStepExplorerDto>(`/api/visuals/balance-two-step-explorer?a=${a}&c=${c}&b=${b}`),
  getBothSidesExplorer: (a, c, d, b) => request<BothSidesExplorerDto>(`/api/visuals/balance-both-sides-explorer?a=${a}&c=${c}&d=${d}&b=${b}`),
  getChecks: () => request<CheckDto[]>("/api/checks"),
  getCheck: (id, version) => request<CheckDto>(`/api/checks/${encodeURIComponent(id)}/${version}`),
  getAnswer: (identity) =>
    request<AnswerDto>(`/api/instances/${encodeURIComponent(identity.definitionId)}/${identity.version}/${seedSegment(identity)}/answer`),
  getSession: () => refreshSession(),
  startSetup: () => send<SetupOfferDto>("POST", "/api/setups"),
  setPassword: (offer, password) => send<SetupAcceptedDto>("POST", "/api/setups/password", { offer, password }),
  async confirmSetup(setupToken, keep, guestRecord) {
    const confirmed = await send<SetupConfirmedDto>("POST", "/api/setups/confirm", { setupToken, keep, guestRecord }, { signal: AbortSignal.timeout(IMPORT_TIMEOUT_MS) });
    await renewToken(); // the token belongs to the identity that fetched it (R4)
    return confirmed;
  },
  async signIn(learnerId, password, keep) {
    const result = await send<SignInResultDto>("POST", "/api/session", { learnerId, password, keep });
    await renewToken();
    return result;
  },
  async signOut(learnerId) {
    await sendAs<void>(learnerId, "DELETE", "/api/session");
    await renewToken();
  },
  async resetByCode(learnerId, recoveryCode, newPassword, language) {
    await send<void>("POST", "/api/recovery/code", { learnerId, recoveryCode, newPassword, language });
    await renewToken(); // this browser's session may have been one of those that ended
  },
  async sendResetCode(learnerId, language) {
    await send<void>("POST", "/api/recovery/email-code", { learnerId, language }, EMPTY);
  },
  async resetByEmail(learnerId, emailCode, newPassword, language) {
    await send<void>("POST", "/api/recovery/email", { learnerId, emailCode, newPassword, language });
    await renewToken(); // as above
  },
  async sendForgottenIds(address, language) {
    await send<void>("POST", "/api/recovery/forgotten-id", { address, language }, EMPTY);
  },
  getSettings: () => request<ProfileSettingsDto>("/api/profile/settings"),
  changePassword: (learnerId, currentPassword, newPassword) => sendAs<void>(learnerId, "POST", "/api/profile/password", { currentPassword, newPassword }),
  newRecoveryCodes: (learnerId, password) => sendAs<{ recoveryCodes: string[] }>(learnerId, "POST", "/api/profile/recovery-codes", { password }),
  requestEmail: (learnerId, address, language) => sendAs<void>(learnerId, "POST", "/api/profile/email", { address, language }, EMPTY),
  verifyEmail: (learnerId, code) => sendAs<void>(learnerId, "POST", "/api/profile/email/verify", { code }, EMPTY),
  cancelPendingEmail: (learnerId) => sendAs<void>(learnerId, "DELETE", "/api/profile/email/pending"),
  removeEmail: (learnerId) => sendAs<void>(learnerId, "DELETE", "/api/profile/email"),
  async endAllSessions(learnerId) {
    await sendAs<void>(learnerId, "POST", "/api/profile/sessions/end-all");
    await renewToken();
  },
  async getExport(learnerId) {
    const text = await request<string>("/api/profile/export", { text: true });
    const file = JSON.parse(text) as Pick<WorkExport, "exportedAt"> & { learnerId: string };
    if (file.learnerId !== learnerId) throw new ApiError(400, "csrf", "Another learner is signed in.");
    return { exportedAt: file.exportedAt, text };
  },
  async deleteProfile(learnerId, password) {
    await sendAs<void>(learnerId, "POST", "/api/profile/deletion", { password });
    await renewToken();
  },
  async getRecord(learnerId) {
    const record = await request<ProfileRecordDto>("/api/profile/record");
    if (record.learnerId !== learnerId) {
      csrfToken = null; // it was this learner's, so signing in again fetches one for the session now in force
      throw new ApiError(401, "signed-out", "Another learner is signed in.");
    }
    return record;
  },
  importGuest: (learnerId, writeId, guestRecord) => sendAs<ImportResultDto>(learnerId, "POST", "/api/profile/imports", { writeId, guestRecord }, { signal: AbortSignal.timeout(IMPORT_TIMEOUT_MS) }),
  async sendWrites(learnerId, writes) {
    await save<{ applied: string[] }>(learnerId, "POST", "/api/profile/writes", { writes });
  },
  submitAnswer: (learnerId, deliveryId, submissionId, originalText) => save<ValidationResponse>(learnerId, "POST", "/api/profile/submissions", { deliveryId, submissionId, originalText }),
  savePracticeState: (learnerId, baseSeq, state, upToSeq) => save<{ seq: number }>(learnerId, "PUT", "/api/profile/practice-state", { baseSeq, upToSeq, state }),
  saveCheckResume: (learnerId, runId, baseSeq, resume, upToSeq) => save<{ seq: number }>(learnerId, "PUT", `/api/profile/check-runs/${encodeURIComponent(runId)}/resume`, { baseSeq, upToSeq, resume }),
};

/** A fresh seed from the platform's cryptographic source: seed selection, not generation; never a secret. */
export function newSeed(): string {
  const bytes = new Uint8Array(8);
  crypto.getRandomValues(bytes);
  let value = 0n;
  for (const byte of bytes) value = (value << 8n) | BigInt(byte);
  return value.toString(10);
}
