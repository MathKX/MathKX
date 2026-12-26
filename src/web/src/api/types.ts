// Shapes of the practice service (specs/002 contracts/api.md). No sum anywhere except a correct
// validation result, a revealing step, and the check summary's answer (specs/006).
import type { CheckResume, CheckRun } from "../state/checks";
import type { Delivery } from "../state/observations";
import type { PersistedState } from "../state/store";
import type { Write } from "../state/writes";

export interface NamedVersion {
  name: string;
  version: number;
}

export interface Identity {
  definitionId: string;
  version: number;
  seed?: string;
}

/** How a question asks for its answer (specs/009 FR-003, specs/010): a + b = ?, x + a = b, or ax = b. The integer
 * forms ask a + b and a − b with numbers that may be negative (specs/015). The fraction forms ask which fraction a picture
 * shows, a/b = ?/c, and a/c + b/c or a/c − b/c (specs/016). The last four ask for a/b of c, the percentage a grid shows,
 * a/b = ? %, and a % of b (specs/017). The figure forms ask for the perimeter or the area of a rectangle on a grid or
 * with its sides in cm, and of an L-shape on a grid (specs/018). The last five ask for a², a^b, √a, and the hypotenuse
 * or a leg of a right triangle (specs/019). The last three ask how many there are in a groups of b, a · b, and a : b
 * (specs/020). signed-product and signed-quotient ask a · b and a : b with a negative number (specs/021). */
export type QuestionForm = "addition" | "unknown-addend" | "unknown-factor" | "two-step" | "both-sides" | "missing-part" | "integer-sum" | "integer-difference" | "fraction-part" | "fraction-point" | "equal-fraction" | "fraction-sum" | "fraction-difference" | "fraction-of" | "hundred-grid" | "fraction-percent" | "percent-of" | "grid-perimeter" | "side-perimeter" | "grid-area" | "side-area" | "l-area" | "l-perimeter" | "square-number" | "power" | "square-root" | "hypotenuse" | "leg" | "groups-of" | "times" | "quotient" | "signed-product" | "signed-quotient" | "unlike-fraction-sum" | "unlike-fraction-difference" | "fraction-product" | "fraction-quotient" | "decimal-sum" | "decimal-difference" | "decimal-product" | "decimal-quotient" | "decimal-shift" | "place-quotient" | "decimal-round" | "fraction-decimal" | "decimal-fraction" | "mixed-fraction" | "fraction-mixed" | "simplify-fraction" | "fraction-times" | "fraction-share" | "whole-by-fraction" | "signed-equation" | "plus-times" | "minus-times" | "brackets-times" | "common-factor" | "common-multiple" | "round" | "place-value" | "length-unit" | "time-unit" | "volume-unit" | "mass-unit" | "missing-angle" | "mean" | "cuboid-volume" | "cuboid-surface" | "triangle-area" | "parallelogram-area" | "trapezoid-area" | "circle-circumference" | "pyramid-volume" | "area-unit" | "line-zero" | "speed-unit" | "polygon-angles" | "expected-count" | "long-product" | "similar-triangles" | "two-digit-quotient" | "division-remainder" | "two-digit-product" | "two-digit-difference" | "two-digit-sum" | "take-away" | "equation-pair" | "repeated-growth" | "growth-factor" | "factor-out" | "expand-brackets" | "like-terms" | "standard-form" | "power-rule" | "combinations" | "simple-interest" | "map-scale" | "travel-speed" | "travel-time" | "cylinder-volume" | "circle-diameter" | "circle-area" | "substitution" | "unit-rate" | "ratio-share" | "discount" | "markup" | "distance" | "slope" | "intercept" | "range" | "sequence" | "median" | "find-percent" | "probability" | "percent-whole" | "cut-percent" | "rise-percent" | "perimeter-side" | "area-side" | "box-height" | "mean-missing";

/** How an answer is written: a whole number, a fraction such as 3/4 (specs/016 FR-002), a decimal such as 1.25 (specs/061 FR-003), or a mixed number such as 2 3/4 (specs/071 FR-003). */
export type AnswerKind = "integer" | "fraction" | "decimal" | "mixed";

