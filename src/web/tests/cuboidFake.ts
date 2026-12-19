// What the service gives for the volume of a box (specs/034), for the fake API: instances, steps, judgements, and
// answers. A question gives a box a long, b wide, and c high, in cm, and asks for its volume in cm³.
import type {
  Identity,
  InstanceDto,
  SkillDto,
  StepDto,
  StepKind,
  ValidationResponse,
} from "../src/api/types";

const DEFINITIONS: Record<string, [number, number, number]> = {
  "geometry.cuboid-volume.cuboid-small": [4, 2, 3], // 24 cm³, a layer of 8
  "geometry.cuboid-volume.cuboid-medium": [3, 5, 4],
  "geometry.cuboid-volume.cuboid-large": [8, 3, 6],
};

export const isCuboidForm = (form: string | undefined) =>
  form === "cuboid-volume";

/** A skill whose practice starts on the one definition named. */
export const cuboidSkill = (definition: string): SkillDto => ({
  id: "geometry.cuboid-volume",
  name: { nb: "Volum av en boks", en: "The volume of a box" },
  prerequisites: [],
  ladder: [
    { definition, version: 1, description: { nb: "Volum", en: "Volume" } },
  ],
  definitions: [`${definition}@1`],
});

export function cuboidInstance(identity: Identity): InstanceDto | undefined {
  const known = DEFINITIONS[identity.definitionId];
  if (!known) return undefined;
  const [a, b, c] = known;
  return {
    identity,
    skill: "geometry.cuboid-volume",
    a,
    b,
    c,
    prompt: `cuboid(${a}, ${b}, ${c})`,
    form: "cuboid-volume",
    representations: {
      help: ["cuboid-layers"],
      explanation: ["cuboid-layers"],
    },
    generator: { name: "cuboid-volume", version: 1 },
    validator: { name: "cuboid-volume-answer", version: 1 },
    lessons: [],
  };
}

export const cuboidAnswer = ({ a, b, c }: Pick<InstanceDto, "a" | "b" | "c">) =>
  a * b * (c ?? 1);

/** StepModels.CuboidLayers. */
export function cuboidSteps(
  a: number,
  b: number,
  c: number,
  kind: StepKind,
): StepDto[] {
  const box = { length: a, width: b, height: c };
  const base = a * b;
  const x = base * c;
  const step = (
    index: number,
    reveals: boolean,
    visual: Record<string, unknown>,
    code: string,
    values: Record<string, number | string>,
  ): StepDto => ({
    kind,
    representation: "cuboid-layers",
    index,
    count: 3,
    reveals,
    visual,
    text: { code, values },
  });
  return [
    step(0, false, box, "explain.cuboid.start", {}),
    c === 1
      ? step(1, false, { ...box, layer: true }, "explain.cuboid.oneLayer", {
          a,
          b,
        })
      : step(1, false, { ...box, base }, "explain.cuboid.base", { a, b, base }),
    step(2, true, { ...box, base, x }, "explain.cuboid.solved", { base, c, x }),
  ];
}

/** SignedAnswerValidator.CuboidVolume and Cuboid.Slip. */
export function judgeCuboid(
  instance: InstanceDto,
  text: string,
  submissionId: string,
): ValidationResponse {
  const { a, b, validator } = instance;
  const c = instance.c ?? 1;
  const base = { validator, submissionId };
  // The answer may end in its unit (PR 116 review).
  const measured = text.trim();
  const unit = ["cm^3", "cm³", "cm3"].find((u) => measured.endsWith(u));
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
  const x = a * b * c;
  const values = { a, b, v, c };
  if (v === x)
    return {
      ...base,
      status: "correct",
      code: "cuboid.correct",
      values: { ...values, x },
    };
  const named =
    v === a * b || v === a * c || v === b * c
      ? "face"
      : v === a + b + c
        ? "added"
        : v === 2 * (a * b + b * c + a * c)
          ? "surface"
          : "generic";
  return { ...base, status: "incorrect", code: `cuboid.${named}`, values };
}
