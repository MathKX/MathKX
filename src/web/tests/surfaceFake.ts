// What the service gives for the surface area of a box (specs/035), for the fake API: instances, steps, judgements,
// and answers. A question gives a box a long, b wide, and c high, in cm, and asks for its surface area in cm².
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number]> = {
  "geometry.cuboid-surface-area.surface-small": [4, 2, 3], // 52 cm²: faces of 8, 12, and 6
  "geometry.cuboid-surface-area.surface-medium": [4, 5, 2],
  "geometry.cuboid-surface-area.surface-large": [8, 2, 7],
};

export const isSurfaceForm = (form: string | undefined) =>
  form === "cuboid-surface";

/** A skill whose practice starts on the one definition named. */
export const surfaceSkill = (definition: string): SkillDto => ({
  id: "geometry.cuboid-surface-area",
  name: { nb: "Overflaten av en boks", en: "The surface area of a box" },
  prerequisites: [],
  ladder: [
    {
      definition,
      version: 1,
      description: { nb: "Overflate", en: "Surface area" },
    },
  ],
  definitions: [`${definition}@1`],
});

export function surfaceInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: "geometry.cuboid-surface-area",
    a,
    b,
    c,
    prompt: `surface(${a}, ${b}, ${c})`,
    form: "cuboid-surface",
    representations: {
      help: ["cuboid-faces"],
      explanation: ["cuboid-faces"],
    },
    generator: { name: "cuboid-surface", version: 1 },
    validator: { name: "cuboid-surface-answer", version: 1 },
    lessons: [],
  };
}

export const surfaceAnswer = ({
  a,
  b,
  c,
}: Pick<InstanceDto, "a" | "b" | "c">) =>
  2 * (a * b + a * (c ?? 1) + b * (c ?? 1));

/** StepModels.CuboidFaces. */
export function surfaceSteps(
  a: number,
  b: number,
  c: number,
  kind: StepKind,
): StepDto[] {
  const box = { length: a, width: b, height: c };
  const top = a * b;
  const front = a * c;
  const side = b * c;
  const x = 2 * (top + front + side);
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "cuboid-faces",
    index,
    count: 5,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, box, "explain.surface.start", {}),
    step(1, false, { ...box, face: "top", top }, "explain.surface.top", {
      a,
      b,
      area: top,
      pair: 2 * top,
    }),
    step(
      2,
      false,
      { ...box, face: "front", top, front },
      "explain.surface.front",
      { a, c, area: front, pair: 2 * front },
    ),
    step(
      3,
      false,
      { ...box, face: "side", top, front, side },
      "explain.surface.side",
      { b, c, area: side, pair: 2 * side },
    ),
    step(4, true, { ...box, top, front, side, x }, "explain.surface.solved", {
      top: 2 * top,
      front: 2 * front,
      side: 2 * side,
      x,
    }),
  ];
}

/** SignedAnswerValidator.CuboidSurface and CuboidSurface.Slip. */
export function judgeSurface(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const c = instance.c ?? 1;
  const base = { validator, submissionId };
  // The answer may end in its unit (PR 116 review).
  const measured = text.trim();
  const unit = ["cm^2", "cm²", "cm2"].find((u) => measured.endsWith(u));
  const trimmed = (
    unit === undefined ? measured : measured.slice(0, -unit.length)
  )
    .trim()
    .replace(/^[−–]/, "-");
  if (
    !/^-?\d+$/.test(trimmed) ||
    Number(trimmed) < -2147483648 ||
    Number(trimmed) > 2147483647
  )
    return {
      ...base,
      status: "invalid-response",
      code: "invalid.notAnInteger",
      values: { text },
    };
  const v = Number(trimmed);
  const faces = [a * b, a * c, b * c];
  const x = 2 * (a * b + a * c + b * c);
  const values = { a, b, v, c };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "surface.correct",
      values: { ...values, x },
    };
  const named =
    v === x / 2
      ? "half"
      : v === a * b * c
        ? "volume"
        : faces.includes(v)
          ? "face"
          : faces.some((f) => v === 2 * f)
            ? "pair"
            : "generic";
  return { ...base, status: "incorrect", code: `surface.${named}`, values };
}