export interface InstanceDto {
  identity: Identity;
  skill: string;
  a: number;
  b: number;
  /** The third number of ax + c = b (specs/011) and ax + c = dx + b (specs/012); absent for every other form. */
  c?: number;
  /** The boxes on the right of ax + c = dx + b (specs/012); absent for every other form. */
  d?: number;
  prompt: string;
  /** Absent on instances stored before spec 009, which are all addition. */
  form?: QuestionForm;
  representations: { help: string[]; explanation: string[] };
  generator?: NamedVersion;
  validator: NamedVersion;
  /** Lessons whose practice lists this definition, with whether each shows this instance's answer (specs/003).
   * Absent on instances stored before spec 003; never carries the sum. */
  lessons?: LessonDisclosure[];
}

export interface LessonDisclosure {
  id: string;
  discloses: boolean;
}

export type ValidationStatus = "correct" | "incorrect" | "invalid-response" | "partially-correct" | "review-needed";

export interface ValidationResponse {
  status: ValidationStatus;
  code: string;
  values: Record<string, number | string>;
  validator: NamedVersion;
  submissionId?: string;
}

export type StepKind = "help" | "explanation";

export interface StepDto {
  kind: StepKind;
  representation: string;
  index: number;
  count: number;
  reveals: boolean;
  visual: Record<string, unknown>;
  text: { code: string; values: Record<string, number | string> };
}

export interface Localized {
  nb: string;
  en: string;
}

export interface PracticeEntry {
  definition: string;
  version: number;
  skill: string;
}

export interface LessonSummary {
  id: string;
  version: number;
  status: string;
  skills: string[];
  titles: Localized;
  practice: PracticeEntry[];
  /** The area it is listed under (specs/105); the list comes in the areas' order, and each area's own. */
  area: { id: string; name: Localized };
}

export interface LessonDetail extends Omit<LessonSummary, "area"> {
  objectives: Localized;
  visuals: string[];
  translations: Localized;
}

/** A lesson translation as authored, front matter included (specs/003 contracts/api.md). */
export interface LessonContentDto {
  id: string;
  version: number;
  language: string;
  markdown: string;
}

/** Steps for a lesson visual with authored values; the last step shows the total (lesson content, not an instance). */
export interface VisualStepsDto {
  type: string;
  a: number;
  b: number;
  /** Only for the stepped fraction visuals (specs/016), a fraction of a number (specs/017), and an L-shape (specs/018). */
  c?: number;
  /** Only for an L-shape (specs/018). */
  d?: number;
  steps: StepDto[];
}

/** The fraction explorer (specs/016): how many equal parts it starts with, and the fewest and most it can have. */
export interface FractionExplorerDto {
  type: "fraction-explorer";
  parts: number;
  min: number;
  max: number;
}

/** The equal-fractions explorer (specs/016): every fraction that a/b gives when each part is cut into more pieces. */
export interface EqualFractionsExplorerDto {
  type: "equal-fractions-explorer";
  a: number;
  b: number;
  states: { pieces: number; numerator: number; denominator: number }[];
}

/** The percent explorer (specs/017): how many of the squares are coloured at the start. */
export interface PercentExplorerDto {
  type: "percent-explorer";
  coloured: number;
  squares: number;
}

/** The percent-bar explorer (specs/017): the whole number, and how much every 10 % of it is. */
export interface PercentBarExplorerDto {
  type: "percent-bar-explorer";
  whole: number;
  states: { percent: number; value: number }[];
}

/** The perimeter or area explorer (specs/018): the rectangle it starts with, and every rectangle it can make. */
export interface RectangleExplorerDto {
  type: "perimeter-explorer" | "area-explorer" | "times-explorer";
  width: number;
  height: number;
  states: { width: number; height: number; perimeter: number; area: number }[];
}

/** The square explorer (specs/019): the side it starts with, and every square it can make with its area. */
export interface SquareExplorerDto {
  type: "square-explorer";
  side: number;
  states: { side: number; square: number }[];
}

export interface TenFrameExplorerDto {
  type: "ten-frame-explorer";
  states: { filled: number; partner: number }[];
}

