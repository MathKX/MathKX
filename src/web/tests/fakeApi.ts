// A deterministic in-memory PracticeApi for component tests. It mirrors the service's shapes; the
// mathematics here exists only so tests can drive the screen, it is not the product's validator.
import { readFileSync } from "node:fs";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { ApiError, type AnswerDto, type CheckDto, type Identity, type InstanceDto, type LadderEntry, type LessonDetail, type LessonSummary, type PracticeApi, type QuestionForm, type SessionDto, type SkillDto, type StepDto, type StepKind, type ValidationResponse } from "../src/api/types";

import { integerAnswer, integerInstance, integerSteps, judgeInteger, numberLine, operationOf } from "./integerFake";
import { equalFractions, fractionAnswer, fractionExplorer, fractionInstance, fractionSteps, isFraction, judgeFraction } from "./fractionFake";
import { isPercentForm, judgePercent, percentAnswer, percentBar, percentExplorer, percentInstance, percentSteps } from "./percentFake";
import { isShapeForm, judgeShape, rectangleExplorer, shapeAnswer, shapeInstance, shapeSteps } from "./shapeFake";
import { isPowerForm, judgePower, powerAnswer, powerInstance, powerSteps, squareExplorer } from "./powerFake";
import { isMultiplicationForm, judgeMultiplication, multiplicationAnswer, multiplicationInstance, multiplicationSteps } from "./multiplicationFake";
import { isSignedForm, judgeSigned, signedAnswer, signedInstance, signedSteps } from "./signedFake";
import { isUnlikeForm, judgeUnlike, unlikeAnswer, unlikeInstance, unlikeSteps } from "./unlikeFake";
import { equationAnswer, equationInstance, equationSteps, isEquationForm, judgeEquation } from "./equationFake";
import { isOrderForm, judgeOrder, orderAnswer, orderInstance, orderSteps } from "./orderFake";
import { commonAnswer, commonInstance, commonSteps, isCommonForm, judgeCommon } from "./commonFake";
import { isPlaceForm, judgePlace, placeAnswer, placeInstance, placeSteps } from "./placeFake";
import { isLengthForm, judgeLength, lengthAnswer, lengthInstance, lengthSteps } from "./lengthFake";
import { isVolumeForm, judgeVolume, volumeAnswer, volumeInstance, volumeSteps } from "./volumeFake";
import { isMassForm, judgeMass, massAnswer, massInstance, massSteps } from "./massFake";
import { angleAnswer, angleInstance, angleSteps, isAngleForm, judgeAngle } from "./angleFake";
import { isMeanForm, judgeMean, meanAnswer, meanInstance, meanSteps } from "./meanFake";
import { cuboidAnswer, cuboidInstance, cuboidSteps, isCuboidForm, judgeCuboid } from "./cuboidFake";
import { isSurfaceForm, judgeSurface, surfaceAnswer, surfaceInstance, surfaceSteps } from "./surfaceFake";
import { isTriangleAreaForm, judgeTriangleArea, triangleAreaAnswer, triangleAreaInstance, triangleAreaSteps } from "./triangleAreaFake";
import { isParallelogramAreaForm, judgeParallelogramArea, parallelogramAreaAnswer, parallelogramAreaInstance, parallelogramAreaSteps } from "./parallelogramAreaFake";
import { isTrapezoidAreaForm, judgeTrapezoidArea, trapezoidAreaAnswer, trapezoidAreaInstance, trapezoidAreaSteps } from "./trapezoidAreaFake";
import { isSubstitutionForm, judgeSubstitution, substitutionAnswer, substitutionInstance, substitutionSteps } from "./substitutionFake";
import { isRateForm, judgeRate, rateAnswer, rateInstance, rateSteps } from "./rateFake";
import { isRatioForm, judgeRatio, ratioAnswer, ratioInstance, ratioSteps } from "./ratioFake";
import { discountAnswer, discountInstance, discountSteps, isDiscountForm, judgeDiscount } from "./discountFake";
import { isMarkupForm, judgeMarkup, markupAnswer, markupInstance, markupSteps } from "./markupFake";
import { isDistanceForm, judgeDistance, distanceAnswer, distanceInstance, distanceSteps } from "./distanceFake";
import { isSlopeForm, judgeSlope, slopeAnswer, slopeInstance, slopeSteps } from "./slopeFake";
import { isInterceptForm, judgeIntercept, interceptAnswer, interceptInstance, interceptSteps } from "./interceptFake";
import { isDataRangeForm, judgeDataRange, rangeAnswer, rangeInstance, rangeSteps } from "./rangeFake";
import { isNumberSequenceForm, judgeNumberSequence, sequenceAnswer, sequenceInstance, sequenceSteps } from "./sequenceFake";
import { isMedianForm, judgeMedian, medianAnswer, medianInstance, medianSteps } from "./medianFake";
import { findPercentAnswer, findPercentInstance, findPercentSteps, isFindPercentForm, judgeFindPercent } from "./findPercentFake";
import { decimalAnswer, decimalDifferenceSteps, decimalInstance, decimalProductSteps, decimalQuotientSteps, decimalRoundAnswer, decimalRoundSteps, decimalShiftSteps, decimalSteps, isDecimalDifferenceForm, isDecimalProductForm, isDecimalQuotientForm, isDecimalRoundForm, isDecimalShiftForm, isDecimalSumForm, isPlaceQuotientForm, judgeDecimalDifference, judgeDecimalProduct, judgeDecimalQuotient, judgeDecimalRound, judgeDecimalShift, judgeDecimalSum, judgePlaceQuotient, placeQuotientSteps } from "./decimalFake";
import { isSimplifyForm, judgeSimplify, simplifyAnswer, simplifyInstance, simplifySteps } from "./simplifyFractionFake";
import { fractionMixedAnswer, fractionMixedInstance, fractionMixedSteps, isFractionMixedForm, judgeFractionMixed } from "./fractionMixedFake";
import { judgeTopic, topicAnswer, topicInstance, topicSteps } from "./topicFake";
import { TOPICS, topicOf } from "./topics";
import { circleHundredths, circleInstance, circleSteps, isCircleForm, judgeCircle } from "./circleFake";
import { isWholeByFractionForm, judgeWholeByFraction, wholeByFractionAnswer, wholeByFractionInstance, wholeByFractionSteps } from "./wholeByFractionFake";
import { fractionShareAnswer, fractionShareInstance, fractionShareSteps, isFractionShareForm, judgeFractionShare } from "./fractionShareFake";
import { fractionTimesAnswer, fractionTimesInstance, fractionTimesSteps, isFractionTimesForm, judgeFractionTimes } from "./fractionTimesFake";
import { isMixedFractionForm, judgeMixedFraction, mixedFractionAnswer, mixedFractionInstance, mixedFractionSteps } from "./mixedFractionFake";
import { decimalFractionAnswer, decimalFractionInstance, decimalFractionSteps, isDecimalFractionForm, judgeDecimalFraction } from "./decimalFractionFake";
import { fractionDecimalAnswer, fractionDecimalInstance, fractionDecimalSteps, isFractionDecimalForm, judgeFractionDecimal } from "./fractionDecimalFake";
import { isFractionQuotientForm, judgeFractionQuotient, quotientAnswer, quotientInstance, quotientSteps } from "./quotientFake";
import { isFractionProductForm, judgeFractionProduct, productAnswer, productInstance, productSteps } from "./productFake";
import { probabilityAnswer, probabilityInstance, probabilitySteps, isProbabilityForm, judgeProbability } from "./probabilityFake";
import { isPercentWholeForm, judgePercentWhole, percentWholeAnswer, percentWholeInstance, percentWholeSteps } from "./percentWholeFake";
import { cutPercentAnswer, cutPercentInstance, cutPercentSteps, isCutPercentForm, judgeCutPercent } from "./cutPercentFake";
import { risePercentAnswer, risePercentInstance, risePercentSteps, isRisePercentForm, judgeRisePercent } from "./risePercentFake";
import { isPerimeterSideForm, judgePerimeterSide, perimeterSideAnswer, perimeterSideInstance, perimeterSideSteps } from "./perimeterSideFake";
import { areaSideAnswer, areaSideInstance, areaSideSteps, isAreaSideForm, judgeAreaSide } from "./areaSideFake";
import { boxHeightAnswer, boxHeightInstance, boxHeightSteps, isBoxHeightForm, judgeBoxHeight } from "./boxHeightFake";
import { isMeanMissingForm, judgeMeanMissing, meanMissingAnswer, meanMissingInstance, meanMissingSteps } from "./meanMissingFake";
import { isTimeForm, judgeTime, timeAnswer, timeInstance, timeSteps } from "./timeFake";
import { isRoundForm, judgeRounding, roundingAnswer, roundingInstance, roundingSteps } from "./roundingFake";
import { answerKindOf, formOf } from "../src/state/observations";
import { createFakeRecord, type FakeRecord } from "./fakeRecord";

export const LADDER: LadderEntry[] = [
  { definition: "numbers.addition.within-10", version: 1, description: { nb: "Summen er høyst 10.", en: "The sum is at most 10." } },
  { definition: "numbers.addition.crossing-ten", version: 1, description: { nb: "Over tieren, som 8 + 5.", en: "Across ten, like 8 + 5." } },
];

export const SKILL: SkillDto = {
  id: "numbers.addition-within-20",
  name: { nb: "Addisjon opp til 20", en: "Addition within 20" },
  prerequisites: ["numbers.number-bonds-to-ten"],
  ladder: LADDER,
  definitions: ["numbers.addition.crossing-ten@1", "numbers.addition.four-plus-four@1", "numbers.addition.within-10@1"],
};

/** specs/009: one-step equations, with the two rungs of x + a = b. Not among the default skills. */
export const EQUATIONS_SKILL: SkillDto = {
  id: "algebra.one-step-equations",
  name: { nb: "Likninger med ett steg", en: "One-step equations" },
  prerequisites: ["numbers.addition-within-20"],
  ladder: [
    { definition: "algebra.one-step.within-10", version: 1, description: { nb: "Likninger der høyre side er høyst 10.", en: "Equations with a right side up to 10." } },
    { definition: "algebra.one-step.to-15", version: 1, description: { nb: "Likninger der høyre side er fra 11 til 15.", en: "Equations with a right side from 11 to 15." } },
    { definition: "algebra.one-step.times", version: 1, description: { nb: "Likninger som 3x = 12: del likt i grupper.", en: "Equations like 3x = 12: share into equal groups." } },
  ],
  definitions: ["algebra.one-step.times@1", "algebra.one-step.to-15@1", "algebra.one-step.within-10@1"],
};

/** specs/011: two-step equations, with the one rung of ax + c = b. Not among the default skills. */
export const TWO_STEP_SKILL: SkillDto = {
  id: "algebra.two-step-equations",
  name: { nb: "Likninger med to steg", en: "Two-step equations" },
  prerequisites: ["algebra.one-step-equations"],
  ladder: [
    {
      definition: "algebra.two-step.within-20",
      version: 1,
      description: { nb: "Likninger som 2x + 3 = 11: ta bort, og del så likt i grupper.", en: "Equations like 2x + 3 = 11: take away, then share into equal groups." },
    },
  ],
  definitions: ["algebra.two-step.within-20@1"],
};

