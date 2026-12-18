// What the service gives for equations with negative numbers (specs/023), for the fake API: instances, steps, judgements,
// and answers. A question is ax + c = b.
import type { Identity, InstanceDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";
import { equationText } from "../src/components/math/EquationSteps";

const DEFINITIONS: Record<string, [number, number, number]> = {
  "algebra.linear-equations.undo-a-sum": [1, 7, 3], // x + 7 = 3
  "algebra.linear-equations.undo-a-product": [-3, 0, 12], // −3x = 12
  "algebra.linear-equations.two-steps": [2, -5, -11], // 2x − 5 = −11
};

/** A skill whose practice starts on the one definition named. */
export const equationSkill = (definition: string): SkillDto => ({
  id: "algebra.linear-equations",
  name: { nb: "Likninger med negative tall", en: "Equations with negative numbers" },
  prerequisites: [],
  ladder: [{ definition, version: 1, description: { nb: "Likninger", en: "Equations" } }],
  definitions: [`${definition}@1`],
});

export const isEquationForm = (form: string | undefined) => form === "signed-equation";

export function equationInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, c, b] = known;
  return {
    identity,
    skill: "algebra.linear-equations",
    a,
    b,
    c,
    prompt: equationText(a, c, b),
    form: "signed-equation",
    representations: { help: ["inverse-steps"], explanation: ["inverse-steps"] },
    generator: { name: "signed-equation", version: 1 },
    validator: { name: "signed-equation-answer", version: 1 },
    lessons: [],
  };
}

export const equationAnswer = ({ a, b, c = 0 }: Pick<InstanceDto, "a" | "b" | "c">) => (b - c) / a;

/** StepModels.InverseSteps. */
export function equationSteps([a, b, c]: [number, number, number], kind: StepKind): StepDto[] {
  const x = (b - c) / a;
  const rows: number[][] = [[a, c, b]];
  const ops: string[] = [];
  const by: number[] = [];
  const snapshot = (solved: boolean) => ({ rows: rows.map((r) => [...r]), ops: [...ops], by: [...by], ...(solved ? { x } : {}) });
  const n = Math.abs(c);
  const raw: { reveals: boolean; visual: Record<string, unknown>; text: { code: string; values: Record<string, number> } }[] = [
    {
      reveals: false,
      visual: snapshot(false),
      text: { code: `explain.inverseSteps.${c > 0 ? "showSubtract" : c < 0 ? "showAdd" : "showDivide"}`, values: { a, b, c, n } },
    },
  ];
  if (c !== 0) {
    ops.push(c > 0 ? "subtract" : "add");
    by.push(n);
    rows.push([a, 0, b - c]);
    const solved = a === 1;
    const code = solved ? (c > 0 ? "solvedSubtract" : "solvedAdd") : c > 0 ? "subtracted" : "added";
    raw.push({ reveals: solved, visual: snapshot(solved), text: { code: `explain.inverseSteps.${code}`, values: { a, n, ...(solved ? { x } : {}) } } });
  }
  if (a !== 1) {
    ops.push("divide");
    by.push(a);
    rows.push([1, 0, x]);
    raw.push({ reveals: true, visual: snapshot(true), text: { code: "explain.inverseSteps.solvedDivide", values: { a, r: b - c, x } } });
  }
  return raw.map((s, index) => ({ kind, representation: "inverse-steps", index, count: raw.length, ...s }));
}

/** SignedAnswerValidator.Equation. */
export function judgeEquation(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, c = 0, validator } = instance;
  const base = { validator, submissionId };
  const trimmed = text.trim().replace("−", "-");
  if (!/^-?\d+$/.test(trimmed)) return { ...base, status: "invalid-response", code: "invalid.notAnInteger", values: { text } };
  const v = Number(trimmed);
  const x = equationAnswer(instance);
  const values = { a, b, c, v };
  if (v === x) return { ...base, status: "correct", code: "lineq.correct", values: { ...values, x } };
  const divided = (n: number) => (n % a === 0 ? n / a : undefined);
  const first = divided(b);
  const slip =
    v === -x ? "sign" : divided(b + c) === v ? "addend" : (b - c) * a === v ? "multiplied" : first !== undefined && first - c === v ? "order" : "generic";
  return { ...base, status: "incorrect", code: `lineq.${slip}`, values };
}