/** The number-line explorer (specs/015): every place from left to right, and how far it is from the start. */
export interface NumberLineExplorerDto {
  type: "number-line-explorer";
  start: number;
  states: { position: number; steps: number; direction: "left" | "right" | "none" }[];
}

export type BalanceTilt = "balanced" | "left-down" | "right-down";

/** One balance explorer state (specs/008): unit weights left on each pan, the tilt, and whether x stands alone and level. */
export interface BalanceState {
  left: number;
  right: number;
  tilt: BalanceTilt;
  solved: boolean;
}

/** One sharing explorer state (specs/010): weights in each group, weights not shared yet, kept, and solved. */
export interface SharingState {
  each: number;
  loose: number;
  kept: boolean;
  solved: boolean;
}

/** One two-step explorer state (specs/011): loose weights beside the boxes, weights on the right, weights in each group, weights not shared yet, kept, and solved. */
export interface TwoStepState {
  left: number;
  right: number;
  each: number;
  loose: number;
  kept: boolean;
  solved: boolean;
}

/** One both-sides explorer state (specs/012): boxes on each pan, loose weights on the left, weights on the right, weights in each group, weights not shared yet, kept, and solved. */
export interface BothSidesState {
  leftBoxes: number;
  rightBoxes: number;
  left: number;
  right: number;
  each: number;
  loose: number;
  kept: boolean;
  solved: boolean;
}

export interface BothSidesExplorerDto {
  type: "balance-both-sides-explorer";
  a: number;
  c: number;
  d: number;
  b: number;
  /** The boxes that stay on the left once the boxes on the right are off: the number of groups. */
  groups: number;
  /** The weight of each side once x is found, for the check. */
  sides: number;
  states: BothSidesState[];
}

export interface TwoStepExplorerDto {
  type: "balance-two-step-explorer";
  a: number;
  c: number;
  b: number;
  states: TwoStepState[];
}

export interface SharingExplorerDto {
  type: "balance-sharing-explorer";
  a: number;
  b: number;
  states: SharingState[];
}

export interface BalanceExplorerDto {
  type: "balance-explorer";
  a: number;
  b: number;
  states: BalanceState[];
}

export interface LadderEntry {
  definition: string;
  version: number;
  description: Localized;
}

export interface SkillDto {
  id: string;
  /** The learner-facing name; never shown as or compared like an ID (specs/004). */
  name: Localized;
  prerequisites: string[];
  ladder: LadderEntry[];
  /** Keys (`id@version`) of every definition of this skill, ladder or not. */
  definitions: string[];
}

/** A variation's pool (specs/005 contracts/pool.md): every question with the smallest seed giving it; never a sum. */
export interface PoolDto {
  definition: string;
  version: number;
  /** In the generator's canonical order; `seed` is null for a fixed task. */
  questions: { seed: string | null; a: number; b: number; c?: number; d?: number }[];
}

/** One question of a self-check (specs/006 contracts/api.md): an identity, never operands. `seed` is absent for a fixed task. */
export interface CheckQuestionDto {
  definition: string;
  version: number;
  seed?: string;
}

/** A self-check: its skill, title and scope per language, and its questions in order; never a sum. */
export interface CheckDto {
  id: string;
  version: number;
  skill: string;
  title: Localized;
  scope: Localized;
  questions: CheckQuestionDto[];
}

/** The answer to one question and the operands it belongs to; requested only by the check summary (specs/006). */
export interface AnswerDto {
  identity: Identity;
  a: number;
  b: number;
  c?: number;
  d?: number;
  /** The question's form, so a check's summary can write a question its run never reached (specs/013 FR-002). */
  form?: QuestionForm;
  answer: { kind: AnswerKind; value: number; /** Not for a whole number. */ denominator?: number; /** Only for a mixed number, before its fraction (specs/071). */ wholes?: number };
}

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly code: string,
    message: string,
    /** The problem's other members, such as the new offer with `id-taken`. */
    public readonly extensions: Record<string, unknown> = {},
  ) {
    super(message);
    this.name = "ApiError";
  }
}