/** specs/012: equations with x on both sides, with the one rung of ax + c = dx + b. Not among the default skills. */
export const BOTH_SIDES_SKILL: SkillDto = {
  id: "algebra.both-sides-equations",
  name: { nb: "Likninger med x på begge sider", en: "Equations with x on both sides" },
  prerequisites: ["algebra.two-step-equations"],
  ladder: [
    {
      definition: "algebra.both-sides.within-20",
      version: 1,
      description: {
        nb: "Likninger som 3x + 2 = x + 8: ta like mange bokser av begge sider, og løs så i to steg.",
        en: "Equations like 3x + 2 = x + 8: take the same boxes off both sides, then solve in two steps.",
      },
    },
  ],
  definitions: ["algebra.both-sides.within-20@1"],
};

/** specs/014: number bonds to ten, with the one rung of a + ? = 10, as the service gives it. */
export const BONDS_SKILL: SkillDto = {
  id: "numbers.number-bonds-to-ten",
  name: { nb: "Tiervenner", en: "Number bonds to ten" },
  prerequisites: [],
  ladder: [
    {
      definition: "numbers.number-bonds.missing-part",
      version: 1,
      description: { nb: "Hva mangler til 10? Finn tiervennen.", en: "What is missing to make 10? Find the partner." },
    },
  ],
  definitions: ["numbers.number-bonds.missing-part@1"],
};

const LESSON: LessonDetail = {
  id: "number-bonds-to-ten",
  version: 1,
  status: "pilot",
  skills: ["numbers.number-bonds-to-ten", "numbers.addition-within-20"],
  titles: { nb: "Tiervenner", en: "Number bonds to ten" },
  objectives: { nb: "Du lærer tiervennene.", en: "You learn the number bonds to ten." },
  // As the lesson lists them: the missing part first (specs/014 FR-004), then the addition ladder.
  practice: [{ definition: "numbers.number-bonds.missing-part", version: 1, skill: "numbers.number-bonds-to-ten" }, ...LADDER.map((l) => ({ definition: l.definition, version: l.version, skill: SKILL.id }))],
  visuals: ["ten-frame-explorer", "make-ten"],
  translations: { nb: "nb.md", en: "en.md" },
};

/** The pilot check as the service lists it (specs/006 contracts/api.md). */
export const PILOT_CHECK: CheckDto = {
  id: "numbers.addition.check-within-20",
  version: 1,
  skill: SKILL.id,
  title: { nb: "Tiervenner og addisjon", en: "Number bonds and addition" },
  scope: { nb: "Addisjon innenfor ti og over tieren", en: "Addition within ten and across ten" },
  questions: [
    { definition: "numbers.addition.within-10", version: 1, seed: "22" },
    { definition: "numbers.addition.within-10", version: 1, seed: "24" },
    { definition: "numbers.addition.crossing-ten", version: 1, seed: "105" },
    { definition: "numbers.addition.crossing-ten", version: 1, seed: "62" },
  ],
};

/** What the pilot check's identities resolve to, keyed `definition@version:seed`: 7 + 3, 5 + 4, 8 + 5, and 9 + 4. */
export const PILOT_OPERANDS: Record<string, [number, number]> = {
  "numbers.addition.within-10@1:22": [7, 3],
  "numbers.addition.within-10@1:24": [5, 4],
  "numbers.addition.crossing-ten@1:105": [8, 5],
  "numbers.addition.crossing-ten@1:62": [9, 4],
};

export interface FakeOptions {
  /** Operands per definition; the seed is ignored unless `bySeed` is given. */
  pairs?: Record<string, [number, number]>;
  bySeed?: Record<string, [number, number]>;
  failValidate?: boolean;
  /** Whether the pilot lesson shows the answer to an instance (the service's disclosure flag). Default: never. */
  discloses?: (a: number, b: number) => boolean;
  /** Leave `lessons` off instances, as instances stored before spec 003 were. */
  omitLessons?: boolean;
  /** IDs of lessons that practise both pilot definitions (default: the pilot lesson). Titles are the IDs. */
  lessonIds?: string[];
  /** The skill list (default: addition and number bonds, as the service gives them). */
  skills?: SkillDto[];
  /** `getSkills` rejects, as with the service unreachable. */
  skillsFail?: boolean;
  /** `getLessons` rejects. */
  lessonsFail?: boolean;
  /** Operands the service resolves every identity to, as if the generator had changed (specs/004 replay). */
  instanceOperands?: [number, number];
  /** c for two-step questions (specs/011); 3 when absent, so the default question is 2x + 3 = 11. For both-sides questions, 1. */
  instanceC?: number;
  /** d for both-sides questions (specs/012); 2 when absent, so the default question is 4x + 1 = 2x + 9. */
  instanceD?: number;
  /**
   * Serve each variation's pool (specs/005): the canonical ordered pairs, each with the seed `p{index}`. With a pool,
   * a first draw (a numeric seed) resolves like the real generator, to the pair at `seed mod n`. Without one (the
   * default), `getPool` rejects and the app delivers first draws as before, so earlier tests keep their questions.
   */
  pool?: boolean;
  /** Limit every pool to its first n pairs (a small pool, for exhaustion). */
  poolSize?: number;
  /** With `pool`, `getPool` rejects anyway. */
  poolFails?: boolean;
  /** With `pool`, the pairs successive first draws resolve to, in order (a seed keeps its pair once drawn). */
  sequence?: [number, number][];
  /** `getInstance` fails: an unknown definition (404) or an unreachable service. */
  instanceFails?: "404" | "network";
  /** The check list (default: the pilot check); `[]` for none (specs/006). */
  checks?: CheckDto[];
  /** `getChecks` rejects. */
  checksFail?: boolean;
  /** `getAnswer` rejects. */
  answerFails?: boolean;
  /** The next `validate` rejects; later ones answer. */
  validateFailsOnce?: boolean;
  /** A check identity resolves to other operands (each `b` one more), in `getInstance` and `getAnswer` alike. */
  resolveDiffers?: boolean;
  /** The form every identity resolves to, as if content had changed it, in `getInstance` and `getAnswer` alike (PR 68 review). */
  instanceForm?: QuestionForm;
  /** The definitions the pilot lesson practises (default: the pilot ladder's), so an equation question can detour to it. */
  lessonPractice?: LessonDetail["practice"];
  /**
   * Profiles (specs/007): `"unavailable"` (the default, as in production today), `"guest"` (profiles on, signed out),
   * or signed in as this learner.
   */
  profiles?: "unavailable" | "guest" | { learnerId: string; kept?: boolean };
  /** The service has no mailer, so there are profiles but no email routes. */
  noEmail?: boolean;
  /** `setPassword` refuses every password with this rule. */
  passwordRefused?: "too-short" | "too-common";
  /** The first `setPassword` answers `id-taken` with this new ID. */
  idTaken?: string;
  /** `signIn` fails with this code. */
  signInFails?: "no-match" | "too-many-tries";
}

/** The ID the fake's setup offers first. */
export const OFFERED_ID = "MKX-7K3P9QXD";

/** The ten recovery codes the fake's setup makes, in the service's form: two groups of five from its alphabet. */
export const RECOVERY_CODES = [..."23456789AB"].map((symbol) => `ABCD${symbol}-EFGH${symbol}`);

/** The code in every email the fake's service sends. */
export const EMAIL_CODE = "246810";

/** The repository's own lesson files, so component tests render the real lesson. */
export function lessonMarkdown(lang: string): string {
  // A path, not `new URL(…, import.meta.url)`: Vite would turn that into an asset import outside its root.
  return readFileSync(resolve(dirname(fileURLToPath(import.meta.url)), "../../../content/lessons/number-bonds-to-ten", `${lang}.md`), "utf8");
}

const isProduct = (definitionId: string) => definitionId === "algebra.one-step.times";
const isTwoStep = (definitionId: string) => definitionId.startsWith("algebra.two-step.");
const isBothSides = (definitionId: string) => definitionId.startsWith("algebra.both-sides.");
const isEquation = (definitionId: string) => definitionId.startsWith("algebra.one-step.") && !isProduct(definitionId);
const isMissingPart = (definitionId: string) => definitionId.startsWith("numbers.number-bonds.");

type Method = "getSkill" | "getInstance" | "getStep" | "validate" | "getLessonContent" | "getVisualSteps" | "getTenFrameExplorer" | "getNumberLineExplorer" | "getFractionExplorer" | "getEqualFractionsExplorer" | "getPercentExplorer" | "getPercentBarExplorer" | "getRectangleExplorer" | "getSquareExplorer" | "getBalanceExplorer" | "getSharingExplorer" | "getTwoStepExplorer" | "getBothSidesExplorer" | "getAnswer" | "getChecks" | "getSession" | "signOut" | "getRecord" | "sendWrites" | "submitAnswer" | "savePracticeState" | "saveCheckResume" | "importGuest" | "resetByCode" | "getSettings" | "changePassword" | "newRecoveryCodes" | "endAllSessions" | "sendResetCode" | "resetByEmail" | "sendForgottenIds" | "requestEmail" | "verifyEmail" | "cancelPendingEmail" | "removeEmail" | "getExport" | "deleteProfile" | "startSetup" | "setPassword" | "confirmSetup";

/** Test controls: hold a method's responses until released, or make it fail, to drive timing and failure cases. */
export interface FakeControls {
  calls: string[];
  hold(method: Method): void;
  release(method: Method): void;
  /** Methods that throw while listed here. */
  fail: Set<Method>;
  /** The next call of a method is refused with this status and code. */
  refuse: Map<Method, [status: number, code: string]>;
  /** When each signed-in device was last used, the latest first. */
  devices: string[];
  /** The signed-in learner's recovery address, and one that waits for its code. */
  email: { verified?: string; pending?: string };
  /** What the service keeps of the signed-in learner's record: the same on every device, and after a reload. */
  record: FakeRecord;
  /** The learners who asked for their profile to be deleted, and have not signed in since. */
  deleting: Set<string>;
  /** The session ends on the service, as when it expires or is signed out elsewhere; `signInAs` starts another. */
  expire(): void;
  signInAs(learnerId: string): void;
}

