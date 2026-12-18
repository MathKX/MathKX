// What the service gives for area and perimeter (specs/018), for the fake API: instances, steps, judgements, and the
// rectangle explorers.
import type { Identity, InstanceDto, QuestionForm, RectangleExplorerDto, SkillDto, StepDto, StepKind, ValidationResponse } from "../src/api/types";

type Numbers = [a: number, b: number, c?: number | undefined, d?: number | undefined];

const DEFINITIONS: Record<string, { form: QuestionForm; numbers: Numbers }> = {
  "geometry.perimeter.count-around": {
    form: "grid-perimeter",
    numbers: [5, 3],
  },
  "geometry.perimeter.from-sides": { form: "side-perimeter", numbers: [7, 4] },
  "geometry.area.count-squares": { form: "grid-area", numbers: [6, 4] },
  "geometry.area.from-sides": { form: "side-area", numbers: [7, 4] },
  "geometry.area-perimeter.l-area": { form: "l-area", numbers: [7, 5, 2, 1] },
  "geometry.area-perimeter.l-perimeter": {
    form: "l-perimeter",
    numbers: [7, 5, 4, 3],
  },
};
const REPRESENTATION: Partial<Record<QuestionForm, string>> = {
  "grid-perimeter": "grid-rectangle",
  "grid-area": "grid-rectangle",
  "side-perimeter": "side-rectangle",
  "side-area": "side-rectangle",
  "l-area": "grid-l-shape",
  "l-perimeter": "grid-l-shape",
};
const PREFIX: Partial<Record<QuestionForm, string>> = {
  "grid-perimeter": "around",
  "side-perimeter": "perimeter",
  "grid-area": "squares",
  "side-area": "area",
  "l-area": "split",
  "l-perimeter": "outline",
};

/** A skill whose practice starts on the one definition named. */
export const shapeSkill = (definition: string): SkillDto => {
  const id = definition.slice(0, definition.lastIndexOf("."));
  return {
    id,
    name: { nb: "Areal", en: "Area" },
    prerequisites: [],
    ladder: [{ definition, version: 1, description: { nb: "Areal", en: "Area" } }],
    definitions: [`${definition}@1`],
  };
};

export const isShapeForm = (form: string | undefined): form is QuestionForm => form !== undefined && form in REPRESENTATION;

export function shapeInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const { form } = known;
  const [a, b, c, d] = known.numbers;
  const representation = REPRESENTATION[form] ?? "";
  const shaped = form === "l-area" || form === "l-perimeter";
  return {
    identity,
    skill: identity.definitionId.slice(0, identity.definitionId.lastIndexOf(".")),
    a,
    b,
    ...(c === undefined ? {} : { c }),
    ...(d === undefined ? {} : { d }),
    prompt: form === "l-area" ? `${a} · ${b} − ${c} · ${d}` : form.endsWith("area") ? `${a} · ${b}` : `2 · (${a} + ${b})`,
    form,
    representations: { help: [representation], explanation: [representation] },
    generator: { name: shaped ? "l-shape" : "rectangle", version: 1 },
    validator: { name: `${form}-answer`, version: 1 },
    lessons: [],
  };
}

export const shapeAnswer = ({ form, a, b, c = 0, d = 0 }: Pick<InstanceDto, "form" | "a" | "b" | "c" | "d">): number =>
  form === "l-area" ? a * b - c * d : form === "grid-area" || form === "side-area" ? a * b : 2 * (a + b);