/** `GET /api/session` (specs/007 contracts/api.md "Session"). */
export interface SessionDto {
  profiles: "available" | "unavailable";
  signedIn: boolean;
  learnerId?: string;
  kept?: boolean;
  /** The anti-forgery token for this identity; absent when profiles are unavailable. */
  csrf?: string;
  /** Whether a profile can have a recovery address here; absent when profiles are unavailable. Without it, the service has no email route. */
  emailOffered?: boolean;
}

/** Step 1 of setup: the ID the learner will get, and the offer that holds it. */
export interface SetupOfferDto {
  offer: string;
  learnerId: string;
}

/** An accepted password: the pending setup's token and its ten recovery codes, shown once. */
export interface SetupAcceptedDto {
  setupToken: string;
  recoveryCodes: string[];
}

/** The profile that a confirmed setup made, and what became of the guest work sent with it. */
export interface SetupConfirmedDto {
  learnerId: string;
  import: ImportResultDto;
}

export interface SignInResultDto {
  learnerId: string;
  /** The sign-in cancelled a deletion that was asked for (FR-031). */
  cancelledDeletion: boolean;
}

/** `GET /api/profile/settings` (specs/007 contracts/api.md "Settings"). */
export interface ProfileSettingsDto {
  learnerId: string;
  /** The recovery address, and one that waits for its code; each only when there is one (FR-018). */
  email: { verified?: string | null; pending?: string | null };
  /** The signed-in devices: how many, and when each was last used, the latest first (FR-012). */
  devices: { count: number; lastUsed: string[] };
}

/** "Download my work" (`GET /api/profile/export`): the file as the service wrote it, and when. */
export interface WorkExport {
  exportedAt: string;
  text: string;
}

/**
 * A forgotten password, and a signed-in learner's password, recovery codes, and devices (specs/007 US3, US5). A wrong code
 * or password rejects with `no-match` (400), and too many guesses at either with `too-many-tries` (429).
 */
export interface AccountApi {
  /** Sets a new password with the ID and a recovery code, and ends every session. Also rejects with `too-short` or `too-common`. */
  resetByCode(learnerId: string, recoveryCode: string, newPassword: string, language: string): Promise<void>;
  /** Sends a reset code to the profile's verified address, if it has one. The answer never says whether it did (FR-014). */
  sendResetCode(learnerId: string, language: string): Promise<void>;
  /** As `resetByCode`, with a code sent by email. Also rejects with `code-expired` (400), and then takes a new code. */
  resetByEmail(learnerId: string, emailCode: string, newPassword: string, language: string): Promise<void>;
  /** Sends the IDs of the profiles with this address to it, if there are any. The answer never says whether it did (FR-015). */
  sendForgottenIds(address: string, language: string): Promise<void>;
  getSettings(): Promise<ProfileSettingsDto>;
  // The calls below name the learner they are for. When this browser's session is now another learner's, nothing is sent,
  // and they reject with `csrf` (400), or with `signed-out` (401) when nobody is signed in.
  /** Ends every other session and keeps this one. Also rejects with `too-short` or `too-common`. */
  changePassword(learnerId: string, currentPassword: string, newPassword: string): Promise<void>;
  /** Ten new codes, shown once; every earlier one stops working. */
  newRecoveryCodes(learnerId: string, password: string): Promise<{ recoveryCodes: string[] }>;
  /**
   * Sends a code to a new recovery address, which waits until the code is typed. Rejects with `invalid-email` (400), or
   * with `too-many-tries` (429) when too many codes were sent in the last hour.
   */
  requestEmail(learnerId: string, address: string, language: string): Promise<void>;
  /** The waiting address becomes the recovery address. Rejects with `no-match`, or with `code-expired` when it takes a new code. */
  verifyEmail(learnerId: string, code: string): Promise<void>;
  /** Forgets the waiting address, and keeps the recovery address. */
  cancelPendingEmail(learnerId: string): Promise<void>;
  /** Forgets both addresses. */
  removeEmail(learnerId: string): Promise<void>;
  /** Ends every session, this one included. */
  endAllSessions(learnerId: string): Promise<void>;
  /** This learner's whole record as a file. Rejects with `csrf` when the session is another learner's. */
  getExport(learnerId: string): Promise<WorkExport>;
  /** Ends every session, and deletes the profile in 7 days unless the learner signs in again (FR-031). */
  deleteProfile(learnerId: string, password: string): Promise<void>;
}