export function createFakeApi(options: FakeOptions = {}): PracticeApi & FakeControls {
  const profiles = options.profiles ?? "unavailable";
  let signedIn: { learnerId: string; kept: boolean } | null = typeof profiles === "object" ? { learnerId: profiles.learnerId, kept: profiles.kept ?? false } : null;
  let idTaken = options.idTaken;
  let offered = OFFERED_ID; // the ID of the latest offer, which a confirmation signs in as
  const sessionDto = (): SessionDto =>
    profiles === "unavailable"
      ? { profiles: "unavailable", signedIn: false }
      : signedIn
        ? { profiles: "available", signedIn: true, learnerId: signedIn.learnerId, kept: signedIn.kept, csrf: "token", emailOffered: !options.noEmail }
        : { profiles: "available", signedIn: false, csrf: "token", emailOffered: !options.noEmail };
  const pairs: Record<string, [number, number]> = { "numbers.addition.within-10": [4, 4], "numbers.addition.crossing-ten": [8, 5], ...options.pairs };
  const calls: string[] = [];
  const skills = options.skills ?? [SKILL, BONDS_SKILL];
  const lessonIds = [...(options.lessonIds ?? [LESSON.id])].sort();
  const lesson: LessonDetail = options.lessonPractice ? { ...LESSON, practice: options.lessonPractice } : LESSON;
  const lessonFor = (id: string): LessonDetail =>
    id === lesson.id ? lesson : { ...lesson, id, titles: { nb: id, en: id } };
  const held = new Set<Method>();
  const waiting: Record<Method, (() => void)[]> = { getSkill: [], getInstance: [], getStep: [], validate: [], getLessonContent: [], getVisualSteps: [], getTenFrameExplorer: [], getNumberLineExplorer: [], getFractionExplorer: [], getEqualFractionsExplorer: [], getPercentExplorer: [], getPercentBarExplorer: [], getRectangleExplorer: [], getSquareExplorer: [], getBalanceExplorer: [], getSharingExplorer: [], getTwoStepExplorer: [], getBothSidesExplorer: [], getAnswer: [], getChecks: [], getSession: [], signOut: [], getRecord: [], sendWrites: [], submitAnswer: [], savePracticeState: [], saveCheckResume: [], importGuest: [], resetByCode: [], getSettings: [], changePassword: [], newRecoveryCodes: [], endAllSessions: [], sendResetCode: [], resetByEmail: [], sendForgottenIds: [], requestEmail: [], verifyEmail: [], cancelPendingEmail: [], removeEmail: [], getExport: [], deleteProfile: [], startSetup: [], setPassword: [], confirmSetup: [] };
  const fail = new Set<Method>();
  const refuse: FakeControls["refuse"] = new Map();
  const devices = ["2026-12-14T09:00:00Z"];
  const email: FakeControls["email"] = {};
  const deleting = new Set<string>();
  let wrongCodes = 3; // none was sent yet
  const gate = async (method: Method) => {
    const refusal = refuse.get(method);
    if (refusal) {
      refuse.delete(method);
      throw new ApiError(refusal[0], refusal[1], "Refused.");
    }
    if (fail.has(method)) throw new Error(`${method} failed`);
    if (held.has(method)) await new Promise<void>((resolve) => waiting[method].push(resolve));
  };
  const poolOf = (definitionId: string): [number, number][] => {
    const all = canonicalPool(definitionId);
    return options.poolSize ? all.slice(0, options.poolSize) : all;
  };
  const sequence = [...(options.sequence ?? [])];
  const drawn = new Map<string, [number, number]>(); // definition@version:seed -> the pair a first draw resolved to
  const poolPair = (identity: Identity): [number, number] | undefined => {
    if (!options.pool || identity.seed === undefined) return undefined;
    const pool = poolOf(identity.definitionId);
    const indexed = /^p(\d+)$/.exec(identity.seed);
    if (indexed) return pool[Number(indexed[1])];
    const key = `${identity.definitionId}@${identity.version}:${identity.seed}`;
    const known = drawn.get(key);
    if (known) return known;
    const next = sequence.shift() ?? (/^\d+$/.test(identity.seed) ? pool[Number(BigInt(identity.seed) % BigInt(pool.length))] : undefined);
    if (next) drawn.set(key, next);
    return next;
  };
  const checks = options.checks ?? [PILOT_CHECK];
  let validateFailures = options.validateFailsOnce ? 1 : 0;
  const checkPair = (identity: Identity): [number, number] | undefined => {
    const pair = PILOT_OPERANDS[`${identity.definitionId}@${identity.version}:${identity.seed ?? "-"}`];
    return pair && options.resolveDiffers ? [pair[0], pair[1] + 1] : pair;
  };
  const instanceOf = (identity: Identity): InstanceDto => {
    const bySeed = identity.seed !== undefined ? options.bySeed?.[identity.seed] : undefined;
    const integers = integerInstance(identity, options.instanceOperands ?? bySeed ?? pairs[identity.definitionId]); // specs/015
    if (integers) return integers;
    const fractions = fractionInstance(identity); // specs/016
    if (fractions) return fractions;
    const percent = percentInstance(identity); // specs/017
    if (percent) return percent;
    const shape = shapeInstance(identity); // specs/018
    if (shape) return shape;
    const power = powerInstance(identity); // specs/019
    if (power) return power;
    const multiplication = multiplicationInstance(identity); // specs/020
    if (multiplication) return multiplication;
    const negative = signedInstance(identity); // specs/021
    if (negative) return negative;
    const unlike = unlikeInstance(identity); // specs/022
    if (unlike) return unlike;
    const negativeEquation = equationInstance(identity); // specs/023
    if (negativeEquation) return negativeEquation;
    const order = orderInstance(identity); // specs/024
    if (order) return order;
    const common = commonInstance(identity); // specs/025
    if (common) return common;
    const rounding = roundingInstance(identity); // specs/026
    if (rounding) return rounding;
    const place = placeInstance(identity); // specs/027
    if (place) return place;
    const length = lengthInstance(identity); // specs/028
    if (length) return length;
    const mass = massInstance(identity); // specs/031
    if (mass) return mass;
    const angle = angleInstance(identity); // specs/032
    if (angle) return angle;
    const mean = meanInstance(identity); // specs/033
    if (mean) return mean;
    const cuboid = cuboidInstance(identity); // specs/034
    if (cuboid) return cuboid;
    const surface = surfaceInstance(identity); // specs/035
    if (surface) return surface;
    const triangle = triangleAreaInstance(identity); // specs/036
    if (triangle) return triangle;
    const parallelogram = parallelogramAreaInstance(identity); // specs/049
    if (parallelogram) return parallelogram;
    const trapezoid = trapezoidAreaInstance(identity); // specs/050
    if (trapezoid) return trapezoid;
    const substituted = substitutionInstance(identity); // specs/051
    if (substituted) return substituted;
    const rate = rateInstance(identity); // specs/037
    if (rate) return rate;
    const ratio = ratioInstance(identity); // specs/038
    if (ratio) return ratio;
    const discount = discountInstance(identity); // specs/039
    if (discount) return discount;
    const markup = markupInstance(identity); // specs/044
    if (markup) return markup;
    const distance = distanceInstance(identity); // specs/052
    if (distance) return distance;
    const slope = slopeInstance(identity); // specs/053
    if (slope) return slope;
    const intercept = interceptInstance(identity); // specs/055
    if (intercept) return intercept;
    const range = rangeInstance(identity); // specs/054
    if (range) return range;
    const fractionProduct = productInstance(identity); // specs/059
    if (fractionProduct) return fractionProduct;
    const decimalSum = decimalInstance(identity) ?? fractionDecimalInstance(identity) ?? decimalFractionInstance(identity) ?? mixedFractionInstance(identity) ?? fractionMixedInstance(identity) ?? simplifyInstance(identity) ?? fractionTimesInstance(identity) ?? fractionShareInstance(identity) ?? wholeByFractionInstance(identity) ?? circleInstance(identity) ?? topicInstance(TOPICS, identity); // specs/061
    if (decimalSum) return decimalSum;
    const fractionQuotient = quotientInstance(identity); // specs/060
    if (fractionQuotient) return fractionQuotient;
    const sequence = sequenceInstance(identity); // specs/058
    if (sequence) return sequence;
    const median = medianInstance(identity); // specs/056
    if (median) return median;
    const findPercent = findPercentInstance(identity); // specs/045
    if (findPercent) return findPercent;
    const probability = probabilityInstance(identity); // specs/057
    if (probability) return probability;
    const percentWhole = percentWholeInstance(identity); // specs/046
    if (percentWhole) return percentWhole;
    const cutPercent = cutPercentInstance(identity); // specs/047
    if (cutPercent) return cutPercent;
    const risePercent = risePercentInstance(identity); // specs/048
    if (risePercent) return risePercent;
    const side = perimeterSideInstance(identity); // specs/040
    if (side) return side;
    const width = areaSideInstance(identity); // specs/041
    if (width) return width;
    const high = boxHeightInstance(identity); // specs/042
    if (high) return high;
    const fromMean = meanMissingInstance(identity); // specs/043
    if (fromMean) return fromMean;
    const volume = volumeInstance(identity); // specs/030
    if (volume) return volume;
    const time = timeInstance(identity); // specs/029
    if (time) return time;
    const equation = isEquation(identity.definitionId);
    const product = isProduct(identity.definitionId);
    const twoStep = isTwoStep(identity.definitionId);
    const bothSides = isBothSides(identity.definitionId);
    const missing = isMissingPart(identity.definitionId);
    const pair: [number, number] =
      options.instanceOperands ?? bySeed ?? checkPair(identity) ?? poolPair(identity) ?? pairs[identity.definitionId] ?? (missing ? [7, 10] : bothSides ? [4, 9] : twoStep ? [2, 11] : product ? [3, 12] : equation ? [3, 7] : [3, 5]);
    const crossing = identity.definitionId.includes("crossing");
    const representation = missing ? "ten-frame" : bothSides ? "balance-both-sides" : twoStep ? "balance-two-step" : product ? "balance-sharing" : equation ? "balance" : crossing ? "make-ten" : "groups";
    const c = options.instanceC ?? (bothSides ? 1 : 3);
    const d = options.instanceD ?? 2;
    const dto: InstanceDto = {
      identity,
      skill: missing ? "numbers.number-bonds-to-ten" : bothSides ? "algebra.both-sides-equations" : twoStep ? "algebra.two-step-equations" : equation || product ? "algebra.one-step-equations" : SKILL.id,
      a: pair[0],
      b: pair[1],
      prompt: missing ? `${pair[0]} + ? = ${pair[1]}` : bothSides ? `${pair[0]}x + ${c} = ${d === 1 ? "" : d}x + ${pair[1]}` : twoStep ? `${pair[0]}x + ${c} = ${pair[1]}` : product ? `${pair[0]}x = ${pair[1]}` : equation ? `x + ${pair[0]} = ${pair[1]}` : `${pair[0]} + ${pair[1]}`,
      form: options.instanceForm ?? (missing ? "missing-part" : bothSides ? "both-sides" : twoStep ? "two-step" : product ? "unknown-factor" : equation ? "unknown-addend" : "addition"),
      representations: { help: [representation], explanation: [representation] },
      validator: { name: missing ? "missing-part-answer" : bothSides ? "both-sides-answer" : twoStep ? "two-step-answer" : product ? "factor-answer" : equation ? "equation-answer" : "integer-answer", version: 1 },
    };
    if (twoStep || bothSides) dto.c = c;
    if (bothSides) dto.d = d;
    if (identity.seed !== undefined) dto.generator = { name: missing ? "missing-part-to-ten" : bothSides ? "both-sides" : twoStep ? "two-step" : product ? "unknown-factor" : equation ? "unknown-addend" : "addition-pair", version: 1 };
    if (!options.omitLessons) {
      const listed = lesson.practice.some((p) => p.definition === identity.definitionId && p.version === identity.version);
      dto.lessons = listed ? lessonIds.map((id) => ({ id, discloses: options.discloses?.(pair[0], pair[1]) ?? false })) : [];
    }
    return dto;
  };
  const steps = (instance: InstanceDto, kind: StepKind): StepDto[] => {
    const { a, b } = instance;
    const representation = instance.representations[kind][0] ?? "groups";
    const operation = representation === "number-line-sum" ? "sum" : representation === "number-line-difference" ? "difference" : operationOf(instance);
    if (operation) return integerSteps(operation, a, b, kind);
    if (isPercentForm(instance.form)) return percentSteps(instance.form, [a, b, instance.c], kind);
    if (isShapeForm(instance.form)) return shapeSteps(instance.form, [a, b, instance.c, instance.d], kind);
    if (isPowerForm(instance.form)) return powerSteps(instance.form, [a, b], kind);
    if (isMultiplicationForm(instance.form)) return multiplicationSteps(instance.form, [a, b], kind);
    if (isSignedForm(instance.form)) return signedSteps(instance.form, [a, b], kind);
    if (isEquationForm(instance.form)) return equationSteps([a, b, instance.c ?? 0], kind);
    if (isCommonForm(instance.form)) return commonSteps(instance.form, a, b, kind);
    if (isRoundForm(instance.form)) return roundingSteps(a, b, kind);
    if (isPlaceForm(instance.form)) return placeSteps(a, b, kind);
    if (isLengthForm(instance.form)) return lengthSteps(a, b, instance.c ?? 0, kind);
    if (isVolumeForm(instance.form)) return volumeSteps(a, b, instance.c ?? 0, kind);
    if (isMassForm(instance.form)) return massSteps(a, b, instance.c ?? 0, kind);
    if (isAngleForm(instance.form)) return angleSteps(a, b, instance.c ?? 1, kind);
    if (isMeanForm(instance.form)) return meanSteps(a, b, instance.c ?? 0, kind);
    if (isCuboidForm(instance.form)) return cuboidSteps(a, b, instance.c ?? 1, kind);
    if (isSurfaceForm(instance.form)) return surfaceSteps(a, b, instance.c ?? 1, kind);
    if (isTriangleAreaForm(instance.form)) return triangleAreaSteps(a, b, kind);
    if (isParallelogramAreaForm(instance.form)) return parallelogramAreaSteps(a, b, kind);
    if (isTrapezoidAreaForm(instance.form)) return trapezoidAreaSteps(a, b, instance.c ?? 2, kind);
    if (isSubstitutionForm(instance.form)) return substitutionSteps(a, b, instance.c ?? 2, kind);
    if (isRateForm(instance.form)) return rateSteps(a, b, instance.c ?? 2, kind);
    if (isRatioForm(instance.form)) return ratioSteps(a, b, instance.c ?? a + b, kind);
    if (isDiscountForm(instance.form)) return discountSteps(a, b, kind);
    if (isMarkupForm(instance.form)) return markupSteps(a, b, kind);
    if (isDistanceForm(instance.form)) return distanceSteps(a, b, kind);
    if (isSlopeForm(instance.form)) return slopeSteps(a, b, instance.c ?? 0, instance.d ?? 0, kind);
    if (isInterceptForm(instance.form)) return interceptSteps(a, b, instance.c ?? 0, instance.d ?? 0, kind);
    if (isDataRangeForm(instance.form)) return rangeSteps(a, b, instance.c ?? 0, instance.d ?? 0, kind);
    if (isNumberSequenceForm(instance.form)) return sequenceSteps(a, b, instance.c ?? 0, instance.d ?? 0, kind);
    if (isMedianForm(instance.form)) return medianSteps(a, b, instance.c ?? 0, instance.d ?? 0, kind);
    if (isFindPercentForm(instance.form)) return findPercentSteps(a, b, kind);
    if (isProbabilityForm(instance.form)) return probabilitySteps(a, b, kind);
    if (isPercentWholeForm(instance.form)) return percentWholeSteps(a, b, kind);
    if (isCutPercentForm(instance.form)) return cutPercentSteps(a, b, kind);
    if (isRisePercentForm(instance.form)) return risePercentSteps(a, b, kind);
    if (isPerimeterSideForm(instance.form)) return perimeterSideSteps(a, b, kind);
    if (isAreaSideForm(instance.form)) return areaSideSteps(a, b, kind);
    if (isBoxHeightForm(instance.form)) return boxHeightSteps(a, b, instance.c ?? 1, kind);
    if (isMeanMissingForm(instance.form)) return meanMissingSteps(a, b, instance.c ?? 0, kind);
    if (isTimeForm(instance.form)) return timeSteps(a, b, instance.c ?? 1, kind);
    if (isOrderForm(instance.form)) return orderSteps(instance.form, [a, b, instance.c ?? 0], kind);
    if (isDecimalSumForm(instance.form)) return decimalSteps(a, b, kind);
    if (isDecimalDifferenceForm(instance.form)) return decimalDifferenceSteps(a, b, kind);
    if (isDecimalProductForm(instance.form)) return decimalProductSteps(a, b, kind);
    if (isDecimalQuotientForm(instance.form)) return decimalQuotientSteps(a, b, kind);
    if (isDecimalShiftForm(instance.form)) return decimalShiftSteps(a, b, kind);
    if (isPlaceQuotientForm(instance.form)) return placeQuotientSteps(a, b, kind);
    if (isCircleForm(instance.form)) return circleSteps(a, b, kind);
    const topic = topicOf(instance.form);
    if (topic) return topicSteps(topic, instance, kind);
    if (isDecimalRoundForm(instance.form)) return decimalRoundSteps(a, b, kind);
    if (isFractionDecimalForm(instance.form)) return fractionDecimalSteps(a, b, kind);
    if (isDecimalFractionForm(instance.form)) return decimalFractionSteps(a, b, kind);
    if (isMixedFractionForm(instance.form)) return mixedFractionSteps(a, b, instance.c ?? 1, kind);
    if (isFractionMixedForm(instance.form)) return fractionMixedSteps(a, b, kind);
    if (isSimplifyForm(instance.form)) return simplifySteps(a, b, kind);
    if (isFractionTimesForm(instance.form)) return fractionTimesSteps(a, b, instance.c ?? 1, kind);
    if (isFractionShareForm(instance.form)) return fractionShareSteps(a, b, instance.c ?? 1, kind);
    if (isWholeByFractionForm(instance.form)) return wholeByFractionSteps(a, b, instance.c ?? 1, kind);
    if (isFractionQuotientForm(instance.form)) return quotientSteps([a, b, instance.c ?? 1, instance.d ?? 2], kind);
    if (isFractionProductForm(instance.form)) return productSteps([a, b, instance.c ?? 1, instance.d ?? 2], kind);
    if (isUnlikeForm(instance.form)) return unlikeSteps(instance.form, [a, b, instance.c ?? 1, instance.d ?? 2], kind);
    if (isFraction(instance)) return fractionSteps(instance.form ?? "addition", [a, b, instance.c], kind);
    if (representation === "ten-frame") {
      // specs/014: the service's ten-frame steps for a + ? = 10; a full frame has no filling step.
      const x = b - a;
      const frame = (filled: number) => Array.from({ length: b }, (_, i) => (i < a ? "a" : i < a + filled ? "b" : "empty"));
      const raw = [
        { reveals: false, visual: { frame: frame(0) }, text: { code: "explain.tenFrame.show", values: { a, b } } },
        ...(x > 0 ? [{ reveals: false, visual: { frame: frame(x) }, text: { code: "explain.tenFrame.fill", values: { a, b } } }] : []),
        { reveals: true, visual: { frame: frame(x), x }, text: { code: "explain.tenFrame.solved", values: { a, b, x } } },
      ];
      return raw.map((s, index) => ({ kind, representation, index, count: raw.length, ...s }));
    }
    if (representation === "balance-both-sides") {
      // specs/012: the service's both-sides steps for ax + c = dx + b.
      const c = instance.c ?? 0;
      const d = instance.d ?? 0;
      const boxes = a - d;
      const rest = b - c;
      const x = rest / boxes;
      const sides = a * x + c;
      const at = { boxes, leftBoxes: boxes, rightBoxes: 0 };
      return [
        { kind, representation, index: 0, count: 5, reveals: false, visual: { boxes, leftBoxes: a, rightBoxes: d, left: c, right: b, each: 0, loose: b, kept: false, groups: false }, text: { code: d === 1 ? "explain.bothSides.showOne" : "explain.bothSides.show", values: { a, b, c, d } } },
        { kind, representation, index: 1, count: 5, reveals: false, visual: { ...at, left: c, right: b, each: 0, loose: b, kept: false, groups: false }, text: { code: d === 1 ? "explain.bothSides.takeBoxesOne" : "explain.bothSides.takeBoxes", values: { b, c, d, boxes } } },
        { kind, representation, index: 2, count: 5, reveals: false, visual: { ...at, left: 0, right: rest, each: 0, loose: rest, kept: false, groups: false }, text: { code: "explain.bothSides.takeAway", values: { c, boxes, rest } } },
        { kind, representation, index: 3, count: 5, reveals: false, visual: { ...at, left: 0, right: rest, each: 1, loose: rest - boxes, kept: false, groups: true }, text: { code: "explain.bothSides.share", values: { boxes, rest } } },
        { kind, representation, index: 4, count: 5, reveals: true, visual: { ...at, left: 0, right: rest, each: x, loose: 0, kept: true, groups: true, x }, text: { code: "explain.bothSides.solved", values: { a, b, c, d, x, sides } } },
      ];
    }
    if (representation === "balance-two-step") {
      // specs/011: the service's two-step steps for ax + c = b.
      const c = instance.c ?? 0;
      const rest = b - c;
      const x = rest / a;
      return [
        { kind, representation, index: 0, count: 4, reveals: false, visual: { left: c, right: b, each: 0, loose: b, kept: false, groups: false }, text: { code: "explain.twoStep.show", values: { a, b, c } } },
        { kind, representation, index: 1, count: 4, reveals: false, visual: { left: 0, right: rest, each: 0, loose: rest, kept: false, groups: false }, text: { code: "explain.twoStep.takeAway", values: { a, c, rest } } },
        { kind, representation, index: 2, count: 4, reveals: false, visual: { left: 0, right: rest, each: 1, loose: rest - a, kept: false, groups: true }, text: { code: "explain.twoStep.share", values: { a, rest } } },
        { kind, representation, index: 3, count: 4, reveals: true, visual: { left: 0, right: rest, each: x, loose: 0, kept: true, groups: true, x }, text: { code: "explain.twoStep.solved", values: { a, b, c, x } } },
      ];
    }
    if (representation === "balance-sharing") {
      // specs/010: the service's sharing steps for ax = b.
      const x = b / a;
      return [
        { kind, representation, index: 0, count: 3, reveals: false, visual: { each: 0, loose: b, kept: false, groups: false }, text: { code: "explain.sharing.show", values: { a, b } } },
        { kind, representation, index: 1, count: 3, reveals: false, visual: { each: 1, loose: b - a, kept: false, groups: true }, text: { code: "explain.sharing.share", values: { a, b } } },
        { kind, representation, index: 2, count: 3, reveals: true, visual: { each: x, loose: 0, kept: true, groups: true, x }, text: { code: "explain.sharing.solved", values: { a, b, x } } },
      ];
    }
    if (representation === "balance") {
      // specs/009: the service's balance steps for x + a = b.
      return [
        { kind, representation, index: 0, count: 3, reveals: false, visual: { left: a, right: b, marked: 0 }, text: { code: "explain.balance.show", values: { a, b } } },
        { kind, representation, index: 1, count: 3, reveals: false, visual: { left: a, right: b, marked: a }, text: { code: "explain.balance.takeAway", values: { a } } },
        { kind, representation, index: 2, count: 3, reveals: true, visual: { left: 0, right: b - a, marked: 0, x: b - a }, text: { code: "explain.balance.solved", values: { a, b, x: b - a } } },
      ];
    }
    if (representation === "make-ten") {
      const need = 10 - a;
      const rest = b - need;
      const frame = (filled: number, marked: number) => Array.from({ length: 10 }, (_, i) => (i < filled ? "a" : i < filled + marked ? "b" : "empty"));
      return [
        { kind, representation, index: 0, count: 4, reveals: false, visual: { frame: frame(a, 0), loose: b }, text: { code: "explain.makeTen.frame", values: { a, b } } },
        { kind, representation, index: 1, count: 4, reveals: false, visual: { frame: frame(a, 0), loose: b, need }, text: { code: "explain.makeTen.need", values: { a, need } } },
        { kind, representation, index: 2, count: 4, reveals: false, visual: { frame: frame(a, need), loose: rest, split: { need, rest } }, text: { code: "explain.makeTen.split", values: { a, b, need, rest } } },
        { kind, representation, index: 3, count: 4, reveals: true, visual: { frame: frame(a, need), loose: rest, total: a + b }, text: { code: "explain.makeTen.total", values: { ten: 10, rest, sum: a + b } } },
      ];
    }
    if (kind === "help") {
      return [
        { kind, representation, index: 0, count: 4, reveals: false, visual: { countedFirst: 0, countedSecond: 0 }, text: { code: "explain.groups.show", values: { a, b } } },
        { kind, representation, index: 1, count: 4, reveals: false, visual: { countedFirst: a, countedSecond: 0 }, text: { code: "explain.groups.countFirst", values: { a } } },
        { kind, representation, index: 2, count: 4, reveals: false, visual: { countedFirst: a, countedSecond: b }, text: { code: "explain.groups.countSecond", values: { b } } },
        { kind, representation, index: 3, count: 4, reveals: true, visual: { countedFirst: a, countedSecond: b, countedAll: a + b }, text: { code: "explain.groups.countAll", values: { a, b, sum: a + b } } },
      ];
    }
    return [
      { kind, representation, index: 0, count: 3, reveals: false, visual: { combined: false }, text: { code: "explain.groups.twoGroups", values: { a, b } } },
      { kind, representation, index: 1, count: 3, reveals: false, visual: { combined: true }, text: { code: "explain.groups.combine", values: { a, b } } },
      { kind, representation, index: 2, count: 3, reveals: true, visual: { combined: true, countedAll: a + b }, text: { code: "explain.groups.total", values: { a, b, sum: a + b } } },
    ];
  };
  const judge = async (identity: Identity, originalText: string, submissionId: string): Promise<ValidationResponse> => {
    const asked = instanceOf(identity);
    const { a, b, c = 0, d = 0 } = asked;
    const trimmed = originalText.trim();
    if (isPercentForm(asked.form) && trimmed) return judgePercent(asked, originalText, submissionId);
    if (isShapeForm(asked.form) && trimmed) return judgeShape(asked, originalText, submissionId);
    if (isPowerForm(asked.form) && trimmed) return judgePower(asked, originalText, submissionId);
    if (isMultiplicationForm(asked.form) && trimmed) return judgeMultiplication(asked, originalText, submissionId);
    if (isSignedForm(asked.form) && trimmed) return judgeSigned(asked, originalText, submissionId);
    if (isDecimalSumForm(asked.form) && trimmed) return judgeDecimalSum(asked, originalText, submissionId);
    if (isDecimalDifferenceForm(asked.form) && trimmed) return judgeDecimalDifference(asked, originalText, submissionId);
    if (isDecimalProductForm(asked.form) && trimmed) return judgeDecimalProduct(asked, originalText, submissionId);
    if (isDecimalQuotientForm(asked.form) && trimmed) return judgeDecimalQuotient(asked, originalText, submissionId);
    if (isDecimalShiftForm(asked.form) && trimmed) return judgeDecimalShift(asked, originalText, submissionId);
    if (isPlaceQuotientForm(asked.form) && trimmed) return judgePlaceQuotient(asked, originalText, submissionId);
    if (isCircleForm(asked.form) && trimmed) return judgeCircle(asked, originalText, submissionId);
    const topic = topicOf(asked.form);
    if (topic && trimmed) return judgeTopic(topic, asked, originalText, submissionId);
    if (isDecimalRoundForm(asked.form) && trimmed) return judgeDecimalRound(asked, originalText, submissionId);
    if (isFractionDecimalForm(asked.form) && trimmed) return judgeFractionDecimal(asked, originalText, submissionId);
    if (isDecimalFractionForm(asked.form) && trimmed) return judgeDecimalFraction(asked, originalText, submissionId);
    if (isMixedFractionForm(asked.form) && trimmed) return judgeMixedFraction(asked, originalText, submissionId);
    if (isFractionMixedForm(asked.form) && trimmed) return judgeFractionMixed(asked, originalText, submissionId);
    if (isSimplifyForm(asked.form) && trimmed) return judgeSimplify(asked, originalText, submissionId);
    if (isFractionTimesForm(asked.form) && trimmed) return judgeFractionTimes(asked, originalText, submissionId);
    if (isFractionShareForm(asked.form) && trimmed) return judgeFractionShare(asked, originalText, submissionId);
    if (isWholeByFractionForm(asked.form) && trimmed) return judgeWholeByFraction(asked, originalText, submissionId);
    if (isFractionQuotientForm(asked.form) && trimmed) return judgeFractionQuotient(asked, originalText, submissionId);
    if (isFractionProductForm(asked.form) && trimmed) return judgeFractionProduct(asked, originalText, submissionId);
    if (isUnlikeForm(asked.form) && trimmed) return judgeUnlike(asked, originalText, submissionId);
    if (isEquationForm(asked.form) && trimmed) return judgeEquation(asked, originalText, submissionId);
    if (isOrderForm(asked.form) && trimmed) return judgeOrder(asked, originalText, submissionId);
    if (isCommonForm(asked.form) && trimmed) return judgeCommon(asked, originalText, submissionId);
    if (isRoundForm(asked.form) && trimmed) return judgeRounding(asked, originalText, submissionId);
    if (isPlaceForm(asked.form) && trimmed) return judgePlace(asked, originalText, submissionId);
    if (isLengthForm(asked.form) && trimmed) return judgeLength(asked, originalText, submissionId);
    if (isVolumeForm(asked.form) && trimmed) return judgeVolume(asked, originalText, submissionId);
    if (isMassForm(asked.form) && trimmed) return judgeMass(asked, originalText, submissionId);
    if (isAngleForm(asked.form) && trimmed) return judgeAngle(asked, originalText, submissionId);
    if (isMeanForm(asked.form) && trimmed) return judgeMean(asked, originalText, submissionId);
    if (isCuboidForm(asked.form) && trimmed) return judgeCuboid(asked, originalText, submissionId);
    if (isSurfaceForm(asked.form) && trimmed) return judgeSurface(asked, originalText, submissionId);
    if (isTriangleAreaForm(asked.form) && trimmed) return judgeTriangleArea(asked, originalText, submissionId);
    if (isParallelogramAreaForm(asked.form) && trimmed) return judgeParallelogramArea(asked, originalText, submissionId);
    if (isTrapezoidAreaForm(asked.form) && trimmed) return judgeTrapezoidArea(asked, originalText, submissionId);
    if (isSubstitutionForm(asked.form) && trimmed) return judgeSubstitution(asked, originalText, submissionId);
    if (isRateForm(asked.form) && trimmed) return judgeRate(asked, originalText, submissionId);
    if (isRatioForm(asked.form) && trimmed) return judgeRatio(asked, originalText, submissionId);
    if (isDiscountForm(asked.form) && trimmed) return judgeDiscount(asked, originalText, submissionId);
    if (isMarkupForm(asked.form) && trimmed) return judgeMarkup(asked, originalText, submissionId);
    if (isDistanceForm(asked.form) && trimmed) return judgeDistance(asked, originalText, submissionId);
    if (isSlopeForm(asked.form) && trimmed) return judgeSlope(asked, originalText, submissionId);
    if (isInterceptForm(asked.form) && trimmed) return judgeIntercept(asked, originalText, submissionId);
    if (isDataRangeForm(asked.form) && trimmed) return judgeDataRange(asked, originalText, submissionId);
    if (isNumberSequenceForm(asked.form) && trimmed) return judgeNumberSequence(asked, originalText, submissionId);
    if (isMedianForm(asked.form) && trimmed) return judgeMedian(asked, originalText, submissionId);
    if (isFindPercentForm(asked.form) && trimmed) return judgeFindPercent(asked, originalText, submissionId);
    if (isProbabilityForm(asked.form) && trimmed) return judgeProbability(asked, originalText, submissionId);
    if (isPercentWholeForm(asked.form) && trimmed) return judgePercentWhole(asked, originalText, submissionId);
    if (isCutPercentForm(asked.form) && trimmed) return judgeCutPercent(asked, originalText, submissionId);
    if (isRisePercentForm(asked.form) && trimmed) return judgeRisePercent(asked, originalText, submissionId);
    if (isPerimeterSideForm(asked.form) && trimmed) return judgePerimeterSide(asked, originalText, submissionId);
    if (isAreaSideForm(asked.form) && trimmed) return judgeAreaSide(asked, originalText, submissionId);
    if (isBoxHeightForm(asked.form) && trimmed) return judgeBoxHeight(asked, originalText, submissionId);
    if (isMeanMissingForm(asked.form) && trimmed) return judgeMeanMissing(asked, originalText, submissionId);
    if (isTimeForm(asked.form) && trimmed) return judgeTime(asked, originalText, submissionId);
    if (isFraction(asked) && trimmed) return judgeFraction(asked, originalText, submissionId);
    const equation = isEquation(identity.definitionId);
    const product = isProduct(identity.definitionId);
    const twoStep = isTwoStep(identity.definitionId);
    const bothSides = isBothSides(identity.definitionId);
    const missing = isMissingPart(identity.definitionId);
    const base = { validator: { name: missing ? "missing-part-answer" : bothSides ? "both-sides-answer" : twoStep ? "two-step-answer" : product ? "factor-answer" : equation ? "equation-answer" : "integer-answer", version: 1 }, submissionId };
    if (!/^[-−–]?[0-9]+$/.test(trimmed)) {
      return { ...base, status: "invalid-response", code: trimmed ? "invalid.notAnInteger" : "invalid.empty", values: { text: originalText } } satisfies ValidationResponse;
    }
    const v = Number(trimmed.replace(/^[−–]/, "-"));
    const operation = operationOf(asked);
    if (operation) return judgeInteger(asked, operation, v, submissionId);
    if (missing) {
      // specs/014 FR-001, in its precedence.
      const x = b - a;
      if (v === x) return { ...base, status: "correct", code: "bond.correct", values: { a, b, v, x } };
      const code = v === b ? "bond.total" : v === a + b ? "bond.added" : v === a ? "bond.part" : Math.abs(v - x) === 1 ? "bond.offByOne" : "bond.generic";
      return { ...base, status: "incorrect", code, values: { a, b, v } };
    }
    if (bothSides) {
      // specs/012 FR-004, in its precedence.
      const x = (b - c) / (a - d);
      if (v === x) return { ...base, status: "correct", code: "both.correct", values: { a, b, c, d, v, x } };
      const code =
        v === b - c ? "both.notShared" : v * a === b - c ? "both.ignoredRight" : v * (a + d) === b - c ? "both.addedBoxes" : v * (a - d) === b + c ? "both.addedWeights" : Math.abs(v - x) === 1 ? "both.offByOne" : "both.generic";
      return { ...base, status: "incorrect", code, values: { a, b, c, d, v } };
    }
    if (twoStep) {
      // specs/011 FR-004, in its precedence.
      const x = (b - c) / a;
      if (v === x) return { ...base, status: "correct", code: "two.correct", values: { a, b, c, v, x } };
      const code =
        v === b - c ? "two.notShared" : v * a === b + c ? "two.addedFirst" : (v + c) * a === b ? "two.divideFirst" : v === b - c - a ? "two.factorAsAddend" : Math.abs(v - x) === 1 ? "two.offByOne" : "two.generic";
      return { ...base, status: "incorrect", code, values: { a, b, c, v } };
    }
    if (product) {
      // specs/010 FR-003, in its precedence.
      const x = b / a;
      if (v === x) return { ...base, status: "correct", code: "fac.correct", values: { a, b, v, x } };
      const code = v === a * b ? "fac.multiplied" : v === b ? "fac.total" : v === b - a ? "fac.subtracted" : v === a ? "fac.factor" : Math.abs(v - x) === 1 ? "fac.offByOne" : "fac.generic";
      return { ...base, status: "incorrect", code, values: { a, b, v } };
    }
    if (equation) {
      // specs/009 FR-002, in its precedence.
      if (v === b - a) return { ...base, status: "correct", code: "eq.correct", values: { a, b, v, x: b - a } };
      const code = v === a + b ? "eq.added" : v === b ? "eq.total" : v === a ? "eq.addend" : Math.abs(v - (b - a)) === 1 ? "eq.offByOne" : "eq.generic";
      return { ...base, status: "incorrect", code, values: { a, b, v } };
    }
    if (v === a + b) return { ...base, status: "correct", code: "correct", values: { a, b, v, sum: a + b } };
    if (v === a || v === b) return { ...base, status: "incorrect", code: "add.oneGroup", values: { a, b, v } };
    return { ...base, status: "incorrect", code: "add.generic", values: { a, b, v } };
  };
  const record = createFakeRecord(instanceOf, (skillId) => skills.find((x) => x.id === skillId)?.ladder ?? []);
  /** As RequireSession: signed out is said before anything else. */
  const profileCall = async (method: Method, call: string) => {
    calls.push(call);
    await gate(method);
    if (!signedIn) throw new ApiError(401, "signed-out", "Signed out.");
  };
  /** The calls that name their learner do nothing in anyone else's session, as in the client. */
  const callAs = async (learnerId: string, method: Method, call: string = method) => {
    if (signedIn && signedIn.learnerId !== learnerId) throw new ApiError(400, "csrf", "Another learner is signed in.");
    await profileCall(method, call);
  };
  const api: PracticeApi & FakeControls = {
    calls,
    fail,
    refuse,
    devices,
    email,
    deleting,
    record,
    expire: () => {
      signedIn = null;
    },
    signInAs: (learnerId) => {
      signedIn = { learnerId, kept: false };
    },
    // Codes and passwords are never logged.
    resetByCode: async (learnerId, _recoveryCode, _newPassword, language) => {
      calls.push(`resetByCode ${learnerId} ${language}`);
      await gate("resetByCode");
      if (signedIn?.learnerId === learnerId) signedIn = null;
    },
    resetByEmail: async (learnerId, _emailCode, _newPassword, language) => {
      calls.push(`resetByEmail ${learnerId} ${language}`);
      await gate("resetByEmail");
      if (signedIn?.learnerId === learnerId) signedIn = null;
    },
    sendResetCode: async (learnerId, language) => {
      calls.push(`sendResetCode ${learnerId} ${language}`);
      await gate("sendResetCode");
    },
    sendForgottenIds: async (address, language) => {
      calls.push(`sendForgottenIds ${address} ${language}`);
      await gate("sendForgottenIds");
    },
    requestEmail: async (learnerId, address, language) => {
      await callAs(learnerId, "requestEmail", `requestEmail ${address} ${language}`);
      email.pending = address;
      wrongCodes = 0;
    },
    verifyEmail: async (learnerId, code) => {
      await callAs(learnerId, "verifyEmail");
      if (!email.pending || wrongCodes >= 3) throw new ApiError(400, "code-expired", "Refused.");
      if (code !== EMAIL_CODE) throw new ApiError(400, ++wrongCodes >= 3 ? "code-expired" : "no-match", "Refused.");
      email.verified = email.pending;
      delete email.pending;
    },
    cancelPendingEmail: async (learnerId) => {
      await callAs(learnerId, "cancelPendingEmail");
      delete email.pending;
    },
    removeEmail: async (learnerId) => {
      await callAs(learnerId, "removeEmail");
      delete email.verified;
      delete email.pending;
    },
    getSettings: async () => {
      await profileCall("getSettings", "getSettings");
      return { learnerId: signedIn!.learnerId, email: { ...email }, devices: { count: devices.length, lastUsed: [...devices] } };
    },
    changePassword: async (learnerId) => {
      await callAs(learnerId, "changePassword");
      devices.splice(1);
    },
    newRecoveryCodes: async (learnerId) => {
      await callAs(learnerId, "newRecoveryCodes");
      return { recoveryCodes: RECOVERY_CODES };
    },
    endAllSessions: async (learnerId) => {
      await callAs(learnerId, "endAllSessions");
      signedIn = null;
    },
    getExport: async (learnerId) => {
      await callAs(learnerId, "getExport");
      const exportedAt = "2026-12-16T09:00:00Z";
      return { exportedAt, text: JSON.stringify({ learnerId, exportedAt, ...record.read() }) };
    },
    deleteProfile: async (learnerId) => {
      await callAs(learnerId, "deleteProfile");
      deleting.add(learnerId);
      signedIn = null;
    },
    getRecord: async (learnerId) => {
      await profileCall("getRecord", "getRecord");
      if (signedIn!.learnerId !== learnerId) throw new ApiError(401, "signed-out", "Another learner is signed in.");
      return { learnerId, ...record.read() };
    },
    importGuest: async (learnerId, writeId, guestRecord) => {
      await callAs(learnerId, "importGuest", "importGuest");
      return record.importGuest(writeId, structuredClone(guestRecord));
    },
    sendWrites: async (learnerId, writes) => {
      await callAs(learnerId, "sendWrites", `sendWrites ${writes.map((w) => (w.kind === "event" ? (w.event.type === "support" ? w.event.kind : w.event.type) : w.kind)).join(",")}`);
      record.write(structuredClone(writes));
    },
    submitAnswer: async (learnerId, deliveryId, submissionId, originalText) => {
      await callAs(learnerId, "submitAnswer", `submitAnswer ${originalText}`);
      return record.submit(deliveryId, submissionId, originalText, (identity) => judge(identity, originalText, submissionId));
    },
    savePracticeState: async (learnerId, baseSeq, state, upToSeq) => {
      await callAs(learnerId, "savePracticeState", `savePracticeState ${state.draft}`);
      return record.savePractice(baseSeq, state, upToSeq);
    },
    saveCheckResume: async (learnerId, runId, baseSeq, resume, upToSeq) => {
      await callAs(learnerId, "saveCheckResume", `saveCheckResume ${resume.draft}`);
      return record.saveResume(runId, baseSeq, resume, upToSeq);
    },
    hold: (method) => held.add(method),
    release(method) {
      held.delete(method);
      waiting[method].splice(0).forEach((resolve) => resolve());
    },
    getSession: async () => {
      calls.push("getSession");
      await gate("getSession");
      return sessionDto();
    },
    startSetup: async () => {
      calls.push("startSetup");
      await gate("startSetup");
      offered = OFFERED_ID;
      return { offer: "offer-1", learnerId: offered };
    },
    // The password is never logged.
    setPassword: async (offer) => {
      calls.push(`setPassword ${offer}`);
      await gate("setPassword");
      if (options.passwordRefused) throw new ApiError(400, options.passwordRefused, "Refused.");
      if (idTaken) {
        offered = idTaken;
        idTaken = undefined;
        throw new ApiError(409, "id-taken", "Taken.", { offer: "offer-2", learnerId: offered });
      }
      return { setupToken: "setup-token", recoveryCodes: RECOVERY_CODES };
    },
    confirmSetup: async (setupToken, keep, guestRecord) => {
      calls.push(`confirmSetup ${setupToken} ${keep}${guestRecord ? " with work" : ""}`);
      await gate("confirmSetup");
      signedIn = { learnerId: offered, kept: keep };
      const added = guestRecord ? record.importGuest("setup", structuredClone(guestRecord)) : { added: 0, leftOut: 0 };
      return { learnerId: offered, import: added };
    },
    signIn: async (learnerId, _password, keep) => {
      calls.push(`signIn ${learnerId} ${keep}`);
      if (options.signInFails === "no-match") throw new ApiError(401, "no-match", "No match.");
      if (options.signInFails === "too-many-tries") throw new ApiError(429, "too-many-tries", "Too many tries.");
      signedIn = { learnerId, kept: keep };
      return { learnerId, cancelledDeletion: deleting.delete(learnerId) };
    },
    signOut: async (learnerId) => {
      if (signedIn && signedIn.learnerId !== learnerId) throw new ApiError(400, "csrf", "Another learner is signed in.");
      calls.push("signOut");
      await gate("signOut");
      signedIn = null;
    },
    getLessons: async () => {
      calls.push("getLessons");
      if (options.lessonsFail) throw new Error("unreachable");
      return lessonIds.map((id): LessonSummary => {
        const l = lessonFor(id);
        return { id: l.id, version: l.version, status: l.status, skills: l.skills, titles: l.titles, practice: l.practice, area: { id: "whole-numbers", name: { nb: "Hele tall", en: "Whole numbers" } } };
      });
    },
    getLesson: async (id) => {
      calls.push(`getLesson ${id}`);
      if (!lessonIds.includes(id)) throw new Error("unknown-lesson");
      return lessonFor(id);
    },
    getSkills: async () => {
      calls.push("getSkills");
      if (options.skillsFail) throw new Error("unreachable");
      return skills;
    },
    getSkill: async (id) => {
      calls.push(`getSkill ${id}`);
      await gate("getSkill");
      return skills.find((s) => s.id === id) ?? SKILL;
    },
    getPool: async (definitionId, version) => {
      calls.push(`getPool ${definitionId}@${version}`);
      if (!options.pool || options.poolFails) throw new Error("no pool");
      const fixed = definitionId === "numbers.addition.four-plus-four";
      return { definition: definitionId, version, questions: poolOf(definitionId).map(([a, b], i) => ({ seed: fixed ? null : `p${i}`, a, b })) };
    },
    getInstance: async (definitionId, version, seed) => {
      calls.push(`getInstance ${definitionId}@${version} ${seed ?? "-"}`);
      await gate("getInstance");
      if (options.instanceFails === "404") throw new ApiError(404, "unknown-definition", `Definition ${definitionId}@${version} is not defined.`);
      if (options.instanceFails === "network") throw new TypeError("Failed to fetch");
      const identity: Identity = { definitionId, version };
      if (seed !== null) identity.seed = seed;
      return instanceOf(identity);
    },
    getStep: async (identity, kind, index) => {
      calls.push(`getStep ${kind} ${index}`);
      await gate("getStep");
      const step = steps(instanceOf(identity), kind)[index];
      if (!step) throw new Error("unknown-step");
      return step;
    },
    validate: async (identity, originalText, submissionId, kind) => {
      if (kind !== answerKindOf(formOf(instanceOf(identity)))) throw new Error("invalid-artifact"); // as the service refuses it
      calls.push(`validate ${originalText}`);
      if (options.failValidate) throw new Error("unreachable");
      if (validateFailures > 0) {
        validateFailures--;
        throw new Error("unreachable");
      }
      await gate("validate");
      return judge(identity, originalText, submissionId);
    },
    getLessonContent: async (id, lang) => {
      calls.push(`getLessonContent ${id} ${lang}`);
      await gate("getLessonContent");
      if (!lessonIds.includes(id)) throw new Error("unknown-lesson");
      return { id, version: LESSON.version, language: lang, markdown: lessonMarkdown(lang) };
    },
    getVisualSteps: async (type, a, b, c, d) => {
      calls.push(`getVisualSteps ${type} ${a} ${b}${c === undefined ? "" : ` ${c}`}${d === undefined ? "" : ` ${d}`}`);
      await gate("getVisualSteps");
      if (isPowerForm(type)) return { type, a, b, steps: powerSteps(type, [a, b], "explanation") };
      if (isMultiplicationForm(type)) return { type, a, b, steps: multiplicationSteps(type, [a, b], "explanation") };
      if (isSignedForm(type)) return { type, a, b, steps: signedSteps(type, [a, b], "explanation") };
      if (isEquationForm(type)) return { type, a, b, c: c ?? 0, steps: equationSteps([a, b, c ?? 0], "explanation") };
      if (isOrderForm(type)) return { type, a, b, c: c ?? 0, steps: orderSteps(type, [a, b, c ?? 0], "explanation") };
      if (isCommonForm(type)) return { type, a, b, steps: commonSteps(type, a, b, "explanation") };
      if (isRoundForm(type)) return { type, a, b, steps: roundingSteps(a, b, "explanation") };
      if (isPlaceForm(type)) return { type, a, b, steps: placeSteps(a, b, "explanation") };
      if (isLengthForm(type)) return { type, a, b, c: c ?? 0, steps: lengthSteps(a, b, c ?? 0, "explanation") };
      if (isVolumeForm(type)) return { type, a, b, c: c ?? 0, steps: volumeSteps(a, b, c ?? 0, "explanation") };
      if (isMassForm(type)) return { type, a, b, c: c ?? 0, steps: massSteps(a, b, c ?? 0, "explanation") };
      if (isAngleForm(type)) return { type, a, b, c: c ?? 1, steps: angleSteps(a, b, c ?? 1, "explanation") };
      if (isMeanForm(type)) return { type, a, b, c: c ?? 0, steps: meanSteps(a, b, c ?? 0, "explanation") };
      if (isCuboidForm(type)) return { type, a, b, c: c ?? 1, steps: cuboidSteps(a, b, c ?? 1, "explanation") };
      if (isSurfaceForm(type)) return { type, a, b, c: c ?? 1, steps: surfaceSteps(a, b, c ?? 1, "explanation") };
      if (isTriangleAreaForm(type)) return { type, a, b, steps: triangleAreaSteps(a, b, "explanation") };
      if (isParallelogramAreaForm(type)) return { type, a, b, steps: parallelogramAreaSteps(a, b, "explanation") };
      if (isTrapezoidAreaForm(type)) return { type, a, b, c: c ?? 2, steps: trapezoidAreaSteps(a, b, c ?? 2, "explanation") };
      if (isSubstitutionForm(type)) return { type, a, b, c: c ?? 2, steps: substitutionSteps(a, b, c ?? 2, "explanation") };
      if (isRateForm(type)) return { type, a, b, c: c ?? 2, steps: rateSteps(a, b, c ?? 2, "explanation") };
      if (isRatioForm(type)) return { type, a, b, c: c ?? a + b, steps: ratioSteps(a, b, c ?? a + b, "explanation") };
      if (isDiscountForm(type)) return { type, a, b, steps: discountSteps(a, b, "explanation") };
      if (isMarkupForm(type)) return { type, a, b, steps: markupSteps(a, b, "explanation") };
      if (isDistanceForm(type)) return { type, a, b, steps: distanceSteps(a, b, "explanation") };
      if (isSlopeForm(type)) return { type, a, b, c: c ?? 0, d: d ?? 0, steps: slopeSteps(a, b, c ?? 0, d ?? 0, "explanation") };
      if (isInterceptForm(type)) return { type, a, b, c: c ?? 0, d: d ?? 0, steps: interceptSteps(a, b, c ?? 0, d ?? 0, "explanation") };
      if (isDataRangeForm(type)) return { type, a, b, c: c ?? 0, d: d ?? 0, steps: rangeSteps(a, b, c ?? 0, d ?? 0, "explanation") };
      if (isNumberSequenceForm(type)) return { type, a, b, c: c ?? 0, d: d ?? 0, steps: sequenceSteps(a, b, c ?? 0, d ?? 0, "explanation") };
      if (isMedianForm(type)) return { type, a, b, c: c ?? 0, d: d ?? 0, steps: medianSteps(a, b, c ?? 0, d ?? 0, "explanation") };
      if (isFindPercentForm(type)) return { type, a, b, steps: findPercentSteps(a, b, "explanation") };
      if (isProbabilityForm(type)) return { type, a, b, steps: probabilitySteps(a, b, "explanation") };
      if (isPercentWholeForm(type)) return { type, a, b, steps: percentWholeSteps(a, b, "explanation") };
      if (isCutPercentForm(type)) return { type, a, b, steps: cutPercentSteps(a, b, "explanation") };
      if (isRisePercentForm(type)) return { type, a, b, steps: risePercentSteps(a, b, "explanation") };
      if (isPerimeterSideForm(type)) return { type, a, b, steps: perimeterSideSteps(a, b, "explanation") };
      if (isAreaSideForm(type)) return { type, a, b, steps: areaSideSteps(a, b, "explanation") };
      if (isBoxHeightForm(type)) return { type, a, b, c: c ?? 1, steps: boxHeightSteps(a, b, c ?? 1, "explanation") };
      if (isMeanMissingForm(type)) return { type, a, b, c: c ?? 0, steps: meanMissingSteps(a, b, c ?? 0, "explanation") };
      if (isTimeForm(type)) return { type, a, b, c: c ?? 1, steps: timeSteps(a, b, c ?? 1, "explanation") };
      if (isDecimalSumForm(type)) return { type, a, b, steps: decimalSteps(a, b, "explanation") };
      if (isDecimalDifferenceForm(type)) return { type, a, b, steps: decimalDifferenceSteps(a, b, "explanation") };
      if (isDecimalProductForm(type)) return { type, a, b, steps: decimalProductSteps(a, b, "explanation") };
      if (isDecimalQuotientForm(type)) return { type, a, b, steps: decimalQuotientSteps(a, b, "explanation") };
      if (isDecimalShiftForm(type)) return { type, a, b, steps: decimalShiftSteps(a, b, "explanation") };
      if (isPlaceQuotientForm(type)) return { type, a, b, steps: placeQuotientSteps(a, b, "explanation") };
      if (isCircleForm(type)) return { type, a, b, steps: circleSteps(a, b, "explanation") };
      const topic = topicOf(type);
      if (topic) {
        const q = { a, b, ...(c === undefined ? {} : { c }), ...(d === undefined ? {} : { d }) };
        return { type, ...q, steps: topicSteps(topic, q, "explanation") };
      }
      if (isDecimalRoundForm(type)) return { type, a, b, steps: decimalRoundSteps(a, b, "explanation") };
      if (isFractionDecimalForm(type)) return { type, a, b, steps: fractionDecimalSteps(a, b, "explanation") };
      if (isDecimalFractionForm(type)) return { type, a, b, steps: decimalFractionSteps(a, b, "explanation") };
      if (isMixedFractionForm(type)) return { type, a, b, c: c ?? 1, steps: mixedFractionSteps(a, b, c ?? 1, "explanation") };
      if (isFractionMixedForm(type)) return { type, a, b, steps: fractionMixedSteps(a, b, "explanation") };
      if (isSimplifyForm(type)) return { type, a, b, steps: simplifySteps(a, b, "explanation") };
      if (isFractionTimesForm(type)) return { type, a, b, c: c ?? 1, steps: fractionTimesSteps(a, b, c ?? 1, "explanation") };
      if (isFractionShareForm(type)) return { type, a, b, c: c ?? 1, steps: fractionShareSteps(a, b, c ?? 1, "explanation") };
      if (isWholeByFractionForm(type)) return { type, a, b, c: c ?? 1, steps: wholeByFractionSteps(a, b, c ?? 1, "explanation") };
      if (isFractionQuotientForm(type)) return { type, a, b, c: c ?? 1, d: d ?? 2, steps: quotientSteps([a, b, c ?? 1, d ?? 2], "explanation") };
      if (isFractionProductForm(type)) return { type, a, b, c: c ?? 1, d: d ?? 2, steps: productSteps([a, b, c ?? 1, d ?? 2], "explanation") };
      if (isUnlikeForm(type)) return { type, a, b, c: c ?? 1, d: d ?? 2, steps: unlikeSteps(type, [a, b, c ?? 1, d ?? 2], "explanation") };
      if (isShapeForm(type)) return { type, a, b, ...(c === undefined ? {} : { c }), ...(d === undefined ? {} : { d }), steps: shapeSteps(type, [a, b, c, d], "explanation") };
      if (isPercentForm(type)) return { type, a, b, ...(c === undefined ? {} : { c }), steps: percentSteps(type, [a, b, c], "explanation") };
      if (c !== undefined) return { type, a, b, c, steps: fractionSteps(type as QuestionForm, [a, b, c], "explanation") };
      const identity: Identity = { definitionId: type === "make-ten" ? "numbers.addition.crossing-ten" : "numbers.addition.within-10", version: 1 };
      const instance = { ...instanceOf(identity), a, b, representations: { help: [type], explanation: [type] } };
      return { type, a, b, steps: steps(instance, "explanation") };
    },
    getTenFrameExplorer: async () => {
      calls.push("getTenFrameExplorer");
      await gate("getTenFrameExplorer");
      return { type: "ten-frame-explorer", states: Array.from({ length: 11 }, (_, filled) => ({ filled, partner: 10 - filled })) };
    },
    getNumberLineExplorer: async (start) => {
      calls.push(`getNumberLineExplorer ${start}`);
      await gate("getNumberLineExplorer");
      return numberLine(start);
    },
    getFractionExplorer: async (parts) => {
      calls.push(`getFractionExplorer ${parts}`);
      await gate("getFractionExplorer");
      return fractionExplorer(parts);
    },
    getEqualFractionsExplorer: async (a, b) => {
      calls.push(`getEqualFractionsExplorer ${a} ${b}`);
      await gate("getEqualFractionsExplorer");
      return equalFractions(a, b);
    },
    getPercentExplorer: async (coloured) => {
      calls.push(`getPercentExplorer ${coloured}`);
      await gate("getPercentExplorer");
      return percentExplorer(coloured);
    },
    getPercentBarExplorer: async (whole) => {
      calls.push(`getPercentBarExplorer ${whole}`);
      await gate("getPercentBarExplorer");
      return percentBar(whole);
    },
    getRectangleExplorer: async (measure, width, height) => {
      calls.push(`getRectangleExplorer ${measure} ${width} ${height}`);
      await gate("getRectangleExplorer");
      return rectangleExplorer(measure, width, height);
    },
    getSquareExplorer: async (side) => {
      calls.push(`getSquareExplorer ${side}`);
      await gate("getSquareExplorer");
      return squareExplorer(side);
    },
    getBalanceExplorer: async (a, b) => {
      calls.push(`getBalanceExplorer ${a} ${b}`);
      await gate("getBalanceExplorer");
      // The service's states (BalanceExplorer.cs), reproduced for the fake only.
      const states = [];
      for (let left = a; left >= 0; left--) {
        for (let right = b; right >= 0; right--) {
          const difference = b - a + left - right;
          const tilt = difference === 0 ? ("balanced" as const) : difference > 0 ? ("left-down" as const) : ("right-down" as const);
          states.push({ left, right, tilt, solved: left === 0 && tilt === "balanced" });
        }
      }
      return { type: "balance-explorer", a, b, states };
    },
    getBothSidesExplorer: async (a, c, d, b) => {
      calls.push(`getBothSidesExplorer ${a} ${c} ${d} ${b}`);
      await gate("getBothSidesExplorer");
      // The service's states (BothSidesExplorer.cs), reproduced for the fake only.
      const groups = a - d;
      const rest = b - c;
      const x = rest / groups;
      const states = [];
      for (let boxes = 0; boxes <= d; boxes++) {
        for (let weights = 0; weights <= c; weights++) {
          states.push({ leftBoxes: a - boxes, rightBoxes: d - boxes, left: c - weights, right: b - weights, each: 0, loose: b - weights, kept: false, solved: false });
        }
      }
      for (let each = 1; each <= x; each++) states.push({ leftBoxes: groups, rightBoxes: 0, left: 0, right: rest, each, loose: rest - groups * each, kept: false, solved: false });
      states.push({ leftBoxes: groups, rightBoxes: 0, left: 0, right: rest, each: x, loose: 0, kept: true, solved: true });
      return { type: "balance-both-sides-explorer", a, c, d, b, groups, sides: a * x + c, states };
    },
    getTwoStepExplorer: async (a, c, b) => {
      calls.push(`getTwoStepExplorer ${a} ${c} ${b}`);
      await gate("getTwoStepExplorer");
      // The service's states (TwoStepExplorer.cs), reproduced for the fake only.
      const rest = b - c;
      const x = rest / a;
      const states = [
        ...Array.from({ length: c }, (_, removed) => ({ left: c - removed, right: b - removed, each: 0, loose: b - removed, kept: false, solved: false })),
        ...Array.from({ length: x + 1 }, (_, each) => ({ left: 0, right: rest, each, loose: rest - a * each, kept: false, solved: false })),
        { left: 0, right: rest, each: x, loose: 0, kept: true, solved: true },
      ];
      return { type: "balance-two-step-explorer", a, c, b, states };
    },
    getSharingExplorer: async (a, b) => {
      calls.push(`getSharingExplorer ${a} ${b}`);
      await gate("getSharingExplorer");
      // The service's states (SharingExplorer.cs), reproduced for the fake only.
      const x = b / a;
      const states = Array.from({ length: x + 1 }, (_, each) => ({ each, loose: b - a * each, kept: false, solved: false }));
      states.push({ each: x, loose: 0, kept: true, solved: true });
      return { type: "balance-sharing-explorer", a, b, states };
    },
    getChecks: async () => {
      calls.push("getChecks");
      if (options.checksFail) throw new Error("unreachable");
      await gate("getChecks");
      return checks;
    },
    getCheck: async (id, version) => {
      calls.push(`getCheck ${id}@${version}`);
      if (options.checksFail) throw new Error("unreachable");
      const check = checks.find((c) => c.id === id && c.version === version);
      if (!check) throw new ApiError(404, "unknown-check", `Check ${id}@${version} is not defined.`);
      return check;
    },
    getAnswer: async (identity) => {
      calls.push(`getAnswer ${identity.definitionId}@${identity.version} ${identity.seed ?? "-"}`);
      await gate("getAnswer");
      if (options.answerFails) throw new Error("unreachable");
      // Every form, with its numbers, as the service answers (specs/013 FR-002).
      const instance = instanceOf(identity);
      const { a, b, c = 0, d = 0 } = instance;
      const form = instance.form ?? "addition";
      const value = isPercentForm(form) ? percentAnswer(instance) : isShapeForm(form) ? shapeAnswer(instance) : isPowerForm(form) ? powerAnswer(instance) : isMultiplicationForm(form) ? multiplicationAnswer(instance) : isSignedForm(form) ? signedAnswer(instance) : isEquationForm(form) ? equationAnswer(instance) : isCommonForm(form) ? commonAnswer(instance) : isRoundForm(form) ? roundingAnswer(instance) : isPlaceForm(form) ? placeAnswer(instance) : isLengthForm(form) ? lengthAnswer(instance) : isVolumeForm(form) ? volumeAnswer(instance) : isMassForm(form) ? massAnswer(instance) : isAngleForm(form) ? angleAnswer(instance) : isMeanForm(form) ? meanAnswer(instance) : isCuboidForm(form) ? cuboidAnswer(instance) : isSurfaceForm(form) ? surfaceAnswer(instance) : isTriangleAreaForm(form) ? triangleAreaAnswer(instance) : isParallelogramAreaForm(form) ? parallelogramAreaAnswer(instance) : isTrapezoidAreaForm(form) ? trapezoidAreaAnswer(instance) : isSubstitutionForm(form) ? substitutionAnswer(instance) : isRateForm(form) ? rateAnswer(instance) : isRatioForm(form) ? ratioAnswer(instance) : isDiscountForm(form) ? discountAnswer(instance) : isMarkupForm(form) ? markupAnswer(instance) : isDistanceForm(form) ? distanceAnswer(instance) : isSlopeForm(form) ? slopeAnswer(instance) : isInterceptForm(form) ? interceptAnswer(instance) : isDataRangeForm(form) ? rangeAnswer(instance) : isNumberSequenceForm(form) ? sequenceAnswer(instance) : isMedianForm(form) ? medianAnswer(instance) : isFindPercentForm(form) ? findPercentAnswer(instance) : isPercentWholeForm(form) ? percentWholeAnswer(instance) : isCutPercentForm(form) ? cutPercentAnswer(instance) : isRisePercentForm(form) ? risePercentAnswer(instance) : isPerimeterSideForm(form) ? perimeterSideAnswer(instance) : isAreaSideForm(form) ? areaSideAnswer(instance) : isBoxHeightForm(form) ? boxHeightAnswer(instance) : isMeanMissingForm(form) ? meanMissingAnswer(instance) : isTimeForm(form) ? timeAnswer(instance) : isOrderForm(form) ? orderAnswer(instance) : operationOf(instance) ? integerAnswer(instance) : form === "both-sides" ? (b - c) / (a - d) : form === "two-step" ? (b - c) / a : form === "unknown-factor" ? b / a : form === "unknown-addend" || form === "missing-part" ? b - a : a + b;
      const topic = topicOf(form);
      const answer: AnswerDto = { identity, a, b, form, answer: topic ? topicAnswer(topic, instance) : isCircleForm(form) ? decimalAnswer(circleHundredths(a, b)) : isDecimalRoundForm(form) ? decimalRoundAnswer(a, b) : isDecimalShiftForm(form) ? decimalAnswer((a * b) / 100) : isDecimalSumForm(form) ? decimalAnswer(a + b) : isDecimalDifferenceForm(form) ? decimalAnswer(a - b) : isDecimalProductForm(form) ? decimalAnswer((a * b) / 100) : isDecimalQuotientForm(form) || isPlaceQuotientForm(form) ? decimalAnswer((a * 100) / b) : isFractionDecimalForm(form) ? fractionDecimalAnswer(a, b) : isDecimalFractionForm(form) ? decimalFractionAnswer(a, b) : isMixedFractionForm(form) ? mixedFractionAnswer(a, b, instance.c ?? 1) : isFractionMixedForm(form) ? fractionMixedAnswer(a, b) : isSimplifyForm(form) ? simplifyAnswer(a, b) : isFractionTimesForm(form) ? fractionTimesAnswer(a, b, c ?? 1) : isFractionShareForm(form) ? fractionShareAnswer(a, b, c ?? 1) : isWholeByFractionForm(form) ? wholeByFractionAnswer(a, b, c ?? 1) : isFractionQuotientForm(form) ? quotientAnswer([a, b, c, d]) : isFractionProductForm(form) ? productAnswer([a, b, c, d]) : isUnlikeForm(form) ? unlikeAnswer(form, [a, b, c, d]) : isProbabilityForm(form) ? probabilityAnswer(instance) : isFraction(instance) ? fractionAnswer(instance) : { kind: "integer", value } };
      if (instance.c !== undefined) answer.c = instance.c;
      if (instance.d !== undefined) answer.d = instance.d;
      return answer;
    },
  };
  return api;
}

/** The canonical ordered pairs of the fake's variations, as the generator enumerates them (specs/005 pools). */
export function canonicalPool(definitionId: string): [number, number][] {
  if (definitionId === "numbers.addition.four-plus-four") return [[4, 4]];
  const [min, max] = definitionId.includes("crossing") ? [11, 18] : definitionId.includes("within-10") ? [2, 10] : [8, 8];
  const pool: [number, number][] = [];
  for (let a = 1; a <= 9; a++) for (let b = 1; b <= 9; b++) if (a + b >= min && a + b <= max) pool.push([a, b]);
  return pool;
}

/** A storage that throws, to exercise the memory fallback. */
export function brokenStorage<T>() {
  return {
    load: () => ({ value: null as T | null, kept: false, discarded: false }),
    save: () => false,
    clear: () => undefined,
  };
}