/** StepModels.GridPerimeter, GridArea, SidePerimeter, SideArea, LArea, and LPerimeter. */
export function shapeSteps(form: QuestionForm, [a, b, c = 0, d = 0]: Numbers, kind: StepKind): StepDto[] {
  const x = shapeAnswer({ form, a, b, c, d });
  const step = (visual: Record<string, unknown>, code: string, values: Record<string, number>) => ({
    reveals: "x" in visual,
    visual,
    text: { code: `explain.${code}`, values },
  });
  const steps = () => {
    const grid = (mark: string) => ({ width: a, height: b, mark });
    const sketch = (labels: string, squares: boolean) => ({
      width: a,
      height: b,
      labels,
      squares,
    });
    const shape = (mark: string) => ({
      width: a,
      height: b,
      cutWidth: c,
      cutHeight: d,
      mark,
    });
    switch (form) {
      case "grid-perimeter":
        return [
          step(grid("none"), "gridRectangle.around", {}),
          step(grid("sides"), "gridRectangle.sides", { a, b }),
          step({ ...grid("all"), x }, "gridRectangle.solvedPerimeter", {
            a,
            b,
            x,
          }),
        ];
      case "grid-area":
        return [
          step(grid("none"), "gridRectangle.cover", {}),
          step(grid("rows"), "gridRectangle.rows", { a, b }),
          step({ ...grid("rows"), x }, "gridRectangle.solvedArea", { a, b, x }),
        ];
      case "side-perimeter":
        return [
          step(sketch("two", false), "sideRectangle.show", { a, b }),
          step(sketch("four", false), "sideRectangle.opposite", { a, b }),
          step({ ...sketch("four", false), x }, "sideRectangle.solvedPerimeter", { a, b, x }),
        ];
      case "side-area":
        return [
          step(sketch("two", false), "sideRectangle.show", { a, b }),
          step(sketch("two", true), "sideRectangle.squares", { a, b }),
          step({ ...sketch("two", true), x }, "sideRectangle.solvedArea", {
            a,
            b,
            x,
          }),
        ];
      case "l-area": {
        const [bottom, top] = [a * (b - d), (a - c) * d];
        return [
          step(shape("none"), "lShape.showArea", {}),
          step(shape("split"), "lShape.split", {}),
          step({ ...shape("parts"), bottom, top }, "lShape.parts", {
            bottomWidth: a,
            bottomHeight: b - d,
            bottom,
            topWidth: a - c,
            topHeight: d,
            top,
          }),
          step({ ...shape("parts"), bottom, top, x }, "lShape.solvedArea", {
            bottom,
            top,
            x,
          }),
        ];
      }
      default: {
        const sides = [a, b - d, c, d, a - c, b];
        const named = Object.fromEntries(sides.map((s, i) => [`s${i + 1}`, s]));
        return [
          step(shape("none"), "lShape.showPerimeter", {}),
          step({ ...shape("sides"), sides }, "lShape.sides", named),
          step({ ...shape("sides"), sides, x }, "lShape.solvedPerimeter", {
            ...named,
            x,
          }),
        ];
      }
    }
  };
  const raw = steps();
  return raw.map((s, index) => ({
    kind,
    representation: REPRESENTATION[form] ?? "",
    index,
    count: raw.length,
    ...s,
  }));
}

const UNITS: Partial<Record<QuestionForm, string[]>> = {
  "side-perimeter": ["cm"],
  "side-area": ["cm^2", "cm²", "cm2"],
};

/** ShapeAnswerValidator, for the slips the tests ask about; every other wrong answer is generic. */
export function judgeShape(instance: InstanceDto, text: string, submissionId: string): ValidationResponse {
  const { a, b, c, d, validator } = instance;
  const form = instance.form ?? "addition";
  const base = { validator, submissionId };
  const prefix = PREFIX[form];
  const trimmed = text.trim();
  const unit = (UNITS[form] ?? []).find((u) => trimmed.endsWith(u));
  const digits = (unit === undefined ? trimmed : trimmed.slice(0, -unit.length)).trim();
  if (!/^\d+$/.test(digits))
    return {
      ...base,
      status: "invalid-response",
      code: "invalid.notAnInteger",
      values: { text },
    };
  const v = Number(digits);
  const x = shapeAnswer(instance);
  const numbers = {
    a,
    b,
    ...(c === undefined ? {} : { c }),
    ...(d === undefined ? {} : { d }),
    v,
  };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: `${prefix}.correct`,
      values: { ...numbers, x },
    };
  if ((form === "grid-perimeter" || form === "side-perimeter") && v === a * b)
    return {
      ...base,
      status: "incorrect",
      code: `${prefix}.area`,
      values: numbers,
    };
  if ((form === "grid-perimeter" || form === "side-perimeter") && v === a + b)
    return {
      ...base,
      status: "incorrect",
      code: `${prefix}.half`,
      values: numbers,
    };
  if ((form === "grid-area" || form === "side-area") && v === 2 * (a + b))
    return {
      ...base,
      status: "incorrect",
      code: `${prefix}.perimeter`,
      values: numbers,
    };
  if (form === "l-perimeter" && (v === a * b - (c ?? 0) * (d ?? 0) || v === a * b))
    return { ...base, status: "incorrect", code: "outline.area", values: numbers };
  if (form === "l-area" && v === a * b)
    return {
      ...base,
      status: "incorrect",
      code: "split.whole",
      values: numbers,
    };
  return {
    ...base,
    status: "incorrect",
    code: `${prefix}.generic`,
    values: numbers,
  };
}

export const rectangleExplorer = (measure: "perimeter" | "area" | "times", width: number, height: number): RectangleExplorerDto => ({
  type: `${measure}-explorer`,
  width,
  height,
  states: Array.from({ length: 100 }, (_, i) => {
    const [w, h] = [Math.floor(i / 10) + 1, (i % 10) + 1];
    return { width: w, height: h, perimeter: 2 * (w + h), area: w * h };
  }),
});