/**
 * Profiles' session and setup calls (specs/007). Each state-changing call sends the anti-forgery header, and after a
 * sign-in, a confirmation, or a sign-out the client fetches the session again for the new identity's token (R4).
 */
export interface SessionApi {
  getSession(): Promise<SessionDto>;
  startSetup(): Promise<SetupOfferDto>;
  /** Rejects with `too-short` or `too-common` (400), `setup-expired` (404), or `id-taken` (409, a new offer in `extensions`). */
  setPassword(offer: string, password: string): Promise<SetupAcceptedDto>;
  /**
   * Creates the profile, adds the guest work, and signs in, all together or not at all. Rejects with `setup-expired`
   * (404), or with `import-too-large` (413) or `invalid-write` (422) for the guest work; it can then be sent again without.
   */
  confirmSetup(setupToken: string, keep: boolean, guestRecord?: GuestRecordDto): Promise<SetupConfirmedDto>;
  /** Rejects with `no-match` (401) or `too-many-tries` (429). */
  signIn(learnerId: string, password: string, keep: boolean): Promise<SignInResultDto>;
  /** Signs out this learner and nobody else, as the account calls do. */
  signOut(learnerId: string): Promise<void>;
}

/** The longest text the service keeps as an answer or a draft; only an accidental paste is longer. */
export const MAX_ANSWER_LENGTH = 1000;

/** Which panels are open, how far they had come, and the typed draft. */
export interface ScreenDto {
  draft: string;
  helpOpen: boolean;
  helpStep: number;
  explanationOpen: boolean;
  explanationStep: number;
}

interface DefinitionDto {
  definition: string;
  version: number;
}

interface FinishedQuestionDto {
  id: string;
  repeat: "requested" | "chance" | null;
}

/** The parts of practice's resume state that are the same in the record and in a save. */
interface PracticeScreenDto<Q extends FinishedQuestionDto> extends ScreenDto {
  skillId: string | null;
  currentDeliveryId: string | null;
  resumable: ({ deliveryId: string } & ScreenDto) | null;
  /** A finished question's outcome is derived, never sent (R11). */
  session: { current: string[]; last: { finishedAt: string; questions: Q[] } | null };
}

interface PracticeLadderDto {
  current: DefinitionDto | null;
  pending: (DefinitionDto & { request: "easier" | "harder" }) | null;
}

/** Practice's resume state as saved (specs/007 contracts/api.md "The resume states"): no outcome and no result. */
export interface PracticeStateDto extends PracticeScreenDto<FinishedQuestionDto> {
  ladder: PracticeLadderDto;
  shownSubmissionId: string | null;
}

/** A check run's resume state: the question at `position`, which must be the run's current one. */
export interface CheckResumeDto extends ScreenDto {
  position: number;
  shownSubmissionId: string | null;
}

export interface ProfileRunDto extends Omit<CheckRun, "resume"> {
  resume: (Omit<CheckResume, "result"> & { shownResult: ValidationResponse | null }) | null;
  resumeSeq: number;
}

/** `GET /api/profile/record`: the guest record's shape, with the numbers the next saves are made on. */
export interface ProfileRecordDto extends PracticeScreenDto<FinishedQuestionDto & { /** How many events the question had at the finish, by the service's count. */ events: number }> {
  /** Whose record it is. */
  learnerId: string;
  practiceStateSeq: number;
  ladder: PracticeLadderDto & { entries: LadderEntry[] };
  shownResult: ValidationResponse | null;
  deliveries: Delivery[];
  lessonViews: { lessonId: string; language: "nb" | "en"; at: string }[];
  checkRuns: ProfileRunDto[];
}

/** A browser's guest record as an import sends it (specs/007 R12): what the service reads of it. */
export type GuestRecordDto = Pick<
  PersistedState,
  | "skillId"
  | "currentDeliveryId"
  | "draft"
  | "helpOpen"
  | "helpStep"
  | "explanationOpen"
  | "explanationStep"
  | "result"
  | "resumable"
  | "session"
  | "deliveries"
  | "lessonViews"
  | "checkRuns"
> & { ladder: Pick<PersistedState["ladder"], "current" | "pending"> };

/** How many questions, checks, and lesson views were added to the profile, and how many could not be. */
export interface ImportResultDto {
  added: number;
  leftOut: number;
}

/**
 * The signed-in learner's record (specs/007 contracts/api.md "The record"). Each call rejects with 401 `signed-out`, and
 * names the learner it is for: in another learner's session nothing is sent or given, as for the account calls.
 */
export interface RecordApi {
  getRecord(learnerId: string): Promise<ProfileRecordDto>;
  /** Adds guest work; the same `writeId` again gives the first answer. Rejects with `import-too-large` (413). */
  importGuest(learnerId: string, writeId: string, guestRecord: GuestRecordDto): Promise<ImportResultDto>;
  /** Rejects with 422 and the refused write's `writeId` in `extensions`; nothing in the batch was then applied. */
  sendWrites(learnerId: string, writes: Write[]): Promise<void>;
  /** Judges and records an answer in one request; the same `submissionId` again gives the stored result. */
  submitAnswer(learnerId: string, deliveryId: string, submissionId: string, originalText: string): Promise<ValidationResponse>;
  /**
   * Both saves reject with 409 `stale-state`, the stored number in `extensions.seq`, when `baseSeq` is not that number.
   * With `upToSeq`, any number from `baseSeq` to it will do: the last save of a page that closes before it knows which.
   */
  savePracticeState(learnerId: string, baseSeq: number, state: PracticeStateDto, upToSeq?: number): Promise<{ seq: number }>;
  saveCheckResume(learnerId: string, runId: string, baseSeq: number, resume: CheckResumeDto, upToSeq?: number): Promise<{ seq: number }>;
}

/** The calls the learner app makes; a test can substitute a fake. */
export interface PracticeApi extends SessionApi, AccountApi, RecordApi {
  getLessons(): Promise<LessonSummary[]>;
  getLesson(id: string): Promise<LessonDetail>;
  getSkills(): Promise<SkillDto[]>;
  getSkill(id: string): Promise<SkillDto>;
  getInstance(definitionId: string, version: number, seed: string | null): Promise<InstanceDto>;
  getPool(definitionId: string, version: number): Promise<PoolDto>;
  getStep(identity: Identity, kind: StepKind, index: number): Promise<StepDto>;
  validate(identity: Identity, originalText: string, submissionId: string, kind: AnswerKind): Promise<ValidationResponse>;
  getLessonContent(id: string, lang: string): Promise<LessonContentDto>;
  getVisualSteps(type: string, a: number, b: number, c?: number, d?: number): Promise<VisualStepsDto>;
  getFractionExplorer(parts: number): Promise<FractionExplorerDto>;
  getEqualFractionsExplorer(a: number, b: number): Promise<EqualFractionsExplorerDto>;
  getPercentExplorer(coloured: number): Promise<PercentExplorerDto>;
  getPercentBarExplorer(whole: number): Promise<PercentBarExplorerDto>;
  getRectangleExplorer(measure: "perimeter" | "area" | "times", width: number, height: number): Promise<RectangleExplorerDto>;
  getSquareExplorer(side: number): Promise<SquareExplorerDto>;
  getTenFrameExplorer(): Promise<TenFrameExplorerDto>;
  getNumberLineExplorer(start: number): Promise<NumberLineExplorerDto>;
  getBalanceExplorer(a: number, b: number): Promise<BalanceExplorerDto>;
  getSharingExplorer(a: number, b: number): Promise<SharingExplorerDto>;
  getTwoStepExplorer(a: number, c: number, b: number): Promise<TwoStepExplorerDto>;
  getBothSidesExplorer(a: number, c: number, d: number, b: number): Promise<BothSidesExplorerDto>;
  /** The newest version of every check, by ID (specs/006). */
  getChecks(): Promise<CheckDto[]>;
  getCheck(id: string, version: number): Promise<CheckDto>;
  /** Only the check summary calls this, and only after the check. */
  getAnswer(identity: Identity): Promise<AnswerDto>;
}
