import assert from "node:assert/strict";
import { cp, mkdir, mkdtemp, readFile, realpath, rm, writeFile } from "node:fs/promises";
import os from "node:os";
import path from "node:path";
import { spawnSync } from "node:child_process";
import { fileURLToPath } from "node:url";
import test from "node:test";
import { FORM_LIMITS, FORM_RELATIONS, feasible } from "./lib/quantities.mjs";
import { seedsCover } from "./lib/seeds.mjs";

const repoRoot = fileURLToPath(new URL("../", import.meta.url));
const validator = path.join(repoRoot, "tools/validate-content.mjs");
const exercisePath = "content/exercises/examples/linear-equation-basic.json";
const json = async (rel) => JSON.parse(await readFile(path.join(repoRoot, rel), "utf8"));
const baseExercise = await json(exercisePath);
const baseWithin10 = await json("content/exercises/numbers/addition-within-10.json");
const baseCrossingTen = await json("content/exercises/numbers/addition-crossing-ten.json");
const baseFourPlusFour = await json("content/exercises/numbers/addition-4-plus-4.json");
// The skill as it stood before its own practice (specs/014), so the pilot fixture needs no missing-part definition.
const baseBonds = { ...(await json("content/skills/numbers.number-bonds-to-ten.json")), ladder: undefined };
const baseMissingPart = await json("content/exercises/numbers/missing-part-to-ten.json");
const baseAddition = await json("content/skills/numbers.addition-within-20.json");
const baseCheck = await json("content/checks/numbers/addition-within-20.json");
const ADD_CODES = baseWithin10.misconceptionCodes;

// Each test invokes the real CLI against an isolated repository-shaped fixture that holds the
// schemas, the five registries, one 0.1 skill and exercise. Helpers add pilot content on demand.
async function fixture(t) {
  const tempRoot = await realpath(os.tmpdir());
  const root = await mkdtemp(path.join(tempRoot, "mathkx-validator-"));
  t.after(async () => {
    const resolved = await realpath(root);
    assert.equal(path.dirname(resolved), tempRoot);
    assert.ok(path.basename(resolved).startsWith("mathkx-validator-"));
    await rm(resolved, { recursive: true, force: true });
  });
  await cp(path.join(repoRoot, "schemas"), path.join(root, "schemas"), { recursive: true });
  await cp(path.join(repoRoot, "content/registry"), path.join(root, "content/registry"), { recursive: true });
  async function write(relativePath, value) {
    const target = path.join(root, relativePath);
    await mkdir(path.dirname(target), { recursive: true });
    await writeFile(target, JSON.stringify(value));
  }
  async function writeText(relativePath, text) {
    const target = path.join(root, relativePath);
    await mkdir(path.dirname(target), { recursive: true });
    await writeFile(target, text);
  }
  async function skill(id, prerequisites = [], filename = `${id}.json`, extra = {}) {
    await write(`content/skills/${filename}`, {
      $schema: "../../schemas/skill.schema.json", schemaVersion: "0.1", id, name: { nb: id, en: id }, prerequisites, ...extra,
    });
  }
  async function registry(kind, mutate) {
    const file = `content/registry/${kind}.json`;
    const data = JSON.parse(await readFile(path.join(root, file), "utf8"));
    mutate(data);
    await write(file, data);
  }
  async function definition(filename, data) {
    await write(`content/exercises/numbers/${filename}.json`, data);
  }
  async function pilot({ ladder = true } = {}) {
    await write("content/skills/numbers.number-bonds-to-ten.json", baseBonds);
    await write("content/skills/numbers.addition-within-20.json", ladder ? baseAddition : { ...baseAddition, ladder: undefined });
    await definition("addition-within-10", baseWithin10);
    await definition("addition-crossing-ten", baseCrossingTen);
    await definition("addition-4-plus-4", baseFourPlusFour);
  }
  // Every lesson the helper adds is put in one area, in the order added, so each fixture is whole (specs/105).
  const listed = [];
  const areas = (list) => write("content/lesson-areas.json", {
    $schema: "../schemas/lesson-areas.schema.json", schemaVersion: "0.1-pilot",
    areas: list.map(([id, ...lessons]) => ({ id, name: { nb: id, en: id }, lessons })),
  });
  async function lesson(id, { json: meta = {}, nb = NB, en = EN, files = {} } = {}) {
    const folder = `content/lessons/${id}`;
    await write(`${folder}/lesson.json`, { ...baseLesson(id), ...meta });
    if (nb !== null) await writeText(`${folder}/nb.md`, nb);
    if (en !== null) await writeText(`${folder}/en.md`, en);
    await writeText(`${folder}/assets/ten-frame-3-7.svg`, "<svg xmlns='http://www.w3.org/2000/svg'/>");
    for (const [name, content] of Object.entries(files)) await writeText(`${folder}/${name}`, content);
    if (!listed.includes(id)) listed.push(id);
    await areas([["all", ...listed]]);
  }
  await skill("algebra.linear-equations");
  await write(exercisePath, baseExercise);
  return {
    root, write, writeText, skill, registry, definition, pilot, lesson, areas,
    run() {
      const result = spawnSync(process.execPath, [validator, "--root", root], { encoding: "utf8", timeout: 30000 });
      assert.ifError(result.error);
      return { status: result.status, output: result.stdout + result.stderr };
    },
  };
}

function expectFailure(result, ...patterns) {
  assert.equal(result.status, 1, result.output);
  for (const pattern of patterns) assert.match(result.output, pattern);
  assert.doesNotMatch(result.output, /Validation tooling error/);
}
function expectPass(result, ...patterns) {
  assert.equal(result.status, 0, result.output);
  for (const pattern of patterns) assert.match(result.output, pattern);
}

const baseLesson = (id) => ({
  $schema: "../../../schemas/lesson.schema.json", schemaVersion: "0.1-pilot", id, version: 1, status: "pilot",
  skills: ["numbers.number-bonds-to-ten", "numbers.addition-within-20"],
  practice: [{ definition: "numbers.addition.within-10", version: 1 }],
  visuals: ["ten-frame-explorer", "make-ten"],
  translations: { nb: "nb.md", en: "en.md" },
});

const NB = `---
title: Tiervenner
objective: Du lærer tiervennene.
---

## Hva er tiervenner? {#what}

Tre og sju er tiervenner: $3 + 7 = 10$.

| Par | Regnestykke |
| --- | --- |
| 3 og 7 | $3 + 7 = 10$ |

![En tierramme.](assets/ten-frame-3-7.svg)

:::visual{type="ten-frame-explorer" start="3"}
:::

## Hvorfor? {#why}

:::example{title="Eksempel: 8 + 5" id="example"}
Først til ti: $8 + 5 = 13$.
:::

:::visual{type="make-ten" a="8" b="5"}
:::

## Øv {#practice}

:::practice{definition="numbers.addition.within-10" version="1"}
:::
`;

const EN = `---
title: Number bonds to ten
objective: You learn the number bonds to ten.
---

## What are number bonds? {#what}

Three and seven are a bond: $3 + 7 = 10$.

| Pair | Sum |
| --- | --- |
| 3 and 7 | $3 + 7 = 10$ |

![A ten-frame.](assets/ten-frame-3-7.svg)

:::visual{type="ten-frame-explorer" start="3"}
:::

## Why? {#why}

:::example{title="Example: 8 + 5" id="example"}
Make ten first: $8 + 5 = 13$.
:::

:::visual{type="make-ten" a="8" b="5"}
:::

## Practise {#practice}

:::practice{definition="numbers.addition.within-10" version="1"}
:::
`;

// ---------------------------------------------------------------------------------------------
// Existing behaviour (0.1 skills and exercises)

test("knows which sizes of family the service's seeds reach every question of", () => {
  // BoundedSamplerTests holds the same sizes.
  for (const [size, all] of [[0, false], [1, true], [4681, true], [4682, false], [6561, true], [8000, false], [65537, false]]) assert.equal(seedsCover(size), all, `${size}`);
  assert.equal(feasible("long-product", { first: [11, 99], second: [11, 99] }), true); // 6561 questions
});

test("accepts a valid definition and referenced skill", async (t) => {
  const f = await fixture(t);
  expectPass(f.run(), /1 skill\(s\), 0 lesson\(s\), 1 definition\(s\), 0 check\(s\), 5 registries/);
});

for (const changedParameters of [false, true]) {
  test(`rejects duplicate exercise ID/version with ${changedParameters ? "different" : "identical"} content`, async (t) => {
    const f = await fixture(t);
    const copy = structuredClone(baseExercise);
    if (changedParameters) copy.parameters.solutionMax = 20;
    await f.write("content/exercises/examples/duplicate.json", copy);
    const result = f.run();
    expectFailure(result, /duplicate exercise identity algebra\.linear-equations\.basic version 1/);
    assert.match(result.output, /content\/exercises\/examples\/duplicate\.json/);
    assert.match(result.output, /content\/exercises\/examples\/linear-equation-basic\.json/);
  });
}

test("allows distinct versions of the same exercise ID", async (t) => {
  const f = await fixture(t);
  await f.write("content/exercises/examples/version-2.json", { ...baseExercise, version: 2 });
  expectPass(f.run(), /2 definition\(s\)/);
});

for (const value of [null, [], "text", 7, true]) {
  test(`reports ${JSON.stringify(value)} as invalid content and continues checking other files`, async (t) => {
    const f = await fixture(t);
    await f.write("content/00-invalid.json", value);
    await f.write(exercisePath, { ...baseExercise, skill: "numbers.missing" });
    const result = f.run();
    expectFailure(result, /content\/00-invalid\.json\s+content must be a JSON object/);
    assert.match(result.output, /skill numbers\.missing is not a defined skill/);
  });
}

test("rejects duplicate skill IDs and names the first file with a repository-relative path", async (t) => {
  const f = await fixture(t);
  await f.skill("algebra.linear-equations", [], "duplicate.json");
  expectFailure(f.run(), /content\/skills\/duplicate\.json duplicate skill ID algebra\.linear-equations; also defined in content\/skills\/algebra\.linear-equations\.json/);
});

test("rejects missing prerequisites", async (t) => {
  const f = await fixture(t);
  await f.skill("algebra.linear-equations", ["numbers.missing"]);
  expectFailure(f.run(), /prerequisite numbers\.missing is not a defined skill/);
});

test("rejects a prerequisite cycle", async (t) => {
  const f = await fixture(t);
  await f.skill("algebra.linear-equations", ["numbers.integer-operations"]);
  await f.skill("numbers.integer-operations", ["numbers.powers"]);
  await f.skill("numbers.powers", ["algebra.linear-equations"]);
  expectFailure(f.run(), /prerequisite cycle:/);
});

test("rejects a self prerequisite", async (t) => {
  const f = await fixture(t);
  await f.skill("algebra.linear-equations", ["algebra.linear-equations"]);
  expectFailure(f.run(), /lists itself as a prerequisite/);
});

test("accepts a graph with a shared prerequisite", async (t) => {
  const f = await fixture(t);
  await f.skill("algebra.linear-equations", ["numbers.powers", "numbers.square-roots"]);
  await f.skill("numbers.powers", ["numbers.integer-operations"]);
  await f.skill("numbers.square-roots", ["numbers.integer-operations"]);
  await f.skill("numbers.integer-operations");
  expectPass(f.run());
});

test("reports schema violations", async (t) => {
  const f = await fixture(t);
  await f.write(exercisePath, { ...baseExercise, version: 0 });
  expectFailure(f.run(), /schema violation: \/version must be >= 1/);
});

test("reports malformed JSON", async (t) => {
  const f = await fixture(t);
  await writeFile(path.join(f.root, exercisePath), "{");
  expectFailure(f.run(), /invalid JSON:/);
});

test("requires a schema reference", async (t) => {
  const f = await fixture(t);
  await f.write("content/invalid.json", {});
  expectFailure(f.run(), /missing "\$schema"/);
});

test("rejects schema paths outside schemas", async (t) => {
  const f = await fixture(t);
  await f.write("content/invalid.json", { $schema: "../outside.json" });
  expectFailure(f.run(), /"\$schema" must point inside schemas/);
});

// ---------------------------------------------------------------------------------------------
// Discovery and registries (T012)

test("reports a file naming an unknown schema instead of skipping it", async (t) => {
  const f = await fixture(t);
  await f.write("content/exercises/other.json", { $schema: "../../schemas/other.schema.json" });
  expectFailure(f.run(), /content\/exercises\/other\.json unknown schema other\.schema\.json \(one of: skill\.schema\.json/);
});

test("still checks underscore-prefixed paths outside content/_templates/", async (t) => {
  const f = await fixture(t);
  await f.writeText("content/exercises/_draft/bad.json", "{");
  expectFailure(f.run(), /content\/exercises\/_draft\/bad\.json invalid JSON/);
});

test("skips the lesson template folder", async (t) => {
  const f = await fixture(t);
  await f.write("content/_templates/lesson/lesson.json", { id: "<lesson-id>", note: "placeholder" });
  expectPass(f.run());
});

test("rejects a duplicate registry name", async (t) => {
  const f = await fixture(t);
  await f.registry("generators", (r) => r.entries.push(structuredClone(r.entries[0])));
  expectFailure(f.run(), /content\/registry\/generators\.json entries\[\d+\]: duplicate name addition-pair@1/);
});

test("rejects a misconception code naming an unknown validator", async (t) => {
  const f = await fixture(t);
  await f.registry("misconception-codes", (r) => { r.entries[0].validator = "nope"; });
  expectFailure(f.run(), /misconception-codes\.json entries\[0\]\.validator: nope is not a registered validator \(one of: integer-answer, equation-answer, .+\)/);
});

test("rejects a visual component naming an unknown representation", async (t) => {
  const f = await fixture(t);
  await f.registry("visual-components", (r) => { r.entries[1].representation = "nope"; });
  expectFailure(f.run(), /visual-components\.json entries\[1\]\.representation: nope is not a registered representation/);
});

test("rejects a generator relation outside the implemented set", async (t) => {
  const f = await fixture(t);
  await f.registry("generators", (r) => { r.entries[0].relation = "sum-of-two-operand"; });
  expectFailure(f.run(), /generators\.json schema violation: .*relation must be equal to one of the allowed values/);
});

// ---------------------------------------------------------------------------------------------
// Pilot definitions (T013, T014)

const generated = (overrides = {}, parameters = {}) => ({
  ...baseWithin10, ...overrides,
  generator: { ...baseWithin10.generator, ...overrides.generator, parameters: { ...baseWithin10.generator.parameters, ...parameters } },
});

test("accepts the pilot definitions, skills, and ladder", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  expectPass(f.run(), /3 skill\(s\), 0 lesson\(s\), 4 definition\(s\), 0 check\(s\), 5 registries/);
});

test("rejects an unregistered generator version", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.definition("addition-within-10", generated({ generator: { version: 2 } }));
  expectFailure(f.run(), /addition-within-10\.json generator: addition-pair@2 is not registered \(one of: addition-pair@1, unknown-addend@1, .+\)/);
});

test("rejects a parameter outside the generator's domain", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.definition("addition-within-10", generated({}, { operand: { min: 1, max: 25 } }));
  expectFailure(f.run(), /generator\.parameters\.operand: max 25 is outside the generator's domain 0–20/);
});

test("rejects min greater than max", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.definition("addition-within-10", generated({}, { operand: { min: 9, max: 1 } }));
  expectFailure(f.run(), /generator\.parameters\.operand: min 9 is greater than max 1/);
});

test("rejects a parameter the generator does not declare", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.definition("addition-within-10", generated({}, { foo: { min: 1, max: 2 } }));
  expectFailure(f.run(), /generator\.parameters\.foo: not a parameter of addition-pair@1 \(one of: operand, sum\)/);
});

test("rejects a constraint the generator does not declare", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.definition("addition-within-10", generated({ generator: { constraints: ["integer-solution"] } }));
  expectFailure(f.run(), /generator\.constraints\[0\]: integer-solution is not a constraint of addition-pair@1 \(addition-pair@1 declares none\)/);
});

test("rejects bounds that admit no operand pair", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.definition("addition-crossing-ten", { ...baseCrossingTen, generator: { ...baseCrossingTen.generator, parameters: { operand: { min: 1, max: 2 }, sum: { min: 11, max: 18 } } } });
  expectFailure(f.run(), /addition-crossing-ten\.json generator\.parameters: no operand pair within 1–2 has a sum within 11–18/);
});

// specs/009: the unknown-addend relation for x + a = b, and the balance's support.
async function equations(f, mutate = (d) => d) {
  await f.pilot();
  await f.skill("algebra.one-step-equations", ["numbers.addition-within-20"]);
  for (const name of ["within-10", "to-15", "times"]) {
    await f.write(`content/exercises/algebra/${name}.json`, mutate(await json(`content/exercises/algebra/${name}.json`), name));
  }
}

test("accepts the two equation definitions", async (t) => {
  const f = await fixture(t);
  await equations(f);
  expectPass(f.run());
});

test("rejects equation bounds that admit no equation", async (t) => {
  const f = await fixture(t);
  await equations(f, (d, name) => (name === "to-15" ? { ...d, generator: { ...d.generator, parameters: { addend: { min: 1, max: 2 }, unknown: { min: 1, max: 2 }, total: { min: 11, max: 15 } } } } : d));
  expectFailure(f.run(), /to-15\.json generator\.parameters: no addend within 1–2 and unknown within 1–2 give a total within 11–15/);
});

test("rejects equations the balance cannot draw", async (t) => {
  const f = await fixture(t);
  await equations(f, (d, name) => (name === "to-15" ? { ...d, generator: { ...d.generator, parameters: { ...d.generator.parameters, total: { min: 11, max: 18 } } } } : d));
  expectFailure(f.run(), /to-15\.json representations\.help\[0\]: balance supports total 2–15 but the definition allows total 11–18/);
});

test("rejects product bounds that admit no equation (specs/010)", async (t) => {
  const f = await fixture(t);
  await equations(f, (d, name) => (name === "times" ? { ...d, generator: { ...d.generator, parameters: { factor: { min: 4, max: 4 }, unknown: { min: 5, max: 5 }, product: { min: 2, max: 10 } } } } : d));
  expectFailure(f.run(), /times\.json generator\.parameters: no factor within 4–4 and unknown within 5–5 give a product within 2–10/);
});

test("rejects product bounds whose whole-number products all fall outside the range (PR 64 review)", async (t) => {
  const f = await fixture(t);
  // Factor 3 and unknown 2–3 give only 6 and 9; the bounds overlap 7–7, but no product is 7.
  await equations(f, (d, name) => (name === "times" ? { ...d, generator: { ...d.generator, parameters: { factor: { min: 3, max: 3 }, unknown: { min: 2, max: 3 }, product: { min: 7, max: 7 } } } } : d));
  expectFailure(f.run(), /times\.json generator\.parameters: no factor within 3–3 and unknown within 2–3 give a product within 7–7/);
});

test("rejects a fixed ax = b without a whole-number solution, whatever its representations (PR 64 review)", async (t) => {
  const f = await fixture(t);
  await equations(f);
  const fixedTimes = (id, a, b, answer) => ({
    ...baseFourPlusFour,
    id,
    skill: "algebra.one-step-equations",
    validator: { name: "factor-answer", version: 1 },
    instance: { prompt: { a, b }, validation: { answer } },
    representations: { help: [], explanation: [] },
    misconceptionCodes: ["fac.generic"],
  });
  await f.write("content/exercises/algebra/three-x-seven.json", fixedTimes("algebra.one-step.three-x-seven", 3, 7, 2));
  await f.write("content/exercises/algebra/zero-x.json", fixedTimes("algebra.one-step.zero-x", 0, 6, 1));
  await f.write("content/exercises/algebra/three-x-twelve.json", fixedTimes("algebra.one-step.three-x-twelve", 3, 12, 4));
  await f.write("content/exercises/algebra/no-b.json", fixedTimes("algebra.one-step.no-b", 3, undefined, 4));
  const result = f.run();
  expectFailure(result,
    /three-x-seven\.json instance\.prompt: ax = b needs b to be a times a whole number greater than 0, but 3x = 7 gives x = 7\/3/,
    /zero-x\.json instance\.prompt: ax = b needs a factor a greater than 0, but a is 0/,
    /no-b\.json instance\.prompt: ax = b needs b as an integer/); // PR 65 review: whatever its representations
  assert.doesNotMatch(result.output, /three-x-twelve\.json/);
});

// specs/011: the two-step relation for ax + c = b, its skill, and its definition.
async function twoStep(f, mutate = (d) => d) {
  await equations(f);
  await f.write("content/skills/algebra.two-step-equations.json", await json("content/skills/algebra.two-step-equations.json"));
  await f.write("content/exercises/algebra/two-step.json", mutate(await json("content/exercises/algebra/two-step.json")));
}

test("accepts the two-step definition (specs/011)", async (t) => {
  const f = await fixture(t);
  await twoStep(f);
  expectPass(f.run());
});

test("rejects two-step bounds whose totals all fall outside the range (specs/011)", async (t) => {
  const f = await fixture(t);
  // Factor 3, addend 1, and unknown 1–2 give only 4 and 7; the bounds overlap 5–6, but no total is 5 or 6.
  await twoStep(f, (d) => ({ ...d, generator: { ...d.generator, parameters: { factor: { min: 3, max: 3 }, addend: { min: 1, max: 1 }, unknown: { min: 1, max: 2 }, total: { min: 5, max: 6 } } } }));
  expectFailure(f.run(), /two-step\.json generator\.parameters: no factor within 3–3, addend within 1–1, and unknown within 1–2 give a total within 5–6/);
});

test("rejects two-step help beyond what the pans can draw (specs/011)", async (t) => {
  const f = await fixture(t);
  await twoStep(f, (d) => ({ ...d, generator: { ...d.generator, parameters: { ...d.generator.parameters, addend: { min: 1, max: 8 }, total: { min: 3, max: 30 } } } }));
  expectFailure(f.run(), /two-step\.json representations\.help\[0\]: balance-two-step supports addend 1–6 but the definition allows addend 1–8/);
});

test("rejects help that draws another question form, even when its ranges fit (PR 65 review)", async (t) => {
  const f = await fixture(t);
  // The one-step balance would read 2x + 3 = 11 as x + 2 = 11 and give x = 9.
  await twoStep(f, (d) => ({ ...d, generator: { ...d.generator, parameters: { ...d.generator.parameters, total: { min: 3, max: 15 } } }, representations: { help: ["balance"], explanation: ["balance-two-step"] } }));
  const result = f.run();
  expectFailure(result, /two-step\.json representations\.help\[0\]: balance draws unknown-addend questions, but two-step-answer@1 judges two-step questions/);
  assert.doesNotMatch(result.output, /representations\.explanation/);
});

test("rejects a two-step validator with a generator of another form (specs/011)", async (t) => {
  const f = await fixture(t);
  await twoStep(f, (d) => ({ ...d, validator: { name: "factor-answer", version: 1 }, misconceptionCodes: ["fac.generic"] }));
  expectFailure(f.run(), /two-step\.json validator: factor-answer@1 judges unknown-factor questions, but two-step@1 generates two-step; use a generator with the relation unknown-factor/);
});

test("rejects a fixed ax + c = b without a whole-number solution of at least 1, or without c (specs/011)", async (t) => {
  const f = await fixture(t);
  await twoStep(f);
  const fixed = (id, prompt) => ({
    ...baseFourPlusFour,
    id,
    skill: "algebra.two-step-equations",
    validator: { name: "two-step-answer", version: 1 },
    instance: { prompt, validation: { answer: 4 } },
    representations: { help: [], explanation: [] },
    misconceptionCodes: ["two.generic"],
  });
  await f.write("content/exercises/algebra/half.json", fixed("algebra.two-step.half", { a: 2, c: 3, b: 10 }));
  await f.write("content/exercises/algebra/zero.json", fixed("algebra.two-step.zero", { a: 2, c: 3, b: 3 }));
  await f.write("content/exercises/algebra/no-c.json", fixed("algebra.two-step.no-c", { a: 2, b: 11 }));
  await f.write("content/exercises/algebra/no-b.json", fixed("algebra.two-step.no-b", { a: 2, c: 3 }));
  await f.write("content/exercises/algebra/no-a.json", fixed("algebra.two-step.no-a", { c: 3, b: 11 }));
  await f.write("content/exercises/algebra/fine.json", fixed("algebra.two-step.fine", { a: 2, c: 3, b: 11 }));
  const result = f.run();
  expectFailure(result,
    /half\.json instance\.prompt: ax \+ c = b needs b − c to be a times a whole number greater than 0, but 2x \+ 3 = 10 gives x = 7\/2/,
    /zero\.json instance\.prompt: ax \+ c = b needs b − c to be a times a whole number greater than 0, but 2x \+ 3 = 3 gives x = 0\/2/,
    /no-c\.json instance\.prompt: ax \+ c = b needs c, the number added to ax, as an integer/,
    /no-b\.json instance\.prompt: ax \+ c = b needs b, the total, as an integer/, // PR 65 review: without visuals too
    /no-a\.json instance\.prompt: ax \+ c = b needs a, the number of boxes, as an integer/);
  assert.doesNotMatch(result.output, /fine\.json/);
});

// specs/012: the both-sides relation for ax + c = dx + b, its skill, and its definition.
async function bothSides(f, mutate = (d) => d) {
  await twoStep(f);
  await f.write("content/skills/algebra.both-sides-equations.json", await json("content/skills/algebra.both-sides-equations.json"));
  await f.write("content/exercises/algebra/both-sides.json", mutate(await json("content/exercises/algebra/both-sides.json")));
}

test("accepts the both-sides definition (specs/012)", async (t) => {
  const f = await fixture(t);
  await bothSides(f);
  expectPass(f.run());
});

test("rejects both-sides bounds without a box on the right or whose totals all fall outside the range (specs/012)", async (t) => {
  const f = await fixture(t);
  await bothSides(f, (d) => ({ ...d, generator: { ...d.generator, parameters: { ...d.generator.parameters, factor: { min: 3, max: 3 }, addend: { min: 1, max: 1 }, unknown: { min: 1, max: 2 }, total: { min: 5, max: 6 } } } }));
  expectFailure(f.run(), /both-sides\.json generator\.parameters: no factor within 3–3, addend within 1–1, and unknown within 1–2 give a total within 5–6/);

  const g = await fixture(t);
  await bothSides(g, (d) => ({ ...d, generator: { ...d.generator, parameters: { ...d.generator.parameters, rightBoxes: { min: 0, max: 0 } } } }));
  expectFailure(g.run(), /both-sides\.json generator\.parameters: no number of boxes on the right within 0–0 is at least 1/);
});

test("rejects both-sides help beyond what the pans can draw, or for another form (specs/012)", async (t) => {
  const f = await fixture(t);
  await bothSides(f, (d) => ({ ...d, generator: { ...d.generator, parameters: { ...d.generator.parameters, rightBoxes: { min: 1, max: 3 } } } }));
  expectFailure(f.run(), /both-sides\.json representations\.help\[0\]: balance-both-sides supports rightBoxes 1–2 but the definition allows rightBoxes 1–3/);

  // The two-step balance would read 3x + 2 = x + 8 as 3x + 2 = 8 and give x = 2.
  const g = await fixture(t);
  await bothSides(g, (d) => ({ ...d, representations: { help: ["balance-two-step"], explanation: ["balance-both-sides"] } }));
  expectFailure(g.run(), /both-sides\.json representations\.help\[0\]: balance-two-step draws two-step questions, but both-sides-answer@1 judges both-sides questions/);
});

test("rejects a fixed ax + c = dx + b without a whole-number solution of at least 1, or without one of its numbers (specs/012)", async (t) => {
  const f = await fixture(t);
  await bothSides(f);
  const fixed = (id, prompt) => ({
    ...baseFourPlusFour,
    id,
    skill: "algebra.both-sides-equations",
    validator: { name: "both-sides-answer", version: 1 },
    instance: { prompt, validation: { answer: 3 } },
    representations: { help: [], explanation: [] },
    misconceptionCodes: ["both.generic"],
  });
  await f.write("content/exercises/algebra/half.json", fixed("algebra.both-sides.half", { a: 3, c: 2, d: 1, b: 7 }));
  await f.write("content/exercises/algebra/same.json", fixed("algebra.both-sides.same", { a: 2, c: 2, d: 2, b: 8 }));
  await f.write("content/exercises/algebra/none-right.json", fixed("algebra.both-sides.none-right", { a: 3, c: 2, d: 0, b: 8 }));
  await f.write("content/exercises/algebra/no-d.json", fixed("algebra.both-sides.no-d", { a: 3, c: 2, b: 8 }));
  await f.write("content/exercises/algebra/fine.json", fixed("algebra.both-sides.fine", { a: 3, c: 2, d: 1, b: 8 }));
  const result = f.run();
  expectFailure(result,
    /half\.json instance\.prompt: ax \+ c = dx \+ b needs b − c to be a − d times a whole number greater than 0, but 3x \+ 2 = 1x \+ 7 gives x = 5\/2/,
    /same\.json instance\.prompt: ax \+ c = dx \+ b needs more boxes on the left than on the right/,
    /none-right\.json instance\.prompt: ax \+ c = dx \+ b needs at least one box on the right, but d is 0/,
    /no-d\.json instance\.prompt: ax \+ c = dx \+ b needs d, the boxes on the right, as an integer/);
  assert.doesNotMatch(result.output, /fine\.json/);
});

test("rejects sharing help beyond what the pan can draw (specs/010)", async (t) => {
  const f = await fixture(t);
  await equations(f, (d, name) => (name === "times" ? { ...d, generator: { ...d.generator, parameters: { factor: { min: 2, max: 6 }, unknown: { min: 1, max: 5 }, product: { min: 2, max: 30 } } } } : d));
  expectFailure(f.run(), /times\.json representations\.help\[0\]: balance-sharing supports factor 2–4 but the definition allows factor 2–6/);
});

test("rejects a validator whose question form the generator does not make (PR 63 review)", async (t) => {
  const f = await fixture(t);
  await equations(f, (d, name) => (name === "within-10" ? { ...d, validator: { name: "integer-answer", version: 1 }, misconceptionCodes: ["add.generic"] } : d));
  expectFailure(f.run(), /within-10\.json validator: integer-answer@1 judges addition questions, but unknown-addend@1 generates unknown-addend; use a generator with the relation sum-of-two-operands/);
});

test("rejects addition help on an equation definition", async (t) => {
  const f = await fixture(t);
  await equations(f, (d, name) => (name === "within-10" ? { ...d, representations: { help: ["groups"], explanation: ["balance"] } } : d));
  expectFailure(f.run(), /within-10\.json representations\.help\[0\]: groups needs quantity operand, which the definition does not determine/);
});

test("accepts equation definitions in a self-check now that the check screens draw every form (specs/013)", async (t) => {
  const f = await fixture(t);
  await equations(f);
  await f.write("content/checks/algebra/one-step-equations.json", {
    ...baseCheck,
    id: "algebra.check-one-step-equations",
    skill: "algebra.one-step-equations",
    questions: [{ definition: "algebra.one-step.within-10", version: 1, seed: "3" }, { definition: "algebra.one-step.to-15", version: 1, seed: "4" }],
  });
  expectPass(f.run());
});

test("rejects a generated definition with an instance and a fixed one with a generator", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.definition("addition-within-10", { ...baseWithin10, instance: baseFourPlusFour.instance });
  await f.definition("addition-4-plus-4", { ...baseFourPlusFour, generator: baseWithin10.generator });
  expectFailure(f.run(), /addition-within-10\.json schema violation: .*\/instance/, /addition-4-plus-4\.json schema violation: .*\/generator/);
});

test("rejects a pilot definition that reuses a 0.1 identity", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.definition("clash", { ...baseWithin10, id: "algebra.linear-equations.basic", skill: "algebra.linear-equations" });
  expectFailure(f.run(), /duplicate exercise identity algebra\.linear-equations\.basic version 1/);
});

test("hints at the numbers.* registry for a retired arithmetic.* skill ID", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.definition("addition-within-10", { ...baseWithin10, skill: "arithmetic.addition" });
  expectFailure(f.run(), /skill arithmetic\.addition is not a defined skill \(the registry uses numbers\.\*\)/);
});

test("rejects a representation whose range does not cover the definition", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.definition("addition-crossing-ten", { ...baseCrossingTen, generator: { ...baseCrossingTen.generator, parameters: { operand: { min: 2, max: 9 }, sum: { min: 11, max: 20 } } } });
  expectFailure(f.run(), /representations\.help\[0\]: make-ten supports sum 11–18 but the definition allows sum 11–20/);
});

test("checks fixed tasks against representation ranges through the quantity model", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.definition("nine-nine", { ...baseFourPlusFour, id: "numbers.addition.nine-plus-nine", instance: { prompt: { a: 9, b: 9 }, validation: { answer: 18 } } });
  await f.definition("two-two", { ...baseFourPlusFour, id: "numbers.addition.two-plus-two", instance: { prompt: { a: 2, b: 2 }, validation: { answer: 4 } }, representations: { help: ["make-ten"], explanation: ["make-ten"] } });
  expectFailure(f.run(),
    /nine-nine\.json representations\.help\[0\]: groups supports sum 2–10 but the task has sum 18/,
    /two-two\.json representations\.help\[0\]: make-ten supports sum 11–18 but the task has sum 4/);
});

test("rejects unregistered representations and validators", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.definition("addition-within-10", { ...baseWithin10, representations: { help: ["nope"], explanation: ["groups"] }, validator: { name: "nonexistent", version: 1 } });
  expectFailure(f.run(),
    /representations\.help\[0\]: nope is not a registered representation \(one of: groups, make-ten, .+\)/,
    /validator: nonexistent@1 is not registered \(one of: integer-answer@1, equation-answer@1, .+\)/);
});

test("rejects fixed validation data that does not fit the validator's artifact", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.definition("addition-4-plus-4", { ...baseFourPlusFour, instance: { prompt: { a: 4, b: 4 }, validation: { answer: "eight" } } });
  expectFailure(f.run(), /instance\.validation\.answer: expected integer for validator integer-answer@1/);
});

test("rejects misconception codes that are unregistered or not emitted by the validator", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.registry("misconception-codes", (r) => r.entries.push({ code: "add.extra", validator: "integer-answer" }));
  await f.definition("addition-within-10", { ...baseWithin10, misconceptionCodes: ["add.nope", "add.extra"] });
  expectFailure(f.run(),
    /misconceptionCodes\[0\]: add\.nope is not a registered misconception code/,
    /misconceptionCodes\[1\]: add\.extra is not emitted by validator integer-answer@1/);
});

// ---------------------------------------------------------------------------------------------
// Lessons (T019, T020, T021)

test("accepts a valid lesson pair", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson");
  expectPass(f.run(), /1 lesson\(s\)/);
});

test("rejects a lesson whose folder name differs from its id", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lessons", { json: { id: "my-lesson" } });
  expectFailure(f.run(), /my-lessons\/lesson\.json id: my-lesson does not equal the folder name my-lessons/);
});

test("rejects a missing translation file and a released lesson without it", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { en: null, json: { status: "released" } });
  expectFailure(f.run(), /lesson\.json translations\.en: en\.md does not exist in the lesson folder/, /lesson\.json status: released requires both translations/);
});

test("rejects translations that alias one file", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { json: { translations: { nb: "en.md", en: "en.md" } } });
  expectFailure(f.run(), /schema violation: \/translations\/nb must be equal to constant/);
});

test("rejects unknown skills and lessons, and hints at numbers.* for retired IDs", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { json: { skills: ["nope.skill", "arithmetic.addition"], relatedLessons: ["nope"] } });
  expectFailure(f.run(),
    /lesson\.json skills\[0\]: nope\.skill is not a defined skill/,
    /lesson\.json skills\[1\]: arithmetic\.addition is not a defined skill \(the registry uses numbers\.\*\)/,
    /lesson\.json relatedLessons\[0\]: nope is not a defined lesson \(a folder under content\/lessons\/\)/);
});

test("rejects a practice entry whose definition does not exist", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { json: { practice: [{ definition: "numbers.addition.nope", version: 1 }] } });
  expectFailure(f.run(), /lesson\.json practice\[0\]: definition numbers\.addition\.nope@1 is not defined \(a file under content\/exercises\/\)/);
});

test("warns, without failing, when a practice definition serves a skill the lesson does not list", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { json: { skills: ["numbers.number-bonds-to-ten"] } });
  expectPass(f.run(), /warning: content\/lessons\/my-lesson\/lesson\.json practice\[0\]: definition numbers\.addition\.within-10@1 serves skill numbers\.addition-within-20, which is not among this lesson's skills/, /1 warning\(s\)/);
});

test("rejects the prototype's check field with a hint", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { json: { check: "check-addition" } });
  expectFailure(f.run(), /\(check\): check is not a lesson field; a check names its skill in content\/checks\/, remove this line/);
});

test("reports an extra language file", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { files: { "sv.md": "---\ntitle: x\nobjective: y\n---\n" } });
  expectFailure(f.run(), /content\/lessons\/my-lesson\/sv\.md unsupported language file; the pilot ships nb\.md and en\.md only/);
});

test("checks front matter keys", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { en: EN.replace("objective: You learn the number bonds to ten.", "author: me") });
  expectFailure(f.run(), /en\.md front matter: missing objective \(a non-empty string\)/, /en\.md front matter: unexpected key author \(title and objective only\)/);
});

test("rejects an example id that is a heading's anchor", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const example = '\n:::example{title="X" id="why"}\nText.\n:::\n';
  await f.lesson("my-lesson", { en: EN + example, nb: NB + example });
  expectFailure(f.run(), /en\.md:\d+ directive example\{id="why"\}: example id why is already a heading's anchor/);
});

test("requires anchors on section headings and rejects duplicates", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { en: EN.replace("## Why? {#why}", "## Why?").replace("## Practise {#practice}", "## Practise {#what}") });
  expectFailure(f.run(), /en\.md:\d+ heading: "Why\?" has no \{#anchor\} \(## Title \{#anchor\}\)/, /en\.md:\d+ heading: anchor \{#what\} is used twice/);
});

test("reports an anchor present in one language only, naming both files", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { en: EN.replace("## Why? {#why}", "## Why? {#reason}") });
  expectFailure(f.run(),
    /nb\.md:\d+ anchor: \{#why\} is missing in en\.md \(anchors must match across languages\)/,
    /en\.md:\d+ anchor: \{#reason\} is missing in nb\.md/);
});

test("rejects a table without a delimiter row", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { en: EN.replace("| --- | --- |\n", "") });
  expectFailure(f.run(), /en\.md:\d+ table without a delimiter row \(a line like "\| --- \| --- \|" after the header\)/);
});

test("checks images and links", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { en: EN.replace("![A ten-frame.](assets/ten-frame-3-7.svg)", "![](assets/ten-frame-3-7.svg)\n\n![Missing](assets/missing.svg)\n\nSee [the other lesson](other.md).") });
  expectFailure(f.run(),
    /en\.md:\d+ image: image assets\/ten-frame-3-7\.svg has no alternative text/,
    /en\.md:\d+ image: image assets\/missing\.svg does not exist/,
    /en\.md:\d+ link: link other\.md does not exist/);
});

test("rejects unknown directives, unregistered components, and unlisted visual types", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", {
    json: { visuals: ["ten-frame-explorer"] },
    en: EN.replace(':::visual{type="ten-frame-explorer" start="3"}\n:::', ':::note{kind="tip"}\nText\n:::\n\n:::visual{type="nope"}\n:::\n\n:::visual{type="ten-frame-explorer" start="3"}\n:::'),
  });
  expectFailure(f.run(),
    /en\.md:\d+ directive: unknown directive note \(one of: visual, example, practice\)/,
    /en\.md:\d+ directive visual\{type="nope"\}: unregistered visual component nope \(one of: ten-frame-explorer, groups, make-ten, .+\)/,
    /en\.md:\d+ directive visual\{type="make-ten"\}: type make-ten is not listed in lesson\.json visuals/);
});

test("checks visual attributes: range, unknown names, and combined representation bounds", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", {
    json: { visuals: ["ten-frame-explorer", "make-ten", "groups"] },
    en: EN.replace('start="3"', 'start="11" foo="1"').replace('a="8" b="5"', 'a="2" b="2"') + '\n:::visual{type="groups" a="9" b="9"}\n:::\n',
  });
  expectFailure(f.run(),
    /directive visual\{type="ten-frame-explorer"\}: attribute start is 11, outside the declared range 0–10/,
    /directive visual\{type="ten-frame-explorer"\}: attribute foo is not declared for component ten-frame-explorer \(one of: start\)/,
    /directive visual\{type="make-ten"\}: make-ten supports sum 11–18 but a=2 b=2 gives sum 4/,
    /directive visual\{type="groups"\}: groups supports sum 2–10 but a=9 b=9 gives sum 18/);
});

test("checks that a balance explorer's equation has a solution of at least 1", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const scales = '\n:::visual{type="balance-explorer" a="5" b="5"}\n:::\n\n:::visual{type="balance-explorer" a="3" b="7"}\n:::\n';
  await f.lesson("my-lesson", {
    json: { visuals: ["ten-frame-explorer", "make-ten", "balance-explorer"] },
    en: EN + scales,
    nb: NB + scales,
  });
  const result = f.run();
  expectFailure(result, /directive visual\{type="balance-explorer"\}: balance-explorer needs b greater than a, but x \+ 5 = 5 has no solution of at least 1/);
  assert.doesNotMatch(result.output, /x \+ 3 = 7/);
});

test("checks that a two-step explorer's equation has a whole solution from 1 to 5 (specs/011)", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const scales = '\n:::visual{type="balance-two-step-explorer" a="2" c="3" b="10"}\n:::\n\n:::visual{type="balance-two-step-explorer" a="2" c="1" b="13"}\n:::\n\n:::visual{type="balance-two-step-explorer" a="2" c="3" b="11"}\n:::\n';
  await f.lesson("my-lesson", {
    json: { visuals: ["ten-frame-explorer", "make-ten", "balance-two-step-explorer"] },
    en: EN + scales,
    nb: NB + scales,
  });
  const result = f.run();
  expectFailure(
    result,
    /directive visual\{type="balance-two-step-explorer"\}: balance-two-step-explorer needs b − c to be a times a whole number from 1 to 5, but 2x \+ 3 = 10 gives x = 7\/2/,
    /balance-two-step-explorer needs b − c to be a times a whole number from 1 to 5, but 2x \+ 1 = 13 gives x = 12\/2/,
  );
  assert.doesNotMatch(result.output, /2x \+ 3 = 11/);
});

test("checks a number-line visual against its own operation (specs/015)", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const lines = '\n:::visual{type="number-line-sum" a="8" b="5"}\n:::\n\n:::visual{type="number-line-difference" a="8" b="5"}\n:::\n\n:::visual{type="number-line-difference" a="4" b="0"}\n:::\n';
  await f.lesson("my-lesson", {
    json: { visuals: ["ten-frame-explorer", "make-ten", "number-line-sum", "number-line-difference"] },
    en: EN + lines,
    nb: NB + lines,
  });
  const result = f.run();
  expectFailure(
    result,
    /directive visual\{type="number-line-sum"\}: number-line supports end -10–10 but a=8 b=5 gives end 13/,
    /directive visual\{type="number-line-difference"\}: a − b needs b other than 0, because 4 − 0 moves nothing/,
  );
  assert.doesNotMatch(result.output, /gives end 3/);
});

test("checks that a both-sides explorer leaves 2 or 3 boxes and has a whole solution from 1 to 5 (specs/012)", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const scales = '\n:::visual{type="balance-both-sides-explorer" a="3" c="2" d="2" b="8"}\n:::\n\n:::visual{type="balance-both-sides-explorer" a="3" c="2" d="1" b="7"}\n:::\n\n:::visual{type="balance-both-sides-explorer" a="3" c="2" d="1" b="8"}\n:::\n';
  await f.lesson("my-lesson", {
    json: { visuals: ["ten-frame-explorer", "make-ten", "balance-both-sides-explorer"] },
    en: EN + scales,
    nb: NB + scales,
  });
  const result = f.run();
  expectFailure(
    result,
    /directive visual\{type="balance-both-sides-explorer"\}: balance-both-sides-explorer needs a − d to be 2 or 3, but 3x \+ 2 = 2x \+ 8 has a − d = 1/,
    /balance-both-sides-explorer needs b − c to be a − d times a whole number from 1 to 5, but 3x \+ 2 = 1x \+ 7 gives x = 5\/2/,
  );
  assert.doesNotMatch(result.output, /3x \+ 2 = 1x \+ 8/);
});

test("checks that a sharing explorer's equation has a whole solution from 1 to 5 (specs/010)", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const scales = '\n:::visual{type="balance-sharing-explorer" a="3" b="10"}\n:::\n\n:::visual{type="balance-sharing-explorer" a="2" b="12"}\n:::\n\n:::visual{type="balance-sharing-explorer" a="3" b="12"}\n:::\n';
  await f.lesson("my-lesson", {
    json: { visuals: ["ten-frame-explorer", "make-ten", "balance-sharing-explorer"] },
    en: EN + scales,
    nb: NB + scales,
  });
  const result = f.run();
  expectFailure(
    result,
    /directive visual\{type="balance-sharing-explorer"\}: balance-sharing-explorer needs b to be a times a whole number from 1 to 5, but 3x = 10 gives x = 10\/3/,
    /balance-sharing-explorer needs b to be a times a whole number from 1 to 5, but 2x = 12 gives x = 12\/2/,
  );
  assert.doesNotMatch(result.output, /3x = 12/);
});

test("requires practice directives and metadata entries to correspond", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", {
    json: { practice: [{ definition: "numbers.addition.within-10", version: 1 }, { definition: "numbers.addition.crossing-ten", version: 1 }] },
    en: EN.replace('definition="numbers.addition.within-10"', 'definition="numbers.addition.four-plus-four"'),
  });
  expectFailure(f.run(),
    /en\.md:\d+ directive practice\{definition="numbers\.addition\.four-plus-four" version="1"\}: numbers\.addition\.four-plus-four@1 has no entry in lesson\.json practice/,
    /lesson\.json practice\[1\]: definition numbers\.addition\.crossing-ten@1 has no :::practice directive in nb\.md/,
    /lesson\.json practice\[0\]: definition numbers\.addition\.within-10@1 has no :::practice directive in en\.md/);
});

test("requires an id and a title on examples", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { en: EN.replace(':::example{title="Example: 8 + 5" id="example"}', ':::example{title=""}') });
  expectFailure(f.run(), /en\.md:\d+ directive example: example directive needs an id attribute/, /example directive needs a non-empty title/);
});

test("reports unsupported notation with its section and accepts decimal commas", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", {
    nb: NB.replace("$3 + 7 = 10$.", "$3 + 7 = 10$ og $2,5$."),
    en: EN.replace("$3 + 7 = 10$.", "$3 + 7 = 10$ and $2.5$ and $\\int{2}$."),
  });
  const result = f.run();
  expectFailure(result, /en\.md:\d+ section \{#what\}: unsupported notation "\\int" in \$\\int\{2\}\$ \(the pilot grammar in content\/AUTHORING\.md\)/);
  assert.doesNotMatch(result.output, /2\.5/);
});

// ---------------------------------------------------------------------------------------------
// Pairing (T028)

test("passes when only prose, order, and localized attributes differ", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const en = EN
    .replace("Three and seven are a bond: $3 + 7 = 10$.", "A different sentence first. Then: $3 + 7 = 10$ is a bond, and $2.5$ is written with a point.")
    .replace('title="Example: 8 + 5"', 'title="Worked example"')
    .replace(':::example{title="Worked example" id="example"}\nMake ten first: $8 + 5 = 13$.\n:::\n\n:::visual{type="make-ten" a="8" b="5"}\n:::', ':::visual{type="make-ten" a="8" b="5"}\n:::\n\n:::example{title="Worked example" id="example"}\nMake ten first: $8 + 5 = 13$.\n:::');
  await f.lesson("my-lesson", { nb: NB.replace("$3 + 7 = 10$.", "$3 + 7 = 10$ og $2,5$."), en });
  expectPass(f.run());
});

test("reports a differing non-localized directive attribute with both values", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { en: EN.replace('start="3"', 'start="4"') });
  expectFailure(f.run(), /en\.md:\d+ directive visual\{type="ten-frame-explorer"\}: attribute start is "4" here and "3" in nb\.md/);
});

test("reports differing mathematics with the section and the counterpart", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { en: EN.replace("Three and seven are a bond: $3 + 7 = 10$.", "Three and six: $3 + 6 = 9$.") });
  expectFailure(f.run(),
    /en\.md:\d+ section \{#what\}: expression 3\+6=9 has no counterpart in nb\.md \(nb\.md has 3\+7=10\)/,
    /nb\.md:\d+ section \{#what\}: expression 3\+7=10 has no counterpart in en\.md \(en\.md has 3\+6=9\)/);
});

test("reports directives present in one language only", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { en: EN.replace(':::example{title="Example: 8 + 5" id="example"}\nMake ten first: $8 + 5 = 13$.\n:::\n\n', "").replace(':::practice{definition="numbers.addition.within-10" version="1"}\n:::\n', "") });
  expectFailure(f.run(),
    /nb\.md:\d+ directive: directive example\{id="example"\} appears 1 time\(s\) here and 0 time\(s\) in en\.md/,
    /nb\.md:\d+ directive: directive practice\{definition="numbers\.addition\.within-10" version="1"\} appears 1 time\(s\) here and 0 time\(s\) in en\.md/);
});

test("reports an anchor, an attribute, and an expression divergence in one run", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { en: EN.replace("## Why? {#why}", "## Why? {#reason}").replace('start="3"', 'start="4"').replace("$3 + 7 = 10$.", "$3 + 6 = 9$.") });
  expectFailure(f.run(), /anchor: \{#reason\} is missing in nb\.md/, /attribute start is "4" here and "3" in nb\.md/, /expression 3\+6=9 has no counterpart in nb\.md/);
});

// ---------------------------------------------------------------------------------------------
// Ladders (T031)

test("rejects a ladder entry that belongs to another skill or does not exist, and duplicates", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.write("content/skills/numbers.addition-within-20.json", {
    ...baseAddition,
    ladder: [
      ...baseAddition.ladder,
      { definition: "algebra.linear-equations.basic", version: 1, description: { nb: "x", en: "y" } },
      { definition: "numbers.addition.within-10", version: 1, description: { nb: "x", en: "y" } },
      { definition: "numbers.addition.crossing-ten", version: 2, description: { nb: "x", en: "y" } },
    ],
  });
  expectFailure(f.run(),
    /numbers\.addition-within-20\.json ladder\[2\]: definition algebra\.linear-equations\.basic@1 belongs to skill algebra\.linear-equations, not numbers\.addition-within-20/,
    /ladder\[3\]: duplicate entry numbers\.addition\.within-10@1/,
    /ladder\[4\]: definition numbers\.addition\.crossing-ten@2 is not defined \(a file under content\/exercises\/\)/);
});

test("rejects a ladder entry missing a language and an empty ladder", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const [first] = baseAddition.ladder;
  await f.write("content/skills/numbers.addition-within-20.json", { ...baseAddition, ladder: [{ ...first, description: { nb: first.description.nb } }] });
  await f.write("content/skills/numbers.number-bonds-to-ten.json", { ...baseBonds, ladder: [] });
  expectFailure(f.run(),
    /addition-within-20\.json schema violation: \/ladder\/0\/description must have required property 'en'/,
    /number-bonds-to-ten\.json schema violation: \/ladder must NOT have fewer than 1 items/);
});

// ---------------------------------------------------------------------------------------------
// specs/004 contracts/skill-name.md: every skill carries a localized name

test("accepts a skill with a name in both languages", async (t) => {
  const f = await fixture(t);
  await f.skill("numbers.powers", [], "numbers.powers.json", { name: { nb: "Potenser", en: "Powers" } });
  expectPass(f.run(), /2 skill\(s\)/);
});

test("rejects a skill without a name, without English, with a blank name, or with another language", async (t) => {
  const f = await fixture(t);
  await f.skill("numbers.powers", [], "numbers.powers.json", { name: undefined });
  await f.skill("numbers.square-roots", [], "numbers.square-roots.json", { name: { nb: "Kvadratrøtter" } });
  await f.skill("numbers.integer-operations", [], "numbers.integer-operations.json", { name: { nb: "  ", en: "Operations with integers" } });
  await f.skill("geometry.area-perimeter", [], "geometry.area-perimeter.json", { name: { nb: "Areal og omkrets", en: "Area and perimeter", de: "Fläche" } });
  expectFailure(f.run(),
    /numbers\.powers\.json schema violation: \/ must have required property 'name'/,
    /numbers\.square-roots\.json schema violation: \/name must have required property 'en'/,
    /content\/skills\/numbers\.integer-operations\.json name\.nb: skill name in nb is missing or empty/,
    /geometry\.area-perimeter\.json schema violation: \/name must NOT have additional properties/);
});

// ---------------------------------------------------------------------------------------------
// PR 20 review: order-free visual matching, heading and introductory mathematics, references,
// unknown directive attributes, unterminated containers

test("matches repeated visuals as a multiset regardless of order", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const extraNb = ':::visual{type="ten-frame-explorer" start="1"}\n:::\n\n:::visual{type="ten-frame-explorer" start="2"}\n:::\n\n';
  const extraEn = ':::visual{type="ten-frame-explorer" start="2"}\n:::\n\n:::visual{type="ten-frame-explorer" start="1"}\n:::\n\n';
  await f.lesson("my-lesson", { nb: NB.replace("## Hvorfor? {#why}", extraNb + "## Hvorfor? {#why}"), en: EN.replace("## Why? {#why}", extraEn + "## Why? {#why}") });
  expectPass(f.run());
});

test("checks mathematics inside headings", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", { en: EN.replace("## What are number bonds? {#what}", "## What are number bonds, $\\int{2}$ and $2 + 2 = 4$? {#what}") });
  expectFailure(f.run(),
    /en\.md:\d+ section \{#what\}: unsupported notation "\\int" in \$\\int\{2\}\$/,
    /en\.md:\d+ section \{#what\}: expression 2\+2=4 has no counterpart in nb\.md/);
});

test("compares mathematics that appears before the first heading", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("my-lesson", {
    nb: NB.replace("## Hva er tiervenner? {#what}", "Først: $1 + 1 = 2$.\n\n## Hva er tiervenner? {#what}"),
    en: EN.replace("## What are number bonds? {#what}", "First: $2 + 2 = 4$.\n\n## What are number bonds? {#what}"),
  });
  expectFailure(f.run(),
    /nb\.md:\d+ section \(before the first heading\): expression 1\+1=2 has no counterpart in en\.md \(en\.md has 2\+2=4\)/,
    /en\.md:\d+ section \(before the first heading\): expression 2\+2=4 has no counterpart in nb\.md/);
});

test("resolves reference-style images and links before checking them", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  // An undefined reference such as ![x][nodef] is plain text in CommonMark, so only defined references reach the checks.
  const tail = "\n![][missing]\n\n[missing]: assets/nonexistent.svg\n\nSee [the other][other].\n\n[other]: nonexistent.md\n";
  await f.lesson("my-lesson", { en: EN + tail });
  expectFailure(f.run(),
    /en\.md:\d+ image: image assets\/nonexistent\.svg has no alternative text/,
    /en\.md:\d+ image: image assets\/nonexistent\.svg does not exist/,
    /en\.md:\d+ link: link nonexistent\.md does not exist/);
});

test("rejects unknown attributes on example and practice directives", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const mutate = (s) => s.replace('id="example"}', 'id="example" bogus="x"}').replace('version="1"}', 'version="1" bogus="y"}');
  await f.lesson("my-lesson", { nb: mutate(NB), en: mutate(EN) });
  expectFailure(f.run(),
    /en\.md:\d+ directive example\{id="example"\}: attribute bogus is not declared for example directives \(one of: title, id\)/,
    /en\.md:\d+ directive practice\{definition="numbers\.addition\.within-10" version="1"\}: attribute bogus is not declared for practice directives \(one of: definition, version\)/);
});

test("requires a closing fence on container directives", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const unterminated = (s) => s.replace(':::practice{definition="numbers.addition.within-10" version="1"}\n:::\n', ':::practice{definition="numbers.addition.within-10" version="1"}\n');
  await f.lesson("my-lesson", { nb: unterminated(NB), en: unterminated(EN) });
  expectFailure(f.run(), /nb\.md:\d+ directive practice: directive practice is not closed \(a closing ::: line\)/, /en\.md:\d+ directive practice: directive practice is not closed/);
});

test("uses the first definition of a duplicated reference label, as renderers do", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const tail = "\n![Frame][ref]\n\n[ref]: assets/missing.svg\n\n[ref]: assets/ten-frame-3-7.svg\n";
  await f.lesson("my-lesson", { en: EN + tail });
  expectFailure(f.run(), /en\.md:\d+ image: image assets\/missing\.svg does not exist/);
});

test("attributes a closing fence to one container and accepts fences inside blockquotes", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const nested = ':::example{title="Nested" id="nested"}\nText.\n\n:::visual{type="ten-frame-explorer" start="3"}\n:::\n\n';
  const quoted = '> :::visual{type="ten-frame-explorer" start="5"}\n> :::\n\n';
  const mutate = (s) => s.replace("## Øv {#practice}", nested + quoted + "## Øv {#practice}").replace("## Practise {#practice}", nested + quoted + "## Practise {#practice}");
  await f.lesson("my-lesson", { nb: mutate(NB), en: mutate(EN) });
  const result = f.run();
  expectFailure(result, /en\.md:\d+ directive example: directive example is not closed \(a closing ::: line\)/);
  assert.doesNotMatch(result.output, /directive visual is not closed/);
});

test("accepts a directive inside a list item and a longer closing fence", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const listed = '- :::visual{type="ten-frame-explorer" start="6"}\n  :::\n\n';
  const longer = ':::visual{type="ten-frame-explorer" start="7"}\n::::\n\n';
  const mutate = (s) => s.replace("## Øv {#practice}", listed + longer + "## Øv {#practice}").replace("## Practise {#practice}", listed + longer + "## Practise {#practice}");
  await f.lesson("my-lesson", { nb: mutate(NB), en: mutate(EN) });
  expectPass(f.run());
});

// ---------------------------------------------------------------------------------------------
// specs/006: self-checks (contracts/check-content.md). The file kind, its schema, and the cross-file rules (US3).

test("passes the repository's own content and counts its checks", () => {
  const result = spawnSync(process.execPath, [validator], { encoding: "utf8", timeout: 30000 });
  assert.ifError(result.error);
  expectPass({ status: result.status, output: result.stdout + result.stderr }, /Content validation passed: .*\d+ definition\(s\), \d+ check\(s\), /);
});

// ---------------------------------------------------------------------------------------------
// The missing part that makes ten (specs/014)

async function missingPart(f, mutate = (d) => d) {
  await f.skill("numbers.number-bonds-to-ten", [], "numbers.number-bonds-to-ten.json", {
    ladder: [{ definition: "numbers.number-bonds.missing-part", version: 1, description: { nb: "Hva mangler til 10?", en: "What is missing to make 10?" } }],
  });
  await f.definition("missing-part-to-ten", mutate(structuredClone(baseMissingPart)));
}

test("accepts the missing part that makes ten with the ten-frame as help", async (t) => {
  const f = await fixture(t);
  await missingPart(f);
  expectPass(f.run());
});

test("rejects missing-part bounds that leave zero to ten", async (t) => {
  const f = await fixture(t);
  await missingPart(f, (d) => ({ ...d, generator: { ...d.generator, parameters: { part: { min: 11, max: 20 } } } }));
  expectFailure(f.run(), /missing-part-to-ten\.json generator\.parameters\.part: (min|max) \d+ is outside the generator's domain 0–10/);
});

test("rejects the ten-frame for a missing part of another whole", async (t) => {
  const f = await fixture(t);
  await missingPart(f, (d) => ({ ...d, source: "fixed", generator: undefined, instance: { prompt: { a: 3, b: 8 }, validation: { answer: 5 } } }));
  expectFailure(f.run(), /ten-frame supports whole 10–10 but the task has whole 8/);
});

test("rejects a fixed missing part whose part is larger than its whole", async (t) => {
  const f = await fixture(t);
  await missingPart(f, (d) => ({ ...d, source: "fixed", generator: undefined, instance: { prompt: { a: 12, b: 10 }, validation: { answer: 0 } } }));
  expectFailure(f.run(), /a \+ \? = b needs b to be at least a, but 12 \+ \? = 10 gives -2/);
});

test("rejects the ten-frame as help for an addition question", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.definition("addition-within-10", { ...baseWithin10, representations: { help: ["ten-frame"], explanation: ["groups"] } });
  expectFailure(f.run(), /representations\.help\[0\]: ten-frame draws missing-part questions, but integer-answer@1 judges addition questions/);
});

// ---------------------------------------------------------------------------------------------
// Adding and subtracting with negative numbers (specs/015)

const baseAddNegative = await json("content/exercises/numbers/add-a-negative.json");

async function addNegative(f, mutate = (d) => d) {
  await f.skill("numbers.adding-negative-numbers", [], "numbers.adding-negative-numbers.json", {
    ladder: [{ definition: "numbers.adding-negative-numbers.add-a-negative", version: 1, description: { nb: "Legg til et negativt tall.", en: "Add a negative number." } }],
  });
  await f.definition("add-a-negative", mutate(structuredClone(baseAddNegative)));
}

const withParameters = (parameters) => (d) => ({ ...d, generator: { ...d.generator, parameters: { ...d.generator.parameters, ...parameters } } });
const fixedAs = (prompt, answer) => (d) => ({ ...d, source: "fixed", generator: undefined, instance: { prompt, validation: { answer } } });

test("accepts a sum with negative numbers and the number line as help", async (t) => {
  const f = await fixture(t);
  await addNegative(f);
  expectPass(f.run());
});

test("rejects negative-number bounds that admit no question", async (t) => {
  const f = await fixture(t);
  await addNegative(f, withParameters({ second: { min: 0, max: 0 } }));
  expectFailure(f.run(), /generator\.parameters: no first number within -6–9 and second number within 0–0, other than 0, give a result within -10–8/);
});

test("rejects enormous negative-number bounds without listing the pairs", { timeout: 20_000 }, async (t) => {
  const f = await fixture(t);
  await addNegative(f, withParameters({ first: { min: 0, max: 2_000_000_000 }, second: { min: 1, max: 2_000_000_000 }, result: { min: -5, max: -1 } }));
  expectFailure(f.run(), /generator\.parameters: no first number within 0–2000000000 and second number within 1–2000000000, other than 0, give a result within -5–-1/);
});

test("finds the same questions by intervals as by listing every pair", () => {
  const bounds = [];
  for (let min = -3; min <= 3; min++) for (let max = min; max <= 3; max++) bounds.push([min, max]);
  for (const [relation, sign] of [["integer-sum", 1], ["integer-difference", -1]]) {
    for (const start of bounds) for (const change of bounds) for (const end of [[-9, -5], [-4, -4], [-1, 0], [0, 0], [2, 3], [6, 9]]) {
      let listed = false;
      for (let a = start[0]; a <= start[1]; a++) for (let b = change[0]; b <= change[1]; b++) listed ||= b !== 0 && a + sign * b >= end[0] && a + sign * b <= end[1];
      assert.equal(feasible(relation, { start, change, end }), listed, JSON.stringify({ relation, start, change, end }));
    }
  }
});

test("rejects a result the number line cannot show", async (t) => {
  const f = await fixture(t);
  await addNegative(f, withParameters({ result: { min: -12, max: 8 } }));
  expectFailure(f.run(), /number-line supports end -10–10 but the definition allows end -12–8/);
});

test("rejects a fixed sum that adds nothing or leaves the number line", async (t) => {
  const f = await fixture(t);
  await addNegative(f, fixedAs({ a: 5, b: 0 }, 5));
  expectFailure(f.run(), /a \+ b needs b other than 0, because 5 \+ 0 moves nothing/);
  const g = await fixture(t);
  await addNegative(g, fixedAs({ a: -5, b: -6 }, -11));
  expectFailure(g.run(), /number-line supports end -10–10 but the task has end -11/);
});

test("rejects a validator of the other operation", async (t) => {
  const f = await fixture(t);
  await addNegative(f, (d) => ({ ...d, validator: { name: "integer-difference-answer", version: 1 }, misconceptionCodes: ["diff.sign"] }));
  expectFailure(f.run(), /integer-difference-answer@1 judges integer-difference questions, but integer-sum@1 generates integer-sum/);
});

// ---------------------------------------------------------------------------------------------
// Fractions (specs/016)

const FRACTIONS = {
  bar: ["numbers.fractions", "read-a-bar", "read-a-bar"],
  equal: ["numbers.equal-fractions", "more-parts", "more-parts"],
  add: ["numbers.adding-fractions", "add", "add-fractions"],
  subtract: ["numbers.adding-fractions", "subtract", "subtract-fractions"],
};

async function addFractions(f, family, mutate = (d) => d) {
  const [skill, name, file] = FRACTIONS[family];
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${name}`, version: 1, description: { nb: "Brøk.", en: "Fractions." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each kind of fraction question", async (t) => {
  for (const family of Object.keys(FRACTIONS)) {
    const f = await fixture(t);
    await addFractions(f, family);
    expectPass(f.run());
  }
});

test("accepts a fixed fraction question with its answer written as a fraction", async (t) => {
  const f = await fixture(t);
  await addFractions(f, "bar", fixedAs({ a: 3, b: 4 }, "3/4"));
  expectPass(f.run());
  const g = await fixture(t);
  await addFractions(g, "bar", fixedAs({ a: 3, b: 4 }, "3/0"));
  const h = await fixture(t);
  await addFractions(h, "bar", fixedAs({ a: 3, b: 4 }, ["3/4"]));
  expectFailure(h.run(), /instance\.validation\.answer: expected a fraction for validator/);
  expectFailure(g.run(), /instance\.validation\.answer: expected a fraction for validator fraction-part-answer@1 \(text such as "3\/4"\)/);
});

test("rejects fraction bounds that admit no question, also enormous ones", { timeout: 20_000 }, async (t) => {
  const cases = [
    ["bar", { coloured: { min: 4, max: 9 }, parts: { min: 2, max: 4 } }, /no number of coloured parts within 4–9 is at least 1 and less than a number of parts within 2–4/],
    ["equal", { from: { min: 5, max: 5 }, to: { min: 6, max: 9 } }, /no denominator within 5–5 is a multiple or a divisor of another denominator within 6–9/],
    ["equal", { from: { min: 13, max: 2_000_000_000 }, to: { min: 13, max: 2_000_000_000 } }, /outside the generator's domain 2–12/],
  ];
  for (const [family, parameters, pattern] of cases) {
    const f = await fixture(t);
    await addFractions(f, family, withParameters(parameters));
    expectFailure(f.run(), pattern);
  }
});

test("rejects a fixed fraction question without an answer of its kind", async (t) => {
  const cases = [
    ["bar", { a: 4, b: 4 }, "1", /a fraction picture needs a from 1 to b − 1, but a is 4 and b is 4/],
    ["equal", { a: 1, b: 2 }, 3, /a\/b = \?\/c needs c as an integer/],
    ["equal", { a: 1, b: 4, c: 6 }, 3, /needs two different denominators where one is a multiple of the other, but b is 4 and c is 6/],
    ["equal", { a: 1, b: 4, c: 2 }, 3, /needs a whole number above the line, but 1\/4 = \?\/2 gives 2\/4/],
    ["bar", { a: 1, b: 13 }, "1/13", /a fraction needs 2–12 parts, but has 13/],
    ["equal", { a: 1, b: 2, c: 14 }, 7, /a fraction needs 2–12 parts, but has 14/],
    ["subtract", { a: 5, b: 2, c: 13 }, "3/13", /a fraction needs 2–12 parts, but has 13/],
    ["add", { a: 3, b: 3, c: 5 }, "6/5", /needs a and b of at least 1 with a \+ b at most c, but a is 3, b is 3, and c is 5/],
    ["subtract", { a: 2, b: 2, c: 5 }, "0", /needs b of at least 1, a greater than b, and a at most c, but a is 2, b is 2, and c is 5/],
  ];
  for (const [family, prompt, answer, pattern] of cases) {
    const f = await fixture(t);
    await addFractions(f, family, fixedAs(prompt, answer));
    expectFailure(f.run(), pattern);
  }
});

test("checks a fraction visual with all its numbers (specs/016)", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  const lines = ['equal-fraction" a="1" b="4" c="6', 'fraction-sum" a="3" b="3" c="5', 'fraction-difference" a="5" b="2" c="8', 'equal-fractions-explorer" a="2" b="2'].map((v) => `\n:::visual{type="${v}"}\n:::\n`).join("");
  await f.lesson("my-lesson", {
    json: { visuals: ["ten-frame-explorer", "make-ten", "equal-fraction", "fraction-sum", "fraction-difference", "equal-fractions-explorer"] },
    en: EN + lines,
    nb: NB + lines,
  });
  const result = f.run();
  expectFailure(
    result,
    /directive visual\{type="equal-fraction"\}: a\/b = \?\/c needs two different denominators/,
    /directive visual\{type="fraction-sum"\}: a\/c \+ b\/c needs a and b of at least 1/,
    /equal-fractions-explorer needs a fraction between 0 and 1 with at most 6 parts, but a\/b is 2\/2/,
  );
  assert.doesNotMatch(result.output, /type="fraction-difference"/);
});

// ---------------------------------------------------------------------------------------------
// A part of a whole, and percent (specs/017)

const SHARES = {
  of: ["numbers.fraction-of-a-number", "several-parts", "several-parts-of-a-number"],
  grid: ["numbers.percent", "read-a-grid", "read-a-grid"],
  convert: ["numbers.percent", "fraction-as-percent", "fraction-as-percent"],
  percent: ["numbers.percent-of-a-number", "several-parts", "several-parts-percent"],
};

async function addShare(f, family, mutate = (d) => d) {
  const [skill, name, file] = SHARES[family];
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${name}`, version: 1, description: { nb: "Del.", en: "A part." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each kind of question about a part of a whole, generated and fixed", async (t) => {
  const fixed = { of: [{ a: 3, b: 4, c: 12 }, 9], grid: [{ a: 34, b: 100 }, 34], convert: [{ a: 3, b: 4 }, 75], percent: [{ a: 75, b: 80 }, 60] };
  for (const family of Object.keys(SHARES)) {
    for (const mutate of [(d) => d, fixedAs(...fixed[family])]) {
      const f = await fixture(t);
      await addShare(f, family, mutate);
      expectPass(f.run());
    }
  }
});

test("rejects bounds that admit no part of a whole", async (t) => {
  const cases = [
    ["of", { coloured: { min: 4, max: 9 }, parts: { min: 2, max: 4 }, each: { min: 2, max: 3 } }, /no number of coloured parts within 4–9 is at least 1 and less than a number of parts within 2–4/],
    ["convert", { coloured: { min: 1, max: 9 }, parts: { min: 6, max: 9 } }, /less than 2, 4, 5, or 10 parts within 6–9/],
    ["percent", { coloured: { min: 2, max: 2 }, parts: { min: 2, max: 4 }, each: { min: 2, max: 3 } }, /no number of coloured parts within 2–2 makes a fraction in lowest terms/],
    ["grid", { coloured: { min: 1, max: 100 } }, /outside the generator's domain 1–99/],
  ];
  for (const [family, parameters, pattern] of cases) {
    const f = await fixture(t);
    await addShare(f, family, withParameters(parameters));
    expectFailure(f.run(), pattern);
  }
});

test("rejects a fixed part of a whole that no figure draws", async (t) => {
  const cases = [
    ["of", { a: 4, b: 4, c: 12 }, 12, /a\/b of c needs a from 1 to b − 1, but a is 4 and b is 4/],
    ["of", { a: 1, b: 4 }, 3, /a\/b of c needs c as an integer/],
    ["of", { a: 1, b: 4, c: 13 }, 3, /one part must be a whole number within 2–20, but 13 in 4 equal parts gives 13\/4/],
    ["of", { a: 1, b: 13, c: 26 }, 2, /a fraction needs 2–12 parts, but has 13/],
    ["grid", { a: 5, b: 10 }, 5, /a grid needs a from 1 to 99 and b 100, but a is 5 and b is 10/],
    ["convert", { a: 1, b: 3 }, 33, /a\/b = \? % needs b to be 2, 4, 5, or 10, but b is 3/],
    ["percent", { a: 15, b: 80 }, 12, /a % of b needs a to be 10, 20, 25, 30, 40, 50, 60, 70, 75, 80, or 90, but a is 15/],
    ["percent", { a: 25, b: 30 }, 7, /one part must be a whole number within 2–20, but 30 in 4 equal parts gives 30\/4/],
  ];
  for (const [family, prompt, answer, pattern] of cases) {
    const f = await fixture(t);
    await addShare(f, family, fixedAs(prompt, answer));
    expectFailure(f.run(), pattern);
  }
});

test("checks a percent visual with all its numbers, and takes both division signs for one (specs/017)", async (t) => {
  const visuals = (types) => types.map((v) => `\n:::visual{type="${v}"}\n:::\n`).join("");
  const write = async (f, types, nb, en) => {
    await f.pilot();
    await f.lesson("my-lesson", {
      json: { visuals: ["ten-frame-explorer", "make-ten", ...types.map((v) => v.split('"')[0])] },
      nb: `${NB}\n$$${nb}$$\n${visuals(types)}`,
      en: `${EN}\n$$${en}$$\n${visuals(types)}`,
    });
    return f.run();
  };
  expectPass(await write(await fixture(t), ['fraction-of" a="2" b="5" c="20', 'percent-of" a="60" b="30', 'percent-bar-explorer" whole="40'], "100 % : 4 = 25 %", "100% ÷ 4 = 25%"));
  expectFailure(await write(await fixture(t), ['fraction-of" a="2" b="5" c="21'], "12 : 4", "12 ÷ 4"), /one part must be a whole number within 2–20, but 21 in 5 equal parts/);
  expectFailure(await write(await fixture(t), ['percent-bar-explorer" whole="45'], "12 : 4", "12 ÷ 4"), /percent-bar-explorer needs a whole number that ten equal parts make, but 10 % of 45 is 45\/10/);
  expectFailure(await write(await fixture(t), ['percent-explorer" coloured="25'], "12 : 4", "12 ÷ 3"), /expression 12÷3 has no counterpart in /);
});

test("dispatches a check file to the self-check schema and reports its violations with the path", async (t) => {
  const cases = [
    ["a missing title.en", (c) => ({ ...c, title: { nb: c.title.nb } }), /must have required property 'en'/],
    ["an empty question list", (c) => ({ ...c, questions: [] }), /\/questions must NOT have fewer than 1 items/],
    ["eleven questions", (c) => ({ ...c, questions: Array.from({ length: 11 }, (_, i) => ({ definition: "numbers.addition.within-10", version: 1, seed: String(i) })) }), /\/questions must NOT have more than 10 items/],
    ["a seed with a leading zero", (c) => ({ ...c, questions: [{ ...c.questions[0], seed: "01" }] }), /\/questions\/0\/seed must match pattern/],
  ];
  for (const [name, mutate, pattern] of cases) {
    await t.test(name, async (tt) => {
      const f = await fixture(tt);
      await f.pilot();
      await f.write("content/checks/numbers/addition-within-20.json", mutate(baseCheck));
      expectFailure(f.run(), new RegExp(`content/checks/numbers/addition-within-20\\.json schema violation: .*${pattern.source}`));
    });
  }
});

test("accepts a valid check file and counts it", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.write("content/checks/numbers/addition-within-20.json", baseCheck);
  expectPass(f.run(), /3 skill\(s\), 0 lesson\(s\), 4 definition\(s\), 1 check\(s\), 5 registries/);
});

// specs/006 tasks T039: the cross-file rules of contracts/check-content.md "The content check", one exact line each.
const CHECK_FILE = "content/checks/numbers/addition-within-20.json";
const question = (definition, seed) => (seed === undefined ? { definition, version: 1 } : { definition, version: 1, seed });

function expectLine(result, line) {
  assert.equal(result.status, 1, result.output);
  assert.ok(result.output.split(/\r?\n/).includes(line), `expected the line\n  ${line}\nin\n${result.output}`);
  assert.doesNotMatch(result.output, /Validation tooling error/);
}

test("reports each malformed check with its file, field, and problem", async (t) => {
  const cases = [
    ["an unknown skill", (c) => ({ ...c, skill: "numbers.nope" }), `${CHECK_FILE} skill: skill numbers.nope is not a defined skill`],
    ["a retired skill ID, with the hint", (c) => ({ ...c, skill: "arithmetic.addition" }), `${CHECK_FILE} skill: skill arithmetic.addition is not a defined skill (the registry uses numbers.*)`],
    ["an unknown definition", (c) => ({ ...c, questions: [question("numbers.addition.nope", "1")] }), `${CHECK_FILE} questions[0].definition: numbers.addition.nope@1 is not a pilot exercise definition`],
    ["an unknown version", (c) => ({ ...c, questions: [c.questions[0], { ...c.questions[1], version: 2 }] }), `${CHECK_FILE} questions[1].definition: numbers.addition.within-10@2 is not a pilot exercise definition`],
    ["a 0.1 exploratory exercise", (c) => ({ ...c, questions: [question("algebra.linear-equations.basic")] }), `${CHECK_FILE} questions[0].definition: algebra.linear-equations.basic@1 is not a pilot exercise definition`],
    ["another skill's definition", (c) => ({ ...c, skill: "numbers.number-bonds-to-ten" }), `${CHECK_FILE} questions[0].definition: numbers.addition.within-10@1 serves numbers.addition-within-20, not numbers.number-bonds-to-ten; a check covers one skill`],
    ["a generated question without a seed", (c) => ({ ...c, questions: [c.questions[0], question("numbers.addition.crossing-ten")] }), `${CHECK_FILE} questions[1]: numbers.addition.crossing-ten@1 is generated; give the seed of the question`],
    ["a fixed question with a seed", (c) => ({ ...c, questions: [question("numbers.addition.four-plus-four", "3")] }), `${CHECK_FILE} questions[0].seed: numbers.addition.four-plus-four@1 is a fixed task; remove the seed`],
    ["a seed of 2^64", (c) => ({ ...c, questions: [question("numbers.addition.within-10", "18446744073709551616")] }), `${CHECK_FILE} questions[0].seed: seed is outside the unsigned 64-bit range`],
    ["the same generated question twice", (c) => ({ ...c, questions: [...c.questions, question("numbers.addition.within-10", "24")] }), `${CHECK_FILE} questions[4]: the same question as questions[1]`],
    ["the same fixed question twice", (c) => ({ ...c, questions: [question("numbers.addition.four-plus-four"), c.questions[0], question("numbers.addition.four-plus-four")] }), `${CHECK_FILE} questions[2]: the same question as questions[0]`],
  ];
  for (const [name, mutate, line] of cases) {
    await t.test(name, async (tt) => {
      const f = await fixture(tt);
      await f.pilot();
      await f.write(CHECK_FILE, mutate(baseCheck));
      expectLine(f.run(), line);
    });
  }
});

test("accepts the largest unsigned 64-bit seed", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.write(CHECK_FILE, { ...baseCheck, questions: [question("numbers.addition.within-10", "18446744073709551615")] });
  expectPass(f.run(), /1 check\(s\)/);
});

test("rejects a duplicate check identity, naming the other file", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.write(CHECK_FILE, baseCheck);
  await f.write("content/checks/numbers/copy.json", baseCheck);
  expectLine(f.run(), `content/checks/numbers/copy.json duplicate check identity numbers.addition.check-within-20 version 1; also defined in ${CHECK_FILE}`);
});

test("allows two versions of the same check", async (t) => {
  const f = await fixture(t);
  await f.pilot();
  await f.write(CHECK_FILE, baseCheck);
  await f.write("content/checks/numbers/addition-within-20-v2.json", { ...baseCheck, version: 2 });
  expectPass(f.run(), /2 check\(s\)/);
});

test("lists the self-check schema among the known schemas", async (t) => {
  const f = await fixture(t);
  await f.write("content/exercises/other.json", { $schema: "../../schemas/other.schema.json" });
  expectFailure(f.run(), /unknown schema other\.schema\.json \(one of: .*self-check\.pilot\.schema\.json/);
});

// ---------------------------------------------------------------------------------------------
// specs/003: the lesson-facts agreement fixture through the validator's parser. The C# reader
// (MathKX.Content.LessonFactsReader) is tested against the same file, so the two cannot drift apart.

test("extracts the lesson-facts fixture as recorded", async () => {
  const { parseLessonMarkdown } = await import("./lib/markdown.mjs");
  const fixture = JSON.parse(await readFile(path.join(repoRoot, "specs/003-lesson-rendering/contracts/lesson-facts.fixture.json"), "utf8"));
  assert.ok(fixture.cases.length >= 9);
  for (const c of fixture.cases) {
    const parsed = parseLessonMarkdown("---\ntitle: t\nobjective: o\n---\n\n" + c.markdown);
    const visuals = parsed.directives
      .filter((d) => d.name === "visual")
      .map((d) => ({ type: d.attributes.type, attributes: Object.fromEntries(Object.entries(d.attributes).filter(([k]) => k !== "type")) }));
    assert.deepEqual({ expressions: parsed.math.map((m) => m.value), visuals }, c.expected, c.name);
  }
});

// ---------------------------------------------------------------------------------------------
// Area and perimeter (specs/018)

const SHAPES = {
  around: ["geometry.perimeter", "count-around", "count-around"],
  perimeter: ["geometry.perimeter", "from-sides", "perimeter-from-sides"],
  squares: ["geometry.area", "count-squares", "count-squares"],
  area: ["geometry.area", "from-sides", "area-from-sides"],
  split: ["geometry.area-perimeter", "l-area", "l-area"],
  outline: ["geometry.area-perimeter", "l-perimeter", "l-perimeter"],
};

async function addShape(f, family, mutate = (d) => d) {
  const [skill, name, file] = SHAPES[family];
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${name}`, version: 1, description: { nb: "Figur.", en: "A figure." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each kind of question about area and perimeter, generated and fixed", async (t) => {
  const fixed = {
    around: [{ a: 5, b: 3 }, 16],
    perimeter: [{ a: 13, b: 5 }, 36],
    squares: [{ a: 6, b: 4 }, 24],
    area: [{ a: 8, b: 3 }, 24],
    split: [{ a: 8, b: 5, c: 3, d: 2 }, 34],
    outline: [{ a: 8, b: 5, c: 3, d: 2 }, 26],
  };
  for (const family of Object.keys(SHAPES)) {
    for (const mutate of [(d) => d, fixedAs(...fixed[family])]) {
      const f = await fixture(t);
      await addShape(f, family, mutate);
      expectPass(f.run());
    }
  }
});

test("rejects bounds that admit no figure", async (t) => {
  const cases = [
    ["around", { width: { min: 0, max: 0 } }, /no width within 0–0 is at least 1/, /width: min 0 is outside the generator's domain 1–20/],
    ["split", { width: { min: 4, max: 8 }, height: { min: 3, max: 6 }, cutWidth: { min: 9, max: 9 }, cutHeight: { min: 1, max: 4 } }, /no L-shape has a width of at least 3 within 4–8 and a cutWidth of at least 1 and less than it within 9–9/],
    ["outline", { width: { min: 1, max: 2 }, height: { min: 3, max: 6 }, cutWidth: { min: 1, max: 1 }, cutHeight: { min: 1, max: 1 } }, /width: min 1 is outside the generator's domain 3–10/],
  ];
  for (const [family, parameters, ...patterns] of cases) {
    const f = await fixture(t);
    await addShape(f, family, withParameters(parameters));
    expectFailure(f.run(), ...patterns);
  }
});

test("rejects a fixed figure that no figure draws", async (t) => {
  const cases = [
    ["around", { a: 0, b: 3 }, 6, /a rectangle needs a and b of at least 1, but a is 0 and b is 3/],
    ["around", { a: 11, b: 3 }, 28, /grid-rectangle supports width 1–10 but the task has width 11/],
    ["perimeter", { a: 21, b: 3 }, 48, /side-rectangle supports width 1–20 but the task has width 21/],
    ["split", { a: 8, b: 5, c: 8, d: 2 }, 24, /an L-shape needs a and b of at least 3, c from 1 to a − 1, and d from 1 to b − 1, but a, b, c, and d are 8, 5, 8, and 2/],
    ["outline", { a: 8, b: 5, c: 3, d: 5 }, 26, /but a, b, c, and d are 8, 5, 3, and 5/],
  ];
  for (const [family, prompt, answer, pattern] of cases) {
    const f = await fixture(t);
    await addShape(f, family, fixedAs(prompt, answer));
    expectFailure(f.run(), pattern);
  }
});

test("keeps a figure within what the service draws, also without help (PR 99 review)", async (t) => {
  const noHelp = (d) => ({ ...d, representations: { help: [], explanation: [] } });
  const cases = [
    ["squares", (d) => noHelp(fixedAs({ a: 11, b: 3 }, 33)(d)), /grid-area questions need width within 1–10, but the task has width 11/],
    ["around", (d) => noHelp(withParameters({ width: { min: 2, max: 12 } })(d)), /grid-perimeter questions need width within 1–10, but the definition allows width 2–12/],
    ["area", (d) => noHelp(fixedAs({ a: 21, b: 3 }, 63)(d)), /side-area questions need width within 1–20, but the task has width 21/],
    ["outline", (d) => noHelp(fixedAs({ a: 11, b: 5, c: 3, d: 2 }, 32)(d)), /l-perimeter questions need width within 3–10, but the task has width 11/],
  ];
  for (const [family, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addShape(f, family, mutate);
    expectFailure(f.run(), pattern);
  }
});

test("reports a bound left out of a figure, not a tooling error (PR 99 review)", async (t) => {
  for (const [family, parameters, pattern] of [
    ["around", { width: { min: 0, max: 0 } }, /no width within 0–0 is at least 1/],
    ["split", { width: { min: 1, max: 2 }, height: { min: 3, max: 6 }, cutWidth: { min: 1, max: 1 } }, /no L-shape has a width of at least 3 within 1–2/],
  ]) {
    const f = await fixture(t);
    await addShape(f, family, (d) => ({ ...d, generator: { ...d.generator, parameters } }));
    expectFailure(f.run(), pattern, /is not given/);
  }
});

test("checks a figure visual with all its numbers (specs/018)", async (t) => {
  const visuals = (types) => types.map((v) => `\n:::visual{type="${v}"}\n:::\n`).join("");
  const write = async (f, types) => {
    await f.pilot();
    await f.lesson("my-lesson", {
      json: { visuals: ["ten-frame-explorer", "make-ten", ...types.map((v) => v.split('"')[0])] },
      nb: `${NB}\n${visuals(types)}`,
      en: `${EN}\n${visuals(types)}`,
    });
    return f.run();
  };
  expectPass(await write(await fixture(t), ['perimeter-explorer" width="4" height="3', 'grid-area" a="5" b="3', 'side-perimeter" a="9" b="4', 'l-area" a="8" b="5" c="3" d="2']));
  expectFailure(await write(await fixture(t), ['area-explorer" width="11" height="3']), /attribute width is 11, outside the declared range 1–10/);
  expectFailure(await write(await fixture(t), ['l-perimeter" a="8" b="5" c="3']), /attribute d is required for component l-perimeter/);
  expectFailure(await write(await fixture(t), ['l-area" a="8" b="5" c="8" d="2']), /visual\{type="l-area"\}: an L-shape needs .* but a, b, c, and d are 8, 5, 8, and 2/);
});

// specs/019: powers, square roots, and Pythagoras.
const POWERS = {
  square: ["numbers.powers", "square-numbers", "numbers/square-numbers", [{ a: 7, b: 2 }, 49]],
  power: ["numbers.powers", "powers", "numbers/powers", [{ a: 3, b: 4 }, 81]],
  root: ["numbers.square-roots", "of-square-numbers", "numbers/square-roots", [{ a: 36, b: 2 }, 6]],
  hypotenuse: ["geometry.pythagorean-theorem", "hypotenuse", "geometry/hypotenuse", [{ a: 6, b: 8 }, 10]],
  leg: ["geometry.pythagorean-theorem", "leg", "geometry/leg", [{ a: 5, b: 13 }, 12]],
};

async function addPower(f, family, mutate = (d) => d) {
  const [skill, name, file] = POWERS[family];
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${name}`, version: 1, description: { nb: "Potens.", en: "A power." } }] });
  await f.definition(file.split("/")[1], mutate(await json(`content/exercises/${file}.json`)));
}

test("accepts each kind of question about powers, roots, and triangles, generated and fixed", async (t) => {
  for (const family of Object.keys(POWERS)) {
    for (const mutate of [(d) => d, fixedAs(...POWERS[family][3])]) {
      const f = await fixture(t);
      await addPower(f, family, mutate);
      expectPass(f.run());
    }
  }
});

test("rejects bounds and fixed questions that no power or triangle has", async (t) => {
  const cases = [
    ["power", withParameters({ base: { min: 5, max: 10 }, exponent: { min: 5, max: 6 } }), /no base within 5–10 has an exponent of at least 2 within 5–6 with a power of at most 1000/],
    ["hypotenuse", withParameters({ a: { min: 3, max: 4 }, b: { min: 6, max: 7 } }), /no short sides within 3–4 and 6–7 has a whole hypotenuse of at most 30/],
    ["leg", fixedAs({ a: 5, b: 6 }, 3), /a right triangle with short side and hypotenuse 5 and 6 has no a whole other short side/],
    ["root", fixedAs({ a: 50, b: 2 }, 7), /a square root needs a that is the square of a whole number from 1 to 10/],
  ];
  for (const [family, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addPower(f, family, mutate);
    expectFailure(f.run(), pattern);
  }
});

test("reports huge bounds at once instead of searching them (PR 100 review)", async (t) => {
  for (const [family, parameters, pattern] of [
    // No question fits, so without a cap the search would run through every pair.
    ["power", { base: { min: 1000, max: 1_000_000_000 }, exponent: { min: 2, max: 1_000_000_000 } }, /base: max 1000000000 is outside the generator's domain/],
    ["hypotenuse", { a: { min: 1000, max: 1_000_000_000 }, b: { min: 3, max: 1_000_000_000 } }, /a: max 1000000000 is outside the generator's domain/],
  ]) {
    const f = await fixture(t);
    await addPower(f, family, withParameters(parameters));
    const started = Date.now();
    expectFailure(f.run(), pattern);
    assert.ok(Date.now() - started < 10_000, "the check searched the author's bounds");
  }
});

// specs/020: multiplication and division.
const PRODUCTS = {
  groups: ["numbers.multiplication", "equal-groups", "numbers/equal-groups", [{ a: 4, b: 3 }, 12]],
  times: ["numbers.multiplication-tables", "times-tables", "numbers/times-tables", [{ a: 7, b: 8 }, 56]],
  quotient: ["numbers.division", "divide", "numbers/divide", [{ a: 56, b: 8 }, 7]],
};

function withoutQuotient(d) {
  const changed = withParameters({ divisor: { min: 1, max: 1 } })(d);
  delete changed.generator.parameters.quotient;
  return changed;
}

async function addProduct(f, family, mutate = (d) => d) {
  const [skill, name, file] = PRODUCTS[family];
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${name}`, version: 1, description: { nb: "Ganging.", en: "Multiplying." } }] });
  await f.definition(file.split("/")[1], mutate(await json(`content/exercises/${file}.json`)));
}

test("accepts each kind of question about multiplication and division, generated and fixed", async (t) => {
  for (const family of Object.keys(PRODUCTS)) {
    for (const mutate of [(d) => d, fixedAs(...PRODUCTS[family][3])]) {
      const f = await fixture(t);
      await addProduct(f, family, mutate);
      expectPass(f.run());
    }
  }
});

test("rejects products and divisions that no figure can show", async (t) => {
  const cases = [
    ["groups", fixedAs({ a: 6, b: 3 }, 18), /groups-of questions need groups within 2–5, but the task has groups 6/],
    ["times", fixedAs({ a: 11, b: 3 }, 33), /times questions need groups within 1–10, but the task has groups 11/],
    ["quotient", fixedAs({ a: 13, b: 3 }, 4), /a division needs a divisor b of at least 2 that divides a/],
    ["quotient", withParameters({ divisor: { min: 1, max: 1 } }), /no divisor within 1–1 of at least 2/],
    ["quotient", withoutQuotient, /no divisor within 1–1 of at least 2/], // a missing bound is reported, not thrown on (PR 101 review)
  ];
  for (const [family, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addProduct(f, family, mutate);
    expectFailure(f.run(), pattern);
  }
});

// specs/021: multiplying and dividing negative numbers.
const SIGNED = {
  times: ["negative-times", [{ a: -3, b: -4 }, 12]],
  divide: ["divide-negatives", [{ a: -12, b: 3 }, -4]],
};

async function addSigned(f, family, mutate = (d) => d) {
  const [name] = SIGNED[family];
  const skill = "numbers.integer-operations";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${name}`, version: 1, description: { nb: "Negative tall.", en: "Negative numbers." } }] });
  await f.definition(name, mutate(await json(`content/exercises/numbers/${name}.json`)));
}

test("accepts each kind of question with negative numbers, generated and fixed", async (t) => {
  for (const family of Object.keys(SIGNED)) {
    for (const mutate of [(d) => d, fixedAs(...SIGNED[family][1])]) {
      const f = await fixture(t);
      await addSigned(f, family, mutate);
      expectPass(f.run());
    }
  }
});

test("rejects products and divisions with no negative number, a zero, or numbers beyond 10", async (t) => {
  const cases = [
    ["times", fixedAs({ a: 3, b: 4 }, 12), /a product with negative numbers needs a and b other than 0, at least one negative/],
    ["times", fixedAs({ a: -11, b: 2 }, -22), /signed-product questions need first within -10–10, but the task has first -11/],
    ["divide", fixedAs({ a: 12, b: 3 }, 4), /a division with negative numbers needs/],
    ["divide", fixedAs({ a: -7, b: 1 }, -7), /a division with negative numbers needs/],
    ["times", withParameters({ first: { min: 1, max: 5 }, second: { min: 1, max: 5 } }), /no first within 1–5 and second within 1–5 give two factors/],
    ["divide", withParameters({ divisor: { min: 1, max: 1 } }), /no divisor within 1–1/],
  ];
  for (const [family, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addSigned(f, family, mutate);
    expectFailure(f.run(), pattern);
  }
});

// specs/022: adding and subtracting fractions with different denominators.
const UNLIKE = {
  half: ["add-to-a-half", "add-to-a-half", [{ a: 1, b: 2, c: 1, d: 4 }, "3/4"]],
  add: ["add", "add-unlike", [{ a: 1, b: 2, c: 1, d: 3 }, "5/6"]],
  subtract: ["subtract", "subtract-unlike", [{ a: 3, b: 4, c: 1, d: 6 }, "7/12"]],
};

async function addUnlike(f, family, mutate = (d) => d) {
  const [name, file] = UNLIKE[family];
  const skill = "numbers.unlike-fractions";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${name}`, version: 1, description: { nb: "Ulike nevnere.", en: "Different denominators." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each kind of question with different denominators, generated and fixed", async (t) => {
  for (const family of Object.keys(UNLIKE)) {
    for (const mutate of [(d) => d, fixedAs(...UNLIKE[family][2])]) {
      const f = await fixture(t);
      await addUnlike(f, family, mutate);
      expectPass(f.run());
    }
  }
});

test("rejects sums and differences with the same denominator, too many parts, or past one whole", async (t) => {
  const cases = [
    ["add", fixedAs({ a: 1, b: 2, c: 1, d: 2 }, "1"), /a\/b \+ c\/d needs two different denominators from 2–12 with a common denominator of at most 12, but b is 2 and d is 2/],
    ["add", fixedAs({ a: 1, b: 4, c: 1, d: 5 }, "9/20"), /common denominator of at most 12, but b is 4 and d is 5/],
    ["add", fixedAs({ a: 3, b: 4, c: 1, d: 2 }, "5/4"), /a\/b \+ c\/d needs a sum of at most 1, but 3\/4 \+ 1\/2 is 5\/4/],
    ["subtract", fixedAs({ a: 1, b: 3, c: 1, d: 2 }, "1/6"), /a\/b − c\/d needs a difference above 0/],
    ["add", fixedAs({ a: 1, b: 2, c: 2, d: 4 }, "1"), /a\/b \+ c\/d needs both fractions in lowest terms, but they are 1\/2 and 2\/4/],
    ["add", fixedAs({ a: 1, b: 2, c: 1 }, "1"), /needs d as an integer/],
    ["add", withParameters({ first: { min: 5, max: 5 }, second: { min: 7, max: 9 } }), /no first within 5–5 and second within 7–9 are two different denominators/],
  ];
  for (const [family, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addUnlike(f, family, mutate);
    expectFailure(f.run(), pattern);
  }
});

// specs/023: equations with negative numbers.
const EQUATIONS = {
  sum: ["undo-a-sum", [{ a: 1, b: 3, c: 7 }, -4]],
  product: ["undo-a-product", [{ a: -3, b: 12, c: 0 }, -4]],
  twoSteps: ["two-steps", [{ a: 2, b: -11, c: -5 }, -3]],
};

async function addEquation(f, family, mutate = (d) => d) {
  const [name] = EQUATIONS[family];
  const skill = "algebra.linear-equations";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${name}`, version: 1, description: { nb: "Likninger.", en: "Equations." } }] });
  await f.definition(`signed-${name}`, mutate(await json(`content/exercises/algebra/signed-${name}.json`)));
}

test("accepts each kind of equation with negative numbers, generated and fixed", async (t) => {
  for (const family of Object.keys(EQUATIONS)) {
    for (const mutate of [(d) => d, fixedAs(...EQUATIONS[family][1])]) {
      const f = await fixture(t);
      await addEquation(f, family, mutate);
      expectPass(f.run());
    }
  }
});

test("rejects equations with negative numbers that are not such questions", async (t) => {
  const cases = [
    ["twoSteps", fixedAs({ a: 2, b: 11, c: 3 }, 4), /an equation ax \+ c = b with negative numbers needs .* but a is 2, c is 3, and b is 11/],
    ["twoSteps", fixedAs({ a: 2, b: -4, c: 1 }, -2), /but a is 2, c is 1, and b is -4/],
    ["sum", fixedAs({ a: 1, b: -4, c: 0 }, -4), /something to undo/],
    ["twoSteps", fixedAs({ a: 2, b: -11 }, -3), /needs c as an integer/],
    ["twoSteps", withParameters({ factor: { min: 1, max: 1 }, addend: { min: 0, max: 0 } }), /no factor within 1–1 and addend within 0–0 and unknown within -10–10 give an equation/],
    ["twoSteps", withParameters({ addend: { min: -21, max: 9 } }), /addend/],
    // PR 104 review: the two-step rung asks for two operations, and no other constraint is known.
    ["twoSteps", withParameters({ factor: { min: 1, max: 1 } }), /two operations to undo/],
    ["twoSteps", (d) => ({ ...d, generator: { ...d.generator, constraints: ["integer-solution"] } }), /integer-solution is not a constraint of signed-equation@1/],
    // PR 104 review: bounds far outside the domain are reported without trying every triple within them.
    ["twoSteps", withParameters({ factor: { min: 1, max: 1000000 }, addend: { min: 0, max: 1000000 }, unknown: { min: 1, max: 1000000 } }), /outside the generator's domain/],
  ];
  for (const [family, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addEquation(f, family, mutate);
    expectFailure(f.run(), pattern);
  }
});

// specs/024: the order of operations.
const ORDERS = {
  "plus-times": [{ a: 3, b: 4, c: 2 }, 11],
  "minus-times": [{ a: 20, b: 4, c: 3 }, 8],
  "brackets-times": [{ a: 3, b: 4, c: 2 }, 14],
};

async function addOrder(f, form, mutate = (d) => d) {
  const skill = "numbers.order-of-operations";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${form}`, version: 1, description: { nb: "Regnerekkefølge.", en: "Order of operations." } }] });
  await f.definition(form, mutate(await json(`content/exercises/numbers/${form}.json`)));
}

test("accepts each form of the order of operations, generated and fixed", async (t) => {
  for (const form of Object.keys(ORDERS)) {
    for (const mutate of [(d) => d, fixedAs(...ORDERS[form]), ...(form === "plus-times" ? [fixedAs({ a: 50, b: 10, c: 10 }, 150)] : []), ...(form === "brackets-times" ? [fixedAs({ a: 5, b: 5, c: 10 }, 100)] : [])]) {
      const f = await fixture(t);
      await addOrder(f, form, mutate);
      expectPass(f.run());
    }
  }
});

test("rejects questions on the order of operations that are not such questions", async (t) => {
  const cases = [
    ["minus-times", fixedAs({ a: 7, b: 4, c: 2 }, -1), /a question a − b · c needs .* and a of at least b · c, but a is 7, b is 4, and c is 2/],
    ["plus-times", fixedAs({ a: 3, b: 4, c: 1 }, 7), /but a is 3, b is 4, and c is 1/],
    ["brackets-times", fixedAs({ a: 3, b: 4 }, 14), /needs c as an integer/],
    ["minus-times", withParameters({ first: { min: 1, max: 3 } }), /no first within 1–3 .* give a − b · c/],
    ["plus-times", withParameters({ third: { min: 1, max: 10 } }), /third/],
    ["plus-times", withParameters({ first: { min: 1, max: 1000000 }, second: { min: 1, max: 1000000 }, third: { min: 2, max: 1000000 } }), /outside the generator's domain/],
    // PR 105 review: a pool the service covers, and products from the times tables.
    ["plus-times", withParameters({ first: { min: 1, max: 100 } }), /first/],
    ["brackets-times", fixedAs({ a: 9, b: 8, c: 7 }, 119), /and a \+ b of at most 10, but a is 9/],
  ];
  for (const [form, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addOrder(f, form, mutate);
    expectFailure(f.run(), pattern);
  }
});

// specs/025: common factors and multiples.
const COMMONS = {
  "common-factor": [{ a: 12, b: 18 }, 6],
  "common-multiple": [{ a: 4, b: 6 }, 12],
};

async function addCommon(f, file, mutate = (d) => d) {
  const skill = "numbers.factors-and-multiples";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Felles faktorer.", en: "Common factors." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each form of common factors and multiples, generated and fixed", async (t) => {
  const cases = [
    ["common-factor", (d) => d],
    ["common-factor-to-60", (d) => d],
    ["common-multiple", (d) => d],
    ["common-factor", fixedAs(...COMMONS["common-factor"])],
    ["common-multiple", fixedAs(...COMMONS["common-multiple"])],
    ["common-factor", fixedAs({ a: 30, b: 60 }, 30)], // the largest
    ["common-multiple", fixedAs({ a: 11, b: 12 }, 132)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addCommon(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on common factors and multiples that are not such questions", async (t) => {
  const cases = [
    ["common-factor", fixedAs({ a: 3, b: 4 }, 1), /the greatest common factor of a and b needs 2 ≤ a < b ≤ 60 and a common factor other than 1, but a is 3 and b is 4/],
    ["common-factor", fixedAs({ a: 18, b: 12 }, 6), /but a is 18 and b is 12/],
    ["common-multiple", fixedAs({ a: 4, b: 13 }, 52), /the least common multiple of a and b needs 2 ≤ a < b ≤ 12, but a is 4 and b is 13/],
    ["common-multiple", fixedAs({ a: 4 }, 12), /needs b as an integer/],
    ["common-factor", withParameters({ first: { min: 2, max: 3 }, second: { min: 2, max: 3 } }), /no first within 2–3 .* give the greatest common factor/],
    ["common-multiple", withParameters({ second: { min: 2, max: 13 } }), /second/],
    ["common-factor", withParameters({ first: { min: 2, max: 1000000 }, second: { min: 2, max: 1000000 } }), /outside the generator's domain/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addCommon(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

// specs/026: rounding.
async function addRounding(f, file, mutate = (d) => d) {
  const skill = "numbers.rounding";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Avrunding.", en: "Rounding." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of rounding, generated and fixed", async (t) => {
  const cases = [
    ["round-to-ten-small", (d) => d],
    ["round-to-ten", (d) => d],
    ["round-to-hundred", (d) => d],
    ["round-to-ten", fixedAs({ a: 347, b: 10 }, 350)],
    ["round-to-hundred", fixedAs({ a: 999, b: 100 }, 1000)], // the largest
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addRounding(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects rounding questions that are not such questions", async (t) => {
  const cases = [
    ["round-to-ten", fixedAs({ a: 340, b: 10 }, 340), /a rounding needs a place b of 10 or 100 and a number a from b \+ 1 to 999 that is no multiple of b, but a is 340 and b is 10/],
    ["round-to-hundred", fixedAs({ a: 47, b: 100 }, 0), /but a is 47 and b is 100/],
    ["round-to-ten", fixedAs({ a: 347, b: 5 }, 345), /but a is 347 and b is 5/],
    ["round-to-ten", fixedAs({ a: 347 }, 350), /needs b as an integer/],
    ["round-to-ten", withParameters({ number: { min: 1000, max: 1000 }, digits: { min: 1, max: 1 } }), /outside the generator's domain|no number within/],
    ["round-to-hundred", withParameters({ digits: { min: 1, max: 3 } }), /digits/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addRounding(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

// specs/027: place value.
async function addPlace(f, file, mutate = (d) => d) {
  const skill = "numbers.place-value";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Plassverdi.", en: "Place value." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of place value, generated and fixed", async (t) => {
  const cases = [
    ["place-two-digit", (d) => d],
    ["place-three-digit", (d) => d],
    ["place-four-digit", (d) => d],
    ["place-three-digit", fixedAs({ a: 347, b: 10, c: 4 }, 40)],
    ["place-four-digit", fixedAs({ a: 9876, b: 1000, c: 9 }, 9000)], // the largest
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addPlace(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects place value questions that are not such questions", async (t) => {
  const cases = [
    ["place-three-digit", fixedAs({ a: 307, b: 10, c: 0 }, 0), /a place value question needs a place b of 10, 100, or 1000, .* but a is 307, b is 10, and c is 0/],
    ["place-three-digit", fixedAs({ a: 344, b: 10, c: 4 }, 40), /but a is 344, b is 10, and c is 4/],
    ["place-three-digit", fixedAs({ a: 347, b: 10, c: 3 }, 30), /but a is 347, b is 10, and c is 3/],
    ["place-three-digit", fixedAs({ a: 347, b: 1000, c: 0 }, 0), /but a is 347, b is 1000/],
    ["place-three-digit", fixedAs({ a: 347, b: 10 }, 40), /needs c as an integer/], // the digit asked (PR 108 review)
    ["place-four-digit", withParameters({ number: { min: 1000, max: 9999 }, digits: { min: 1, max: 3 } }), /18225 place value questions, more than the 4500/],
    ["place-two-digit", withParameters({ number: { min: 11, max: 11 }, digits: { min: 1, max: 1 } }), /no number within 11–11 .* give a number with a digit other than 0/],
    ["place-four-digit", withParameters({ digits: { min: 1, max: 4 } }), /digits/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addPlace(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

// specs/028: units of length.
async function addLength(f, file, mutate = (d) => d) {
  const skill = "geometry.length-units";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Lengdeenheter.", en: "Units of length." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each family of units of length, generated and fixed", async (t) => {
  const cases = [
    ["length-to-smaller", (d) => d],
    ["length-to-larger", (d) => d],
    ["length-both-ways", (d) => d],
    ["length-to-smaller", fixedAs({ a: 3, b: 1000, c: 10 }, 300)],
    ["length-to-larger", fixedAs({ a: 400, b: 10, c: 1000 }, 4)],
    ["length-both-ways", fixedAs({ a: 1000, b: 1000000, c: 1000 }, 1000000)], // the largest
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addLength(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on units of length that are not such questions", async (t) => {
  const cases = [
    ["length-to-larger", fixedAs({ a: 450, b: 10, c: 1000 }, 4), /a question on units of length needs units b and c .* but a is 450, b is 10, and c is 1000/],
    ["length-to-smaller", fixedAs({ a: 3, b: 1000000, c: 10 }, 300000), /but a is 3, b is 1000000, and c is 10/],
    ["length-to-smaller", fixedAs({ a: 3, b: 1000, c: 5 }, 600), /but a is 3, b is 1000, and c is 5/],
    ["length-to-smaller", fixedAs({ a: 3, b: 1000 }, 300), /needs c as an integer/],
    ["length-to-smaller", fixedAs({ a: 1, b: 1000, c: 10 }, 100), /but a is 1, b is 1000, and c is 10/], // the fact the help states (PR 109 review)
    ["length-to-smaller", withParameters({ large: { min: 1, max: 1000000000 } }), /large/], // reported, not walked (PR 109 review)
    ["length-both-ways", withParameters({ amount: { min: 2, max: 1000 } }), /13986 questions on units of length, more than the 4500/],
    ["length-to-smaller", withParameters({ large: { min: 4, max: 5 } }), /no direction within .* give two units of length/],
    ["length-to-smaller", withParameters({ amount: { min: 1, max: 1001 } }), /amount/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addLength(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

// specs/029: units of time.
async function addTime(f, file, mutate = (d) => d) {
  const skill = "geometry.time-units";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Tidsenheter.", en: "Units of time." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each family of units of time, generated and fixed", async (t) => {
  const cases = [
    ["time-to-smaller", (d) => d],
    ["time-to-larger", (d) => d],
    ["time-both-ways", (d) => d],
    ["time-to-smaller", fixedAs({ a: 3, b: 3600, c: 60 }, 180)],
    ["time-to-larger", fixedAs({ a: 48, b: 3600, c: 86400 }, 2)],
    ["time-both-ways", fixedAs({ a: 100, b: 86400, c: 3600 }, 2400)], // the largest
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addTime(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on units of time that are not such questions", async (t) => {
  const cases = [
    ["time-to-larger", fixedAs({ a: 90, b: 60, c: 3600 }, 1), /a question on units of time needs units b and c .* but a is 90, b is 60, and c is 3600/],
    ["time-to-smaller", fixedAs({ a: 3, b: 3600, c: 1 }, 10800), /but a is 3, b is 3600, and c is 1/], // not next to each other
    ["time-to-smaller", fixedAs({ a: 1, b: 3600, c: 60 }, 60), /but a is 1, b is 3600, and c is 60/], // the fact the help states
    ["time-to-smaller", fixedAs({ a: 3, b: 3600 }, 180), /needs c as an integer/],
    ["time-to-smaller", withParameters({ large: { min: 4, max: 4 } }), /large/],
    ["time-to-smaller", withParameters({ amount: { min: 2, max: 101 } }), /amount/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addTime(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

// specs/030: units of volume.
async function addVolume(f, file, mutate = (d) => d) {
  const skill = "geometry.volume-units";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Volumenheter.", en: "Units of volume." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each family of units of volume, generated and fixed", async (t) => {
  const cases = [
    ["volume-to-smaller", (d) => d],
    ["volume-to-larger", (d) => d],
    ["volume-both-ways", (d) => d],
    ["volume-to-smaller", fixedAs({ a: 3, b: 1000, c: 100 }, 30)],
    ["volume-to-larger", fixedAs({ a: 5000, b: 1, c: 1000 }, 5)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addVolume(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on units of volume that are not such questions", async (t) => {
  const cases = [
    ["volume-to-larger", fixedAs({ a: 450, b: 10, c: 1000 }, 1), /a question on units of volume needs units b and c .* but a is 450, b is 10, and c is 1000/],
    ["volume-to-smaller", fixedAs({ a: 3, b: 1000000, c: 1000 }, 3000), /but a is 3, b is 1000000, and c is 1000/], // km is not a unit of volume
    ["volume-to-smaller", fixedAs({ a: 1, b: 1000, c: 100 }, 10), /but a is 1, b is 1000, and c is 100/], // the fact the ladder states
    ["volume-to-smaller", withParameters({ large: { min: 6, max: 6 } }), /large/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addVolume(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

// specs/031: units of mass.
async function addMass(f, file, mutate = (d) => d) {
  const skill = "geometry.mass-units";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Masseenheter.", en: "Units of mass." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each family of units of mass, generated and fixed", async (t) => {
  const cases = [
    ["mass-to-smaller", (d) => d],
    ["mass-to-larger", (d) => d],
    ["mass-both-ways", (d) => d],
    ["mass-to-smaller", fixedAs({ a: 3, b: 1000, c: 100 }, 30)],
    ["mass-both-ways", fixedAs({ a: 5, b: 1000000, c: 1000 }, 5000)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addMass(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on units of mass that are not such questions", async (t) => {
  const cases = [
    ["mass-to-larger", fixedAs({ a: 455, b: 100, c: 1000 }, 45), /a question on units of mass needs units b and c .* but a is 455, b is 100, and c is 1000/],
    ["mass-to-smaller", fixedAs({ a: 3, b: 1000, c: 10 }, 300), /but a is 3, b is 1000, and c is 10/], // no unit of 10 grams
    ["mass-to-smaller", fixedAs({ a: 3, b: 1000000, c: 100 }, 30000), /but a is 3, b is 1000000, and c is 100/], // 10 000 apart
    ["mass-to-smaller", withParameters({ large: { min: 1, max: 1 }, small: { min: 0, max: 0 } }), /large/], // only the unit of 10 grams
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addMass(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

// specs/032: angles.
async function addAngle(f, file, mutate = (d) => d) {
  const skill = "geometry.angles";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Vinkler.", en: "Angles." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each family of angles, generated and fixed", async (t) => {
  const cases = [
    ["angle-line", (d) => d],
    ["angle-triangle", (d) => d],
    ["angle-all", (d) => d],
    ["angle-line", fixedAs({ a: 130, b: 0, c: 0 }, 50)],
    ["angle-all", fixedAs({ a: 150, b: 120, c: 2 }, 90)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addAngle(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on angles that are not such questions", async (t) => {
  const cases = [
    ["angle-triangle", fixedAs({ a: 100, b: 75, c: 1 }, 5), /a question on angles needs .* but a is 100, b is 75, and c is 1/], // the third angle would be 5°
    ["angle-line", fixedAs({ a: 130, b: 20, c: 0 }, 30), /but a is 130, b is 20, and c is 0/], // a line gives one angle
    ["angle-triangle", fixedAs({ a: 60, b: 70, c: 3 }, 50), /but a is 60, b is 70, and c is 3/], // no such figure
    ["angle-line", withParameters({ second: { min: 10, max: 20 } }), /second/], // a line's second angle is 0
    ["angle-all", withParameters({ step: { min: 1, max: 1 } }), /more than the 4500 questions on angles/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addAngle(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addMean(f, file, mutate = (d) => d) {
  const skill = "statistics.mean";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Gjennomsnitt.", en: "The mean." } }] });
  await f.definition(file, mutate(await json(`content/exercises/statistics/${file}.json`)));
}

test("accepts each family of the mean, generated and fixed", async (t) => {
  const cases = [
    ["mean-small", (d) => d],
    ["mean-twenty", (d) => d],
    ["mean-large", (d) => d],
    ["mean-small", fixedAs({ a: 2, b: 3, c: 10 }, 5)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addMean(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the mean that are not such questions", async (t) => {
  const cases = [
    ["mean-small", fixedAs({ a: 4, b: 8, c: 7 }, 6), /a question on the mean needs .* but a is 4, b is 8, and c is 7/], // a mean of 19/3
    ["mean-small", fixedAs({ a: 5, b: 5, c: 5 }, 5), /but a is 5, b is 5, and c is 5/], // all the same
    ["mean-small", withParameters({ first: { min: 4, max: 4 }, second: { min: 4, max: 4 }, third: { min: 4, max: 4 } }), /no .* give three numbers/],
    ["mean-twenty", withParameters({ first: { min: 1, max: 100 } }), /more than the 4500 questions on the mean/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addMean(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addCuboid(f, file, mutate = (d) => d) {
  const skill = "geometry.cuboid-volume";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Volum.", en: "Volume." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each family of the volume of a box, generated and fixed", async (t) => {
  const cases = [
    ["cuboid-small", (d) => d],
    ["cuboid-medium", (d) => d],
    ["cuboid-large", (d) => d],
    ["cuboid-small", fixedAs({ a: 3, b: 2, c: 4 }, 24)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addCuboid(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the volume of a box that are not such questions", async (t) => {
  const cases = [
    ["cuboid-small", fixedAs({ a: 1, b: 1, c: 1 }, 1), /a question on a box's volume needs .* but a is 1, b is 1, and c is 1/], // a single cube
    ["cuboid-small", fixedAs({ a: 11, b: 2, c: 2 }, 44), /but a is 11, b is 2, and c is 2/],
    ["cuboid-small", withParameters({ length: { min: 1, max: 1 }, width: { min: 1, max: 1 }, height: { min: 1, max: 1 } }), /no .* give a box/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addCuboid(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addSurface(f, file, mutate = (d) => d) {
  const skill = "geometry.cuboid-surface-area";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Overflate.", en: "Surface area." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each family of the surface area of a box, generated and fixed", async (t) => {
  const cases = [
    ["surface-small", (d) => d],
    ["surface-medium", (d) => d],
    ["surface-large", (d) => d],
    ["surface-small", fixedAs({ a: 3, b: 2, c: 4 }, 52)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addSurface(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the surface area of a box that are not such questions", async (t) => {
  const cases = [
    ["surface-small", fixedAs({ a: 1, b: 1, c: 1 }, 6), /a question on a box's surface area needs .* but a is 1, b is 1, and c is 1/], // a single cube
    ["surface-small", fixedAs({ a: 2, b: 0, c: 2 }, 8), /but a is 2, b is 0, and c is 2/],
    ["surface-small", withParameters({ length: { min: 1, max: 1 }, width: { min: 1, max: 1 }, height: { min: 1, max: 1 } }), /no .* give a box/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addSurface(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addTriangle(f, file, mutate = (d) => d) {
  const skill = "geometry.triangle-area";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Trekant.", en: "Triangle." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each family of the area of a triangle, generated and fixed", async (t) => {
  const cases = [
    ["triangle-small", (d) => d],
    ["triangle-medium", (d) => d],
    ["triangle-large", (d) => d],
    ["triangle-small", fixedAs({ a: 6, b: 4 }, 12)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addTriangle(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the area of a triangle that are not such questions", async (t) => {
  const cases = [
    ["triangle-small", fixedAs({ a: 3, b: 3 }, 4), /a question on a triangle's area needs .* but a is 3 and b is 3/], // half a square centimetre
    ["triangle-small", fixedAs({ a: 13, b: 2 }, 13), /but a is 13 and b is 2/],
    ["triangle-small", withParameters({ base: { min: 3, max: 3 }, height: { min: 5, max: 5 } }), /no .* give a triangle/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addTriangle(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addParallelogram(f, file, mutate = (d) => d) {
  const skill = "geometry.parallelogram-area";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Parallellogram.", en: "Parallelogram." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each family of the area of a parallelogram, generated and fixed", async (t) => {
  const cases = [
    ["parallelogram-small", (d) => d],
    ["parallelogram-medium", (d) => d],
    ["parallelogram-large", (d) => d],
    ["parallelogram-small", fixedAs({ a: 6, b: 4 }, 24)],
    ["parallelogram-small", fixedAs({ a: 3, b: 3 }, 9)], // an odd area, which a triangle's question cannot have
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addParallelogram(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the area of a parallelogram that are not such questions", async (t) => {
  const cases = [
    ["parallelogram-small", fixedAs({ a: 1, b: 3 }, 3), /a question on a parallelogram's area needs .* but a is 1 and b is 3/],
    ["parallelogram-small", fixedAs({ a: 13, b: 2 }, 26), /but a is 13 and b is 2/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addParallelogram(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addTrapezoid(f, file, mutate = (d) => d) {
  const skill = "geometry.trapezoid-area";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Trapes.", en: "Trapezoid." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each family of the area of a trapezoid, generated and fixed", async (t) => {
  const cases = [
    ["trapezoid-small", (d) => d],
    ["trapezoid-medium", (d) => d],
    ["trapezoid-large", (d) => d],
    ["trapezoid-small", fixedAs({ a: 6, b: 2, c: 4 }, 16)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addTrapezoid(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the area of a trapezoid that are not such questions", async (t) => {
  const cases = [
    ["trapezoid-small", fixedAs({ a: 5, b: 2, c: 3 }, 10), /a question on a trapezoid's area needs .* but a is 5, b is 2, and c is 3/], // half a square centimetre
    ["trapezoid-small", fixedAs({ a: 4, b: 6, c: 2 }, 10), /but a is 4, b is 6, and c is 2/], // the top longer than the bottom
    ["trapezoid-small", fixedAs({ a: 4, b: 2, c: 2 }, 6), /but a is 4, b is 2, and c is 2/], // the area is the two sides added
    ["trapezoid-small", withParameters({ bottom: { min: 3, max: 3 }, top: { min: 1, max: 2 }, height: { min: 2, max: 2 } }), /no .* give a trapezoid/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addTrapezoid(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addSubstitution(f, file, mutate = (d) => d) {
  const skill = "algebra.substitution";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Sett inn.", en: "Substitute." } }] });
  await f.definition(file, mutate(await json(`content/exercises/algebra/${file}.json`)));
}

test("accepts each family of putting a number in an expression, generated and fixed", async (t) => {
  const cases = [
    ["substitute-small", (d) => d],
    ["substitute-medium", (d) => d],
    ["substitute-large", (d) => d],
    ["substitute-small", fixedAs({ a: 3, b: 2, c: 4 }, 14)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addSubstitution(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on putting a number in an expression that are not such questions", async (t) => {
  const cases = [
    ["substitute-small", fixedAs({ a: 1, b: 2, c: 4 }, 6), /a question on putting a number in an expression needs .* but a is 1, b is 2, and c is 4/],
    ["substitute-small", fixedAs({ a: 3, b: 0, c: 4 }, 12), /but a is 3, b is 0, and c is 4/],
    ["substitute-small", fixedAs({ a: 3, b: 2, c: 11 }, 35), /but a is 3, b is 2, and c is 11/],
    ["substitute-small", withParameters({ coefficient: { min: 11, max: 12 }, constant: { min: 1, max: 2 }, value: { min: 2, max: 2 } }), /no .* give an expression/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addSubstitution(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addRate(f, file, mutate = (d) => d) {
  const skill = "numbers.unit-rate";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Billetter.", en: "Tickets." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of going through one, generated and fixed", async (t) => {
  const cases = [
    ["rate-small", (d) => d],
    ["rate-medium", (d) => d],
    ["rate-large", (d) => d],
    ["rate-small", fixedAs({ a: 3, b: 12, c: 5 }, 20)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addRate(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on going through one that are not such questions", async (t) => {
  const cases = [
    ["rate-small", fixedAs({ a: 3, b: 13, c: 5 }, 20), /a question on going through one needs .* but a is 3, b is 13, and c is 5/], // no whole price of one
    ["rate-small", fixedAs({ a: 3, b: 12, c: 3 }, 12), /but a is 3, b is 12, and c is 3/], // the price given
    ["rate-small", withParameters({ count: { min: 2, max: 2 }, price: { min: 1, max: 5 }, asked: { min: 2, max: 2 } }), /no .* give a number from 2 to 10/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addRate(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addRatio(f, file, mutate = (d) => d) {
  const skill = "numbers.ratio";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Forhold.", en: "Ratio." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of sharing in a ratio, generated and fixed", async (t) => {
  const cases = [
    ["ratio-small", (d) => d],
    ["ratio-medium", (d) => d],
    ["ratio-large", (d) => d],
    ["ratio-small", fixedAs({ a: 2, b: 3, c: 30 }, 12)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addRatio(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on sharing in a ratio that are not such questions", async (t) => {
  const cases = [
    ["ratio-small", fixedAs({ a: 2, b: 4, c: 30 }, 10), /a question on sharing in a ratio needs .* but a is 2, b is 4, and c is 30/], // not in its simplest form
    ["ratio-small", fixedAs({ a: 2, b: 3, c: 31 }, 12), /but a is 2, b is 3, and c is 31/], // no whole part
    ["ratio-small", withParameters({ first: { min: 2, max: 2 }, second: { min: 2, max: 2 }, part: { min: 1, max: 5 } }), /no .* give a ratio of two different numbers/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addRatio(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addDiscount(f, file, mutate = (d) => d) {
  const skill = "numbers.discount";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Salg.", en: "Sale." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a price cut by a percent, generated and fixed", async (t) => {
  const cases = [
    ["discount-small", (d) => d],
    ["discount-medium", (d) => d],
    ["discount-large", (d) => d],
    ["discount-small", fixedAs({ a: 120, b: 10 }, 108)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addDiscount(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on a price cut by a percent that are not such questions", async (t) => {
  const cases = [
    ["discount-small", fixedAs({ a: 120, b: 15 }, 102), /a question on a price cut by a percent needs .* but a is 120 and b is 15/], // not a percent it asks
    ["discount-small", fixedAs({ a: 30, b: 25 }, 22), /but a is 30 and b is 25/], // 7.50 kr
    ["discount-small", fixedAs({ a: 100, b: 50 }, 50), /but a is 100 and b is 50/], // the new price is the percent
    ["discount-small", fixedAs({ a: 200, b: 50 }, 100), /but a is 200 and b is 50/], // the new price is 100
    ["discount-small", withParameters({ price: { min: 11, max: 19 }, percent: { min: 10, max: 50 } }), /no .* give a price in tens of kroner/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addDiscount(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addPerimeterSide(f, file, mutate = (d) => d) {
  const skill = "geometry.perimeter-side";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Rektangler.", en: "Rectangles." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each family of a side from the perimeter, generated and fixed", async (t) => {
  const cases = [
    ["perimeter-side-small", (d) => d],
    ["perimeter-side-medium", (d) => d],
    ["perimeter-side-large", (d) => d],
    ["perimeter-side-small", fixedAs({ a: 18, b: 4 }, 5)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addPerimeterSide(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on a side from the perimeter that are not such questions", async (t) => {
  const cases = [
    ["perimeter-side-small", fixedAs({ a: 24, b: 6 }, 6), /a question on a side from the perimeter needs .* but a is 24 and b is 6/], // a square
    ["perimeter-side-small", fixedAs({ a: 19, b: 4 }, 5), /but a is 19 and b is 4/], // an odd perimeter
    ["perimeter-side-small", withParameters({ side: { min: 3, max: 3 }, other: { min: 3, max: 3 } }), /no .* give a rectangle with two different sides/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addPerimeterSide(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addAreaSide(f, file, mutate = (d) => d) {
  const skill = "geometry.area-side";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Rektangler.", en: "Rectangles." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each family of a side from the area, generated and fixed", async (t) => {
  const cases = [
    ["area-side-small", (d) => d],
    ["area-side-medium", (d) => d],
    ["area-side-large", (d) => d],
    ["area-side-small", fixedAs({ a: 15, b: 3 }, 5)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addAreaSide(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on a side from the area that are not such questions", async (t) => {
  const cases = [
    ["area-side-small", fixedAs({ a: 36, b: 6 }, 6), /a question on a side from the area needs .* but a is 36 and b is 6/], // a square
    ["area-side-small", fixedAs({ a: 25, b: 6 }, 4), /but a is 25 and b is 6/], // not a whole side
    ["area-side-small", withParameters({ side: { min: 4, max: 4 }, other: { min: 4, max: 4 } }), /no .* give a rectangle with two different sides/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addAreaSide(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addBoxHeight(f, file, mutate = (d) => d) {
  const skill = "geometry.box-height";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Bokser.", en: "Boxes." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each family of a box's height, generated and fixed", async (t) => {
  const cases = [
    ["box-height-small", (d) => d],
    ["box-height-medium", (d) => d],
    ["box-height-large", (d) => d],
    ["box-height-small", fixedAs({ a: 60, b: 5, c: 3 }, 4)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addBoxHeight(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on a box's height that would show the answer early or have none", async (t) => {
  const cases = [
    ["box-height-small", fixedAs({ a: 45, b: 5, c: 3 }, 3), /a question on a box's height needs .* but a is 45, b is 5, and c is 3/], // the height is the width
    ["box-height-small", fixedAs({ a: 61, b: 5, c: 3 }, 4), /but a is 61, b is 5, and c is 3/], // not a whole height
    ["box-height-small", withParameters({ length: { min: 2, max: 2 }, width: { min: 2, max: 2 }, height: { min: 4, max: 4 } }), /no .* give a box with a height from 2 to 10 cm/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addBoxHeight(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addMeanMissing(f, file, mutate = (d) => d) {
  const skill = "statistics.mean-missing";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Tre tall.", en: "Three numbers." } }] });
  await f.definition(file, mutate(await json(`content/exercises/statistics/${file}.json`)));
}

test("accepts each family of the missing number from the mean, generated and fixed", async (t) => {
  const cases = [
    ["mean-missing-small", (d) => d],
    ["mean-missing-medium", (d) => d],
    ["mean-missing-large", (d) => d],
    ["mean-missing-small", fixedAs({ a: 6, b: 3, c: 5 }, 10)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addMeanMissing(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the missing number from the mean that would show the answer early, have none, or are too many", async (t) => {
  const cases = [
    ["mean-missing-small", fixedAs({ a: 6, b: 4, c: 5 }, 9), /a question on the missing number from the mean needs .* but a is 6, b is 4, and c is 5/], // the third is the sum of the two
    ["mean-missing-small", fixedAs({ a: 3, b: 5, c: 6 }, -2), /but a is 3, b is 5, and c is 6/], // no third above 0
    ["mean-missing-small", withParameters({ step: { min: 1, max: 1 }, first: { min: 4, max: 4 }, second: { min: 5, max: 5 }, missing: { min: 9, max: 9 } }), /no .* give two numbers and a third/],
    ["mean-missing-small", withParameters({ step: { min: 1, max: 1 }, first: { min: 1, max: 100 }, second: { min: 1, max: 100 }, missing: { min: 1, max: 100 } }), /more than the 4500 questions on the missing number from the mean/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addMeanMissing(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addMarkup(f, file, mutate = (d) => d) {
  const skill = "numbers.markup";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Dyrere.", en: "Dearer." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a price raised by a percent, generated and fixed", async (t) => {
  const cases = [
    ["markup-small", (d) => d],
    ["markup-medium", (d) => d],
    ["markup-large", (d) => d],
    ["markup-small", fixedAs({ a: 120, b: 10 }, 132)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addMarkup(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on a price raised by a percent that are not such questions", async (t) => {
  const cases = [
    ["markup-small", fixedAs({ a: 120, b: 15 }, 138), /a question on a price raised by a percent needs .* but a is 120 and b is 15/], // not a percent it asks
    ["markup-small", fixedAs({ a: 30, b: 25 }, 37), /but a is 30 and b is 25/], // 7.50 kr
    ["markup-small", fixedAs({ a: 20, b: 25 }, 25), /but a is 20 and b is 25/], // the new price is the percent
    ["markup-small", fixedAs({ a: 80, b: 25 }, 100), /but a is 80 and b is 25/], // the new price is 100 (PR 125 review)
    ["markup-small", withParameters({ price: { min: 11, max: 19 }, percent: { min: 10, max: 50 } }), /no .* give a price in tens of kroner/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addMarkup(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addDistance(f, file, mutate = (d) => d) {
  const skill = "numbers.speed-distance";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Lenger.", en: "Further." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of the distance from a speed and a time, generated and fixed", async (t) => {
  const cases = [
    ["distance-small", (d) => d],
    ["distance-medium", (d) => d],
    ["distance-large", (d) => d],
    ["distance-small", fixedAs({ a: 60, b: 3 }, 180)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addDistance(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the distance from a speed and a time that are not such questions", async (t) => {
  const cases = [
    ["distance-small", fixedAs({ a: 62, b: 3 }, 186), /a question on the distance from a speed and a time needs .* but a is 62 and b is 3/], // not fives of km/h
    ["distance-small", fixedAs({ a: 60, b: 1 }, 60), /but a is 60 and b is 1/], // one hour: the answer is the speed
    ["distance-small", fixedAs({ a: 15, b: 3 }, 45), /but a is 15 and b is 3/], // slower than 20 km/h
    ["distance-small", fixedAs({ a: 60, b: 7 }, 420), /but a is 60 and b is 7/], // more than 6 hours
    ["distance-small", withParameters({ speed: { min: 21, max: 24 }, hours: { min: 2, max: 4 } }), /no .* give a speed in fives of km\/h/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addDistance(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addSlope(f, file, mutate = (d) => d) {
  const skill = "functions.slope";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Brattere.", en: "Steeper." } }] });
  await f.definition(file, mutate(await json(`content/exercises/functions/${file}.json`)));
}

test("accepts each family of the slope of a line through two points, generated and fixed", async (t) => {
  const cases = [
    ["slope-small", (d) => d],
    ["slope-medium", (d) => d],
    ["slope-large", (d) => d],
    ["slope-small", fixedAs({ a: 1, b: 3, c: 4, d: 9 }, 2)],
    ["slope-large", fixedAs({ a: 2, b: 9, c: 5, d: 3 }, -2)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addSlope(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the slope of a line through two points that are not such questions", async (t) => {
  const cases = [
    ["slope-small", fixedAs({ a: 1, b: 3, c: 4, d: 8 }, 2), /a question on the slope of a line through two points needs .* but the points are \(1, 3\) and \(4, 8\)/], // not a whole slope
    ["slope-small", fixedAs({ a: 1, b: 3, c: 2, d: 5 }, 2), /but the points are \(1, 3\) and \(2, 5\)/], // one step right: the rise is the slope
    ["slope-small", fixedAs({ a: 1, b: 2, c: 4, d: 8 }, 2), /but the points are \(1, 2\) and \(4, 8\)/], // the slope is a coordinate
    ["slope-small", fixedAs({ a: 1, b: 3, c: 4, d: 3 }, 0), /but the points are \(1, 3\) and \(4, 3\)/], // a flat line
    ["slope-small", fixedAs({ a: 1, b: 3, c: 4, d: 12 }, 3), /but the points are \(1, 3\) and \(4, 12\)/], // off the grid
    ["slope-small", withParameters({ x: { min: 0, max: 10 }, y: { min: 0, max: 10 }, run: { min: 2, max: 2 }, slope: { min: 6, max: 9 } }), /no .* give two points on the grid/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addSlope(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addIntercept(f, file, mutate = (d) => d) {
  const skill = "functions.intercept";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Linjer.", en: "Lines." } }] });
  await f.definition(file, mutate(await json(`content/exercises/functions/${file}.json`)));
}

test("accepts each family of where a line crosses the y axis, generated and fixed", async (t) => {
  const cases = [
    ["intercept-small", (d) => d],
    ["intercept-medium", (d) => d],
    ["intercept-large", (d) => d],
    ["intercept-small", fixedAs({ a: 2, b: 6, c: 5, d: 9 }, 4)],
    ["intercept-large", fixedAs({ a: 1, b: 7, c: 3, d: 3 }, 9)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addIntercept(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on where a line crosses the y axis that are not such questions", async (t) => {
  const cases = [
    ["intercept-small", fixedAs({ a: 2, b: 6, c: 5, d: 8 }, 4), /a question on where a line crosses the y axis needs .* but the points are \(2, 6\) and \(5, 8\)/], // not a whole slope
    ["intercept-small", fixedAs({ a: 0, b: 3, c: 2, d: 5 }, 3), /but the points are \(0, 3\) and \(2, 5\)/], // the first point on the y axis
    ["intercept-small", fixedAs({ a: 1, b: 3, c: 3, d: 5 }, 2), /but the points are \(1, 3\) and \(3, 5\)/], // the intercept is the run
    ["intercept-small", fixedAs({ a: 2, b: 2, c: 4, d: 6 }, -2), /but the points are \(2, 2\) and \(4, 6\)/], // below the grid
    ["intercept-small", fixedAs({ a: 1, b: 9, c: 3, d: 5 }, 11), /but the points are \(1, 9\) and \(3, 5\)/], // above it
    ["intercept-small", withParameters({ x: { min: 1, max: 10 }, run: { min: 2, max: 5 }, slope: { min: 3, max: 5 }, intercept: { min: 1, max: 10 } }), /no .* give two points on the grid/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addIntercept(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addDataRange(f, file, mutate = (d) => d) {
  const skill = "statistics.range";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Større tall.", en: "Larger numbers." } }] });
  await f.definition(file, mutate(await json(`content/exercises/statistics/${file}.json`)));
}

test("accepts each family of the range, generated and fixed", async (t) => {
  const cases = [
    ["range-small", (d) => d],
    ["range-medium", (d) => d],
    ["range-large", (d) => d],
    ["range-small", fixedAs({ a: 5, b: 2, c: 4, d: 9 }, 7)],
    ["range-large", fixedAs({ a: 2, b: 0, c: 8, d: -4 }, 12)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addDataRange(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the range that are not such questions", async (t) => {
  const cases = [
    ["range-small", fixedAs({ a: 7, b: 2, c: 9, d: 4 }, 7), /a question on the range needs .* but they are 7, 2, 9, and 4/], // the range is one of them
    ["range-small", fixedAs({ a: 3, b: 3, c: 5, d: 10 }, 7), /but they are 3, 3, 5, and 10/], // two the same
    ["range-small", fixedAs({ a: -21, b: 2, c: 6, d: -2 }, 27), /but they are -21, 2, 6, and -2/], // below -20
    ["range-small", withParameters({ step: { min: 1, max: 1 }, first: { min: 1, max: 30 }, second: { min: 1, max: 30 }, third: { min: 1, max: 30 }, fourth: { min: 1, max: 30 } }), /more than the 4500 questions on the range/],
    ["range-small", withParameters({ step: { min: 1, max: 1 }, first: { min: 1, max: 3 }, second: { min: 1, max: 3 }, third: { min: 1, max: 3 }, fourth: { min: 1, max: 3 } }), /no .* give four different numbers/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addDataRange(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addNumberSequence(f, file, mutate = (d) => d) {
  const skill = "functions.number-sequences";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Tallfølger.", en: "Sequences." } }] });
  await f.definition(file, mutate(await json(`content/exercises/functions/${file}.json`)));
}

test("accepts each family of a term of a sequence, generated and fixed", async (t) => {
  const cases = [
    ["sequence-small", (d) => d],
    ["sequence-medium", (d) => d],
    ["sequence-large", (d) => d],
    ["sequence-small", fixedAs({ a: 4, b: 7, c: 10, d: 8 }, 25)],
    ["sequence-large", fixedAs({ a: 70, b: 66, c: 62, d: 9 }, 38)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addNumberSequence(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on a sequence that are not such questions", async (t) => {
  const cases = [
    ["sequence-small", fixedAs({ a: 4, b: 7, c: 11, d: 8 }, 25), /a question on a sequence needs .* but they are 4, 7, 11, and 8/], // changes by 3 and then 4
    ["sequence-small", fixedAs({ a: 4, b: 7, c: 10, d: 4 }, 13), /but they are 4, 7, 10, and 4/], // the next term
    ["sequence-small", fixedAs({ a: 3, b: 6, c: 9, d: 8 }, 24), /but they are 3, 6, 9, and 8/], // right without the first term
    ["sequence-large", fixedAs({ a: 45, b: 41, c: 37, d: 10 }, 9), /but they are 45, 41, 37, and 10/], // the answer is the number of steps
    ["sequence-large", withParameters({ first: { min: 20, max: 20 }, change: { min: -6, max: -5 }, position: { min: 8, max: 9 } }), /no .* give a sequence that changes by 2 to 10 each time/],
    ["sequence-small", withParameters({ first: { min: 1, max: 200 }, change: { min: -10, max: 10 }, position: { min: 5, max: 20 } }), /give more than the 4500 questions on a sequence/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addNumberSequence(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addMedian(f, file, mutate = (d) => d) {
  const skill = "statistics.median";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Større tall.", en: "Larger numbers." } }] });
  await f.definition(file, mutate(await json(`content/exercises/statistics/${file}.json`)));
}

test("accepts each family of the median, generated and fixed", async (t) => {
  const cases = [
    ["median-small", (d) => d],
    ["median-medium", (d) => d],
    ["median-large", (d) => d],
    ["median-small", fixedAs({ a: 4, b: 8, c: 2, d: 9 }, 6)],
    ["median-large", fixedAs({ a: 8, b: -8, c: -6, d: 2 }, -2)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addMedian(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the median that are not such questions", async (t) => {
  const cases = [
    ["median-small", fixedAs({ a: 1, b: 2, c: 5, d: 10 }, 3), /a question on the median needs .* but they are 1, 2, 5, and 10/], // the median 3.5 is not whole
    ["median-small", fixedAs({ a: 3, b: 3, c: 5, d: 10 }, 4), /but they are 3, 3, 5, and 10/], // two the same
    ["median-small", fixedAs({ a: 1, b: 3, c: 5, d: 7 }, 4), /but they are 1, 3, 5, and 7/], // the median is the mean
    ["median-large", fixedAs({ a: -4, b: -2, c: 2, d: 6 }, 0), /but they are -4, -2, 2, and 6/], // the median 0
    ["median-small", fixedAs({ a: -22, b: 2, c: 6, d: -2 }, 0), /but they are -22, 2, 6, and -2/], // below -20
    ["median-small", withParameters({ step: { min: 1, max: 1 }, first: { min: 1, max: 30 }, second: { min: 1, max: 30 }, third: { min: 1, max: 30 }, fourth: { min: 1, max: 30 } }), /more than the 4500 questions on the median/],
    ["median-small", withParameters({ step: { min: 1, max: 1 }, first: { min: 1, max: 3 }, second: { min: 1, max: 3 }, third: { min: 1, max: 3 }, fourth: { min: 1, max: 3 } }), /no .* give four different numbers/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addMedian(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addFindPercent(f, file, mutate = (d) => d) {
  const skill = "numbers.find-the-percent";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Prosenten.", en: "The percentage." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of finding the percent, generated and fixed", async (t) => {
  const cases = [
    ["find-percent-small", (d) => d],
    ["find-percent-medium", (d) => d],
    ["find-percent-large", (d) => d],
    ["find-percent-small", fixedAs({ a: 9, b: 12 }, 75)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addFindPercent(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on finding the percent that would show the answer early or are not such questions", async (t) => {
  const cases = [
    ["find-percent-small", fixedAs({ a: 1, b: 3 }, 33), /a question on finding the percent needs .* but a is 1 and b is 3/], // not a whole percent
    ["find-percent-small", fixedAs({ a: 1, b: 10 }, 10), /but a is 1 and b is 10/], // the percent is the number of parts
    ["find-percent-small", fixedAs({ a: 4, b: 20 }, 20), /but a is 4 and b is 20/], // the percent is the number of pupils
    ["find-percent-medium", fixedAs({ a: 25, b: 100 }, 25), /but a is 25 and b is 100/], // the percent is the part
    ["find-percent-small", withParameters({ whole: { min: 3, max: 3 }, part: { min: 1, max: 2 } }), /no .* give a part that is a whole percent of the whole/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addFindPercent(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addProbability(f, file, mutate = (d) => d) {
  const skill = "statistics.probability";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Sannsynlighet.", en: "Probability." } }] });
  await f.definition(file, mutate(await json(`content/exercises/statistics/${file}.json`)));
}

test("accepts each family of the probability of a draw, generated and fixed", async (t) => {
  const cases = [
    ["probability-small", (d) => d],
    ["probability-medium", (d) => d],
    ["probability-large", (d) => d],
    ["probability-small", fixedAs({ a: 4, b: 2 }, "4/6")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addProbability(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the probability of a draw whose bag the help cannot draw", async (t) => {
  const cases = [
    ["probability-small", fixedAs({ a: 1, b: 5 }, "1/6"), /a question on the probability of a draw needs .* but a is 1 and b is 5/],
    ["probability-small", fixedAs({ a: 5, b: 1 }, "5/6"), /but a is 5 and b is 1/],
    ["probability-large", fixedAs({ a: 11, b: 10 }, "11/21"), /but a is 11 and b is 10/],
    ["probability-large", withParameters({ total: { min: 4, max: 4 }, red: { min: 3, max: 3 } }), /no .* give a bag with at least 2 red and 2 blue balls/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addProbability(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addDecimalDifference(f, file, mutate = (d) => d) {
  const skill = "numbers.subtracting-decimals";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Trekke fra desimaltall.", en: "Subtracting decimals." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a decimal taken from a decimal, generated and fixed", async (t) => {
  const cases = [
    ["decimal-difference-small", (d) => d],
    ["decimal-difference-medium", (d) => d],
    ["decimal-difference-large", (d) => d],
    ["decimal-difference-small", fixedAs({ a: 50, b: 23 }, "0.27")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addDecimalDifference(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a decimal taken from a decimal that the help cannot write or the question answers", async (t) => {
  const cases = [
    ["decimal-difference-small", fixedAs({ a: 50, b: 25 }, "0.25"), /with a greater than b and not twice as great, but they are 50 and 25/],
    ["decimal-difference-small", fixedAs({ a: 23, b: 50 }, "0.27"), /but they are 23 and 50/],
    ["decimal-difference-small", fixedAs({ a: 200, b: 25 }, "1.75"), /but they are 200 and 25/],
    ["decimal-difference-small", fixedAs({ a: 50 }, "0.27"), /subtracting decimals .*b/],
    ["decimal-difference-small", withParameters({ first: { min: 10, max: 10 } }), /no .* give two decimals in hundredths/],
    ["decimal-difference-large", withParameters({ first: { min: 201, max: 998 } }), /more than the 4500 questions on subtracting decimals/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addDecimalDifference(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addDecimalProduct(f, file, mutate = (d) => d) {
  const skill = "numbers.multiplying-decimals";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Gange desimaltall.", en: "Multiplying decimals." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a decimal times a number, generated and fixed", async (t) => {
  const cases = [
    ["decimal-product-small", (d) => d],
    ["decimal-product-medium", (d) => d],
    ["decimal-product-large", (d) => d],
    ["decimal-product-small", fixedAs({ a: 40, b: 300 }, "1.2")],
    ["decimal-product-medium", fixedAs({ a: 30, b: 40 }, "0.12")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addDecimalProduct(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a decimal times a number that the help cannot draw or adding would answer", async (t) => {
  const cases = [
    ["decimal-product-small", fixedAs({ a: 150, b: 300 }, "4.5"), /a product that is not also their sum, but they are 150 and 300/],
    ["decimal-product-small", fixedAs({ a: 300, b: 40 }, "1.2"), /but they are 300 and 40/],
    ["decimal-product-medium", fixedAs({ a: 25, b: 40 }, "0.1"), /but they are 25 and 40/],
    ["decimal-product-medium", fixedAs({ a: 40, b: 100 }, "0.4"), /but they are 40 and 100/],
    ["decimal-product-small", fixedAs({ a: 40 }, "1.2"), /multiplying decimals .*b/],
    ["decimal-product-small", withParameters({ second: { min: 210, max: 290 } }), /no .* give two numbers for multiplying decimals in hundredths/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addDecimalProduct(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addDecimalShift(f, file, mutate = (d) => d) {
  const skill = "numbers.decimals-times-ten";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Gange med 10.", en: "Multiplying by 10." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a decimal times 10 or 100, generated and fixed", async (t) => {
  const cases = [
    ["decimal-shift-small", (d) => d],
    ["decimal-shift-medium", (d) => d],
    ["decimal-shift-large", (d) => d],
    ["decimal-shift-fill", (d) => d],
    ["decimal-shift-small", fixedAs({ a: 350, b: 1000 }, "35")],
    ["decimal-shift-large", fixedAs({ a: 7, b: 10000 }, "7")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addDecimalShift(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a decimal times anything but 10 or 100, and a whole number times them", async (t) => {
  const cases = [
    ["decimal-shift-small", fixedAs({ a: 300, b: 1000 }, "30"), /not a whole number, .* but a is 300 and b is 1000/],
    ["decimal-shift-small", fixedAs({ a: 350, b: 10 }, "0.35"), /but a is 350 and b is 10/],
    ["decimal-shift-small", fixedAs({ a: 1001, b: 1000 }, "100.1"), /but a is 1001 and b is 1000/],
    ["decimal-shift-small", fixedAs({ a: 350 }, "35"), /a decimal times 10 or 100 .*b/],
    ["decimal-shift-small", withParameters({ first: { min: 100, max: 100 } }), /no .* give a decimal to multiply by 10 or 100/],
    ["decimal-shift-small", withParameters({ first: { min: 11, max: 19 } }), /no .* give a decimal to multiply by 10 or 100/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addDecimalShift(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addPlaceQuotient(f, file, mutate = (d) => d) {
  const skill = "numbers.dividing-by-ten";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Dele på 10.", en: "Dividing by 10." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a number divided by 10 or 100, generated and fixed", async (t) => {
  const cases = [
    ["place-quotient-small", (d) => d],
    ["place-quotient-medium", (d) => d],
    ["place-quotient-large", (d) => d],
    ["place-quotient-fill", (d) => d],
    ["place-quotient-small", fixedAs({ a: 3500, b: 1000 }, "3.5")],
    ["place-quotient-medium", fixedAs({ a: 10, b: 1000 }, "0.01")],
    ["place-quotient-large", fixedAs({ a: 99900, b: 10000 }, "9.99")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addPlaceQuotient(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a number divided by anything but 10 or 100, and one whose digits do not all show", async (t) => {
  const cases = [
    ["place-quotient-small", fixedAs({ a: 3000, b: 1000 }, "3"), /last digit is not a zero, .* here a is 3000 and b is 1000/],
    ["place-quotient-medium", fixedAs({ a: 2460, b: 10000 }, "0.246"), /here a is 2460 and b is 10000/],
    ["place-quotient-medium", fixedAs({ a: 10050, b: 1000 }, "10.05"), /here a is 10050 and b is 1000/],
    ["place-quotient-medium", fixedAs({ a: 245, b: 1000 }, "0.245"), /here a is 245 and b is 1000/],
    ["place-quotient-small", fixedAs({ a: 3500, b: 100 }, "35"), /here a is 3500 and b is 100/],
    ["place-quotient-small", fixedAs({ a: 3500 }, "3.5"), /dividing by 10 or 100 .*b/],
    ["place-quotient-small", withParameters({ first: { min: 1000, max: 1000 } }), /no .* give a number to divide by 10 or 100/],
    ["place-quotient-medium", withParameters({ zeros: { min: 2, max: 2 } }), /no .* give a number to divide by 10 or 100/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addPlaceQuotient(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addDecimalRound(f, file, mutate = (d) => d) {
  const skill = "numbers.rounding-decimals";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Runde av.", en: "Rounding." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a decimal to round, generated and fixed", async (t) => {
  const cases = [
    ["decimal-round-small", (d) => d],
    ["decimal-round-medium", (d) => d],
    ["decimal-round-large", (d) => d],
    ["decimal-round-small", fixedAs({ a: 470, b: 100 }, "5")],
    ["decimal-round-medium", fixedAs({ a: 347, b: 10 }, "3.5")],
    ["decimal-round-large", fixedAs({ a: 648, b: 100 }, "6")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addDecimalRound(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a decimal with nothing to round away, too many digits, or another place", async (t) => {
  const cases = [
    ["decimal-round-small", fixedAs({ a: 400, b: 100 }, "4"), /a decimal to round away; here a is 400 and b is 100/],
    ["decimal-round-medium", fixedAs({ a: 340, b: 10 }, "3.4"), /here a is 340 and b is 10/],
    ["decimal-round-medium", fixedAs({ a: 1247, b: 10 }, "12.5"), /here a is 1247 and b is 10/],
    ["decimal-round-large", fixedAs({ a: 73, b: 100 }, "1"), /here a is 73 and b is 100/],
    ["decimal-round-small", fixedAs({ a: 470, b: 1000 }, "0"), /here a is 470 and b is 1000/],
    ["decimal-round-small", fixedAs({ a: 470 }, "5"), /rounding a decimal .*b/],
    ["decimal-round-small", withParameters({ number: { min: 400, max: 400 } }), /no .* give a decimal to round/],
    ["decimal-round-medium", withParameters({ places: { min: 1, max: 1 } }), /no .* give a decimal to round/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addDecimalRound(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

/** The content of one topic: its skill, and one of its families, changed by `mutate` (specs/077). */
async function addTopic(f, skill, file, mutate = (d) => d) {
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Oppgave.", en: "Question." } }] });
  await f.definition(file, mutate(await json(`content/exercises/${skill.split(".")[0]}/${file}.json`)));
}
const onlyParameters = (parameters) => (d) => ({ ...d, generator: { ...d.generator, parameters: { ...d.generator.parameters, ...parameters } } });

/** Every case [family, change, the complaint], or without a complaint when it is accepted. */
async function checkTopic(t, skill, cases) {
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addTopic(f, skill, file, mutate);
    if (pattern) expectFailure(f.run(), pattern);
    else expectPass(f.run());
  }
}

test("accepts each family of a circle's area, and no other circle", (t) =>
  checkTopic(t, "geometry.circle-area", [
    ["circle-area-small", (d) => d],
    ["circle-area-medium", (d) => d],
    ["circle-area-large", (d) => d],
    ["circle-area-small", fixedAs({ a: 3, b: 2 }, "28.26")],
    ["circle-area-large", fixedAs({ a: 8, b: 1 }, "50.24")],
    ["circle-area-small", fixedAs({ a: 7, b: 1 }, "38.46"), /a question on the area of a circle needs .*; here a is 7 and b is 1/],
    ["circle-area-small", fixedAs({ a: 10, b: 2 }, "314"), /here a is 10 and b is 2/],
    ["circle-area-small", fixedAs({ a: 5 }, "78.5"), /the area of a circle needs b/],
    ["circle-area-small", onlyParameters({ length: { min: 10, max: 10 } }), /no length within .* give the area of a circle/],
  ]));

test("accepts each family of a circle's diameter from its circumference, and no other circumference", (t) =>
  checkTopic(t, "geometry.circle-diameter", [
    ["circle-diameter-small", (d) => d],
    ["circle-diameter-medium", (d) => d],
    ["circle-diameter-large", (d) => d],
    ["circle-diameter-small", fixedAs({ a: 3140, b: 1 }, "10")],
    ["circle-diameter-large", fixedAs({ a: 2512, b: 2 }, "4")],
    ["circle-diameter-small", fixedAs({ a: 3000, b: 1 }, "9.55"), /a question on a circle's diameter or radius needs .*; here a is 3000 and b is 1/],
    ["circle-diameter-large", fixedAs({ a: 2198, b: 2 }, "3.5"), /here a is 2198 and b is 2/],
    ["circle-diameter-large", onlyParameters({ diameter: { min: 7, max: 7 } }), /no diameter within .* give a circle's diameter or radius/],
  ]));

test("accepts each family of a cylinder's volume, and no cylinder whose slips are alike", (t) =>
  checkTopic(t, "geometry.cylinder-volume", [
    ["cylinder-volume-small", (d) => d],
    ["cylinder-volume-medium", (d) => d],
    ["cylinder-volume-large", (d) => d],
    ["cylinder-volume-small", fixedAs({ a: 4, b: 5, c: 2 }, "251.2")],
    ["cylinder-volume-large", fixedAs({ a: 6, b: 8, c: 1 }, "226.08")],
    ["cylinder-volume-small", fixedAs({ a: 4, b: 4, c: 2 }, "200.96"), /a question on the volume of a cylinder needs .*; here a is 4 and b is 4 and c is 2/],
    ["cylinder-volume-large", fixedAs({ a: 7, b: 8, c: 1 }, "307.72"), /here a is 7 and b is 8 and c is 1/],
    ["cylinder-volume-small", fixedAs({ a: 4, b: 5 }, "251.2"), /the volume of a cylinder needs c/],
    ["cylinder-volume-small", onlyParameters({ height: { min: 10, max: 10 } }), /no length within 3–5 and height within 10–10 .* give the volume of a cylinder/],
  ]));

test("accepts each family of the time a trip takes, and no other drive", (t) =>
  checkTopic(t, "numbers.travel-time", [
    ["travel-time-small", (d) => d],
    ["travel-time-medium", (d) => d],
    ["travel-time-large", (d) => d],
    ["travel-time-small", fixedAs({ a: 180, b: 60 }, "3")],
    ["travel-time-large", fixedAs({ a: 200, b: 80 }, "2.5")],
    ["travel-time-small", fixedAs({ a: 200, b: 60 }, "3.33"), /a question on the time from a distance and a speed needs .*; here a is 200 and b is 60/],
    ["travel-time-small", fixedAs({ a: 40, b: 20 }, "2"), /here a is 40 and b is 20/],
    ["travel-time-small", fixedAs({ a: 180, b: 0 }, "3"), /here a is 180 and b is 0/],
    ["travel-time-large", onlyParameters({ speed: { min: 65, max: 65 } }), /no speed within 65–65 and halves within 2–2 give a time of whole or half hours/],
  ]));

test("accepts each family of the speed of a trip, and no other drive", (t) =>
  checkTopic(t, "numbers.travel-speed", [
    ["travel-speed-small", (d) => d],
    ["travel-speed-medium", (d) => d],
    ["travel-speed-large", (d) => d],
    ["travel-speed-small", fixedAs({ a: 180, b: 6 }, "60")],
    ["travel-speed-large", fixedAs({ a: 200, b: 5 }, "80")],
    ["travel-speed-small", fixedAs({ a: 200, b: 6 }, "66.67"), /a question on the speed from a distance and a time needs .*; here a is 200 and b is 6/],
    ["travel-speed-small", fixedAs({ a: 90, b: 3 }, "60"), /here a is 90 and b is 3/],
    ["travel-speed-small", fixedAs({ a: 180, b: 0 }, "3"), /here a is 180 and b is 0/],
    ["travel-speed-large", onlyParameters({ speed: { min: 65, max: 65 } }), /no speed within 65–65 and halves within 2–2 give a speed for whole or half hours/],
  ]));

test("accepts each family of the scale of a map, and no other length", (t) =>
  checkTopic(t, "numbers.map-scale", [
    ["map-scale-small", (d) => d],
    ["map-scale-medium", (d) => d],
    ["map-scale-large", (d) => d],
    ["map-scale-small", fixedAs({ a: 7, b: 200, c: 1 }, "14")],
    ["map-scale-large", fixedAs({ a: 2250, b: 25000, c: 2 }, "9")],
    ["map-scale-small", fixedAs({ a: 5, b: 50000, c: 1 }, "2.5"), /a question on the scale of a map or a drawing needs .*; here a is 5 and b is 50000 and c is 1/],
    ["map-scale-small", fixedAs({ a: 6, b: 100000, c: 1 }, "6"), /here a is 6 and b is 100000 and c is 1/],
    ["map-scale-large", fixedAs({ a: 2500, b: 25000, c: 2 }, "10"), /here a is 2500 and b is 25000 and c is 2/],
    ["map-scale-small", fixedAs({ a: 7, b: 200 }, "14"), /the scale of a map or a drawing needs c/],
    ["map-scale-small", onlyParameters({ scale: { min: 200001, max: 499999 } }), /no .*scale within 200001–499999.* give a length from a scale/],
    ["map-scale-small", onlyParameters({ paper: { min: 4, max: 5 } }), /no paper within 4–5.* give a length from a scale/],
  ]));

test("accepts each family of the interest on an amount, and no other amount, rate, or time", (t) =>
  checkTopic(t, "numbers.simple-interest", [
    ["simple-interest-small", (d) => d],
    ["simple-interest-medium", (d) => d],
    ["simple-interest-large", (d) => d],
    ["simple-interest-small", fixedAs({ a: 2000, b: 4, c: 36 }, "240")],
    ["simple-interest-large", fixedAs({ a: 3000, b: 6, c: 8 }, "120")],
    ["simple-interest-small", fixedAs({ a: 1000, b: 4, c: 36 }, "120"), /a question on the interest on an amount needs .*; here a is 1000 and b is 4 and c is 36/],
    ["simple-interest-large", fixedAs({ a: 1500, b: 3, c: 6 }, "22.5"), /here a is 1500 and b is 3 and c is 6/],
    ["simple-interest-large", fixedAs({ a: 2000, b: 4, c: 3 }, "20"), /here a is 2000 and b is 4 and c is 3/],
    ["simple-interest-small", fixedAs({ a: 2000, b: 4 }, "240"), /the interest on an amount needs c/],
    ["simple-interest-small", onlyParameters({ months: { min: 10, max: 23 } }), /no .*months within 10–23.* give the interest on an amount/],
  ]));

test("accepts each family of the number of combinations, and no other numbers", (t) =>
  checkTopic(t, "statistics.counting-combinations", [
    ["combinations-small", (d) => d],
    ["combinations-medium", (d) => d],
    ["combinations-large", (d) => d],
    ["combinations-small", fixedAs({ a: 4, b: 3, c: 1 }, 12)],
    ["combinations-large", fixedAs({ a: 4, b: 3, c: 2 }, 24)],
    ["combinations-small", fixedAs({ a: 2, b: 2, c: 1 }, 4), /a question on the number of combinations needs .*; here a is 2 and b is 2 and c is 1/],
    ["combinations-large", fixedAs({ a: 2, b: 2, c: 4 }, 16), /here a is 2 and b is 2 and c is 4/],
    ["combinations-large", fixedAs({ a: 7, b: 3, c: 2 }, 42), /here a is 7 and b is 3 and c is 2/],
    ["combinations-small", fixedAs({ a: 4, b: 3 }, 12), /the number of combinations needs c/],
    ["combinations-small", onlyParameters({ first: { min: 2, max: 2 }, second: { min: 2, max: 2 }, third: { min: 1, max: 1 } }), /no .*first within 2–2.* give a number of combinations/],
  ]));

test("accepts each family of powers multiplied or divided, and no other exponents", (t) =>
  checkTopic(t, "numbers.power-rules", [
    ["power-rule-small", (d) => d],
    ["power-rule-medium", (d) => d],
    ["power-rule-large", (d) => d],
    ["power-rule-small", fixedAs({ a: 2, b: 3, c: 4 }, 7)],
    ["power-rule-large", fixedAs({ a: 5, b: 6, c: -2 }, 4)],
    ["power-rule-small", fixedAs({ a: 3, b: 2, c: 2 }, 4), /a question on the exponent when powers are multiplied or divided needs .*; here a is 3 and b is 2 and c is 2/],
    ["power-rule-small", fixedAs({ a: 5, b: 2, c: 3 }, 5), /here a is 5 and b is 2 and c is 3/],
    ["power-rule-large", fixedAs({ a: 5, b: 4, c: -2 }, 2), /here a is 5 and b is 4 and c is -2/],
    ["power-rule-medium", fixedAs({ a: 10, b: 6, c: 3 }, 9), /here a is 10 and b is 6 and c is 3/],
    ["power-rule-small", fixedAs({ a: 2, b: 3 }, 7), /the exponent when powers are multiplied or divided needs c/],
    ["power-rule-small", onlyParameters({ base: { min: 3, max: 3 }, first: { min: 2, max: 2 }, second: { min: 2, max: 2 } }), /no .*first within 2–2.* give powers to multiply or divide/],
  ]));

test("accepts each family of numbers in standard form, and no others", (t) =>
  checkTopic(t, "numbers.standard-form", [
    ["standard-form-small", (d) => d],
    ["standard-form-medium", (d) => d],
    ["standard-form-large", (d) => d],
    ["standard-form-small", fixedAs({ a: 45, b: 3, c: 1 }, 4500)],
    ["standard-form-large", fixedAs({ a: 72, b: -4, c: 2 }, -4)],
    ["standard-form-medium", fixedAs({ a: 30, b: 3, c: 2 }, 3), /a question on a number in standard form needs .*; here a is 30 and b is 3 and c is 2/],
    ["standard-form-small", fixedAs({ a: 45, b: 7, c: 1 }, 45000000), /here a is 45 and b is 7 and c is 1/],
    ["standard-form-large", fixedAs({ a: 45, b: -2, c: 2 }, -2), /here a is 45 and b is -2 and c is 2/],
    ["standard-form-small", fixedAs({ a: 10, b: 3, c: 1 }, 1000), /a .*from 11 to 99|here a is 10/],
    ["standard-form-small", fixedAs({ a: 45, b: 3 }, 4500), /a number in standard form needs c/],
    ["standard-form-medium", onlyParameters({ tenths: { min: 30, max: 30 }, exponent: { min: 3, max: 3 }, find: { min: 2, max: 2 } }), /no .*exponent within 3–3.* give numbers in standard form/],
  ]));

test("accepts each family of like terms, and no terms whose slips cannot be told apart", (t) =>
  checkTopic(t, "algebra.like-terms", [
    ["like-terms-small", (d) => d],
    ["like-terms-medium", (d) => d],
    ["like-terms-large", (d) => d],
    ["like-terms-small", fixedAs({ a: 3, b: 4, c: 5 }, 8)],
    ["like-terms-large", fixedAs({ a: 2, b: 3, c: -6 }, -4)],
    ["like-terms-small", fixedAs({ a: 2, b: 3, c: 2 }, 4), /a question on the number before x when like terms are collected needs .*; here a is 2 and b is 3 and c is 2/],
    ["like-terms-small", fixedAs({ a: 3, b: 8, c: 5 }, 8), /here a is 3 and b is 8 and c is 5/],
    ["like-terms-medium", fixedAs({ a: 5, b: 3, c: -4 }, 1), /here a is 5 and b is 3 and c is -4/],
    ["like-terms-small", fixedAs({ a: 3, b: 4 }, 8), /the number before x when like terms are collected needs c/],
    ["like-terms-small", onlyParameters({ first: { min: 2, max: 2 }, constant: { min: 3, max: 3 }, last: { min: 2, max: 2 } }), /no .*last within 2–2.* give like terms to collect/],
  ]));

test("accepts each family of brackets to expand, and none whose slips cannot be told apart", (t) =>
  checkTopic(t, "algebra.expanding-brackets", [
    ["expand-brackets-small", (d) => d],
    ["expand-brackets-medium", (d) => d],
    ["expand-brackets-large", (d) => d],
    ["expand-brackets-small", fixedAs({ a: 3, b: 1, c: 4 }, 12)],
    ["expand-brackets-large", fixedAs({ a: -2, b: 3, c: -5 }, 10)],
    ["expand-brackets-medium", fixedAs({ a: 3, b: 4, c: 4 }, 12), /a question on the number without x when brackets are expanded needs .*; here a is 3 and b is 4 and c is 4/],
    ["expand-brackets-small", fixedAs({ a: 2, b: 1, c: 2 }, 4), /here a is 2 and b is 1 and c is 2/],
    ["expand-brackets-large", fixedAs({ a: -1, b: 2, c: 4 }, -4), /here a is -1 and b is 2 and c is 4/],
    ["expand-brackets-small", fixedAs({ a: 3, b: 1 }, 12), /the number without x when brackets are expanded needs c/],
    ["expand-brackets-small", onlyParameters({ factor: { min: 2, max: 2 }, coefficient: { min: 1, max: 1 }, constant: { min: 2, max: 2 } }), /no .*constant within 2–2.* give brackets to expand/],
  ]));

test("accepts each family of numbers to take outside brackets, and none that a slip gives away", (t) =>
  checkTopic(t, "algebra.factorizing", [
    ["factor-out-small", (d) => d],
    ["factor-out-medium", (d) => d],
    ["factor-out-large", (d) => d],
    ["factor-out-medium", fixedAs({ a: 12, b: 18 }, 6)],
    ["factor-out-large", fixedAs({ a: 20, b: -12 }, 4)],
    ["factor-out-medium", fixedAs({ a: 24, b: 36 }, 12), /a question on the largest number outside brackets needs .*; here a is 24 and b is 36/],
    ["factor-out-medium", fixedAs({ a: 6, b: 18 }, 6), /here a is 6 and b is 18/],
    ["factor-out-large", fixedAs({ a: 18, b: -12 }, 6), /here a is 18 and b is -12/],
    ["factor-out-small", fixedAs({ a: 12 }, 6), /the largest number outside brackets needs b/],
    ["factor-out-small", onlyParameters({ factor: { min: 2, max: 2 }, constant: { min: 5, max: 5 } }), /no .*constant within 5–5.* give a number to take outside brackets/],
  ]));

test("accepts each family of growth factors, and no change without one", (t) =>
  checkTopic(t, "numbers.growth-factors", [
    ["growth-factor-small", (d) => d],
    ["growth-factor-medium", (d) => d],
    ["growth-factor-large", (d) => d],
    ["growth-factor-small", fixedAs({ a: 25, b: 1 }, "1.25")],
    ["growth-factor-medium", fixedAs({ a: 15, b: 2 }, "0.85")],
    ["growth-factor-medium", fixedAs({ a: 50, b: 2 }, "0.5"), /a question on the growth factor of a change in percent needs .*; here a is 50 and b is 2/],
    ["growth-factor-medium", onlyParameters({ percent: { min: 50, max: 50 }, direction: { min: 2, max: 2 } }), /no .*percent within 50–50.* give a change to find the growth factor of/],
  ]));

test("accepts each family of growth over several years, and no amount outside whole kroner", (t) =>
  checkTopic(t, "numbers.repeated-growth", [
    ["repeated-growth-small", (d) => d],
    ["repeated-growth-medium", (d) => d],
    ["repeated-growth-large", (d) => d],
    ["repeated-growth-small", fixedAs({ a: 2000, b: 5, c: 2 }, "2205")],
    ["repeated-growth-large", fixedAs({ a: 200000, b: -10, c: 3 }, "145800")],
    ["repeated-growth-small", fixedAs({ a: 3000, b: 5, c: 2 }, "3307.5"), /a question on an amount after several years of growth needs .*; here a is 3000 and b is 5 and c is 2/],
    ["repeated-growth-small", fixedAs({ a: 2000, b: -10, c: 2 }, "1620"), /here a is 2000 and b is -10 and c is 2/],
    ["repeated-growth-small", fixedAs({ a: 2000, b: 5 }, "2205"), /an amount after several years of growth needs c/],
    ["repeated-growth-small", onlyParameters({ amount: { min: 21000, max: 99000 } }), /no .*amount within 21000–99000.* give an amount after several years of growth/],
  ]));

test("accepts each family of two equations, and none whose slips cannot be told apart", (t) =>
  checkTopic(t, "algebra.equation-pairs", [
    ["equation-pair-small", (d) => d],
    ["equation-pair-medium", (d) => d],
    ["equation-pair-large", (d) => d],
    ["equation-pair-small", fixedAs({ a: 1, b: -1, c: 10, d: 4 }, 7)],
    ["equation-pair-large", fixedAs({ a: 3, b: 1, c: 19, d: 9 }, 5)],
    ["equation-pair-small", fixedAs({ a: 1, b: -1, c: 12, d: 4 }, 8), /a question on two equations with two unknowns needs .*; here a is 1 and b is -1 and c is 12 and d is 4/],
    ["equation-pair-small", fixedAs({ a: 1, b: -1, c: 11, d: 4 }, 7), /here a is 1 and b is -1 and c is 11 and d is 4/],
    ["equation-pair-small", fixedAs({ a: 1, b: -1, c: 10 }, 7), /two equations with two unknowns needs d/],
    ["equation-pair-small", onlyParameters({ first: { min: 1, max: 1 }, second: { min: -1, max: -1 }, total: { min: 3, max: 3 }, secondTotal: { min: 5, max: 9 } }), /no .*secondTotal within 5–9.* give two equations with two unknowns/],
  ]));

test("accepts each family of subtraction within 20, and nothing with nothing left", (t) =>
  checkTopic(t, "numbers.subtraction-within-20", [
    ["take-away-small", (d) => d],
    ["take-away-medium", (d) => d],
    ["take-away-large", (d) => d],
    ["take-away-large", fixedAs({ a: 13, b: 5 }, 8)],
    ["take-away-small", fixedAs({ a: 5, b: 5 }, 0), /a question on subtraction within 20 needs .*; here a is 5 and b is 5/],
    ["take-away-small", fixedAs({ a: 5, b: 7 }, -2), /here a is 5 and b is 7/],
    ["take-away-large", fixedAs({ a: 21, b: 5 }, 16), /here a is 21 and b is 5/],
    ["take-away-small", onlyParameters({ first: { min: 3, max: 4 }, left: { min: 5, max: 9 } }), /no .*left within 5–9.* give a subtraction within 20/],
  ]));

test("accepts each family of adding two-digit numbers, and no whole tens", (t) =>
  checkTopic(t, "numbers.adding-two-digit-numbers", [
    ["two-digit-sum-small", (d) => d],
    ["two-digit-sum-medium", (d) => d],
    ["two-digit-sum-large", (d) => d],
    ["two-digit-sum-medium", fixedAs({ a: 38, b: 45 }, 83)],
    ["two-digit-sum-small", fixedAs({ a: 38, b: 40 }, 78), /a question on adding two-digit numbers needs .*; here a is 38 and b is 40/],
    ["two-digit-sum-small", fixedAs({ a: 9, b: 45 }, 54), /here a is 9 and b is 45/],
    ["two-digit-sum-small", fixedAs({ a: 38 }, 38), /adding two-digit numbers needs b/],
    ["two-digit-sum-small", onlyParameters({ first: { min: 11, max: 11 }, ones: { min: 9, max: 9 }, sum: { min: 22, max: 25 } }), /no .*sum within 22–25.* give a sum of two two-digit numbers/],
  ]));

test("accepts each family of subtracting two-digit numbers, and no whole tens to take away", (t) =>
  checkTopic(t, "numbers.subtracting-two-digit-numbers", [
    ["two-digit-difference-small", (d) => d],
    ["two-digit-difference-medium", (d) => d],
    ["two-digit-difference-large", (d) => d],
    ["two-digit-difference-medium", fixedAs({ a: 52, b: 28 }, 24)],
    ["two-digit-difference-small", fixedAs({ a: 52, b: 20 }, 32), /a question on subtracting two-digit numbers needs .*; here a is 52 and b is 20/],
    ["two-digit-difference-small", fixedAs({ a: 28, b: 52 }, -24), /here a is 28 and b is 52/],
    ["two-digit-difference-small", fixedAs({ a: 52 }, 52), /subtracting two-digit numbers needs b/],
    ["two-digit-difference-small", onlyParameters({ first: { min: 12, max: 140 }, missing: { min: 0, max: 9 }, left: { min: 1, max: 129 } }), /give more questions than the 65536 seeds the service tries reach/],
    ["two-digit-difference-small", onlyParameters({ first: { min: 22, max: 22 }, missing: { min: 0, max: 0 }, left: { min: 12, max: 20 } }), /no .*left within 12–20.* give a subtraction of a two-digit number/],
  ]));

test("accepts each family of multiplying two-digit numbers, and no whole tens", (t) =>
  checkTopic(t, "numbers.multiplying-two-digit-numbers", [
    ["two-digit-product-small", (d) => d],
    ["two-digit-product-medium", (d) => d],
    ["two-digit-product-large", (d) => d],
    ["two-digit-product-medium", fixedAs({ a: 23, b: 4 }, 92)],
    ["two-digit-product-small", fixedAs({ a: 20, b: 4 }, 80), /a question on multiplying two-digit numbers needs .*; here a is 20 and b is 4/],
    ["two-digit-product-small", fixedAs({ a: 23, b: 10 }, 230), /here a is 23 and b is 10/],
    ["two-digit-product-small", fixedAs({ a: 23 }, 23), /multiplying two-digit numbers needs b/],
    ["two-digit-product-small", onlyParameters({ first: { min: 11, max: 11 }, times: { min: 2, max: 3 }, ones: { min: 5, max: 9 } }), /no .*ones within 5–9.* give a two-digit number times a one-digit number/],
  ]));

test("accepts each family of division with a remainder, and nothing without one", (t) =>
  checkTopic(t, "numbers.division-with-remainder", [
    ["division-remainder-small", (d) => d],
    ["division-remainder-medium", (d) => d],
    ["division-remainder-large", (d) => d],
    ["division-remainder-medium", fixedAs({ a: 17, b: 5 }, 2)],
    ["division-remainder-small", fixedAs({ a: 15, b: 5 }, 0), /a question on division with a remainder needs .*; here a is 15 and b is 5/],
    ["division-remainder-small", fixedAs({ a: 12, b: 5 }, 2), /here a is 12 and b is 5/],
    ["division-remainder-small", fixedAs({ a: 17 }, 2), /division with a remainder needs b/],
    ["division-remainder-small", onlyParameters({ by: { min: 2, max: 3 }, times: { min: 2, max: 9 }, rest: { min: 5, max: 8 } }), /no .*rest within 5–8.* give a division with a remainder/],
  ]));

test("accepts each family of dividing larger numbers, and nothing left over", (t) =>
  checkTopic(t, "numbers.dividing-larger-numbers", [
    ["two-digit-quotient-small", (d) => d],
    ["two-digit-quotient-medium", (d) => d],
    ["two-digit-quotient-large", (d) => d],
    ["two-digit-quotient-medium", fixedAs({ a: 84, b: 6 }, 14)],
    ["two-digit-quotient-small", fixedAs({ a: 85, b: 6 }, 14), /a question on dividing larger numbers needs .*; here a is 85 and b is 6/],
    ["two-digit-quotient-small", fixedAs({ a: 80, b: 4 }, 20), /here a is 80 and b is 4/],
    ["two-digit-quotient-small", fixedAs({ a: 84 }, 14), /dividing larger numbers needs b/],
    ["two-digit-quotient-small", onlyParameters({ whole: { min: 22, max: 99 }, by: { min: 2, max: 2 }, over: { min: 5, max: 8 } }), /no .*over within 5–8.* give a larger number to divide/],
  ]));

test("accepts each family of similar triangles, and only sides that make a question", (t) =>
  checkTopic(t, "geometry.similar-triangles", [
    ["similar-triangles-small", (d) => d],
    ["similar-triangles-medium", (d) => d],
    ["similar-triangles-large", (d) => d],
    ["similar-triangles-small", fixedAs({ a: 4, b: 6, c: 12 }, 18)],
    ["similar-triangles-medium", fixedAs({ a: 20, b: 12, c: 5 }, 3)],
    ["similar-triangles-large", fixedAs({ a: 8, b: 10, c: 12 }, 15)],
    ["similar-triangles-small", fixedAs({ a: 4, b: 6, c: 10 }, 15), /a question on sides of similar triangles needs .*; here a is 4 and b is 6 and c is 10/],
    ["similar-triangles-small", fixedAs({ a: 6, b: 2, c: 18 }, 6), /here a is 6 and b is 2 and c is 18/],
    ["similar-triangles-small", fixedAs({ a: 4, b: 6 }, 18), /similar triangles needs c/],
    ["similar-triangles-large", onlyParameters({ side: { min: 2, max: 3 }, other: { min: 2, max: 3 }, change: { min: 15, max: 15 } }), /give two similar triangles/],
  ]));

test("accepts each family of two two-digit numbers, and no whole tens", (t) =>
  checkTopic(t, "numbers.two-digit-times-two-digit", [
    ["long-product-small", (d) => d],
    ["long-product-medium", (d) => d],
    ["long-product-large", (d) => d],
    ["long-product-small", fixedAs({ a: 23, b: 14 }, 322)],
    ["long-product-small", fixedAs({ a: 20, b: 14 }, 280), /a question on multiplying two two-digit numbers needs .*; here a is 20 and b is 14/],
    ["long-product-small", fixedAs({ a: 23, b: 9 }, 207), /here a is 23 and b is 9/],
    ["long-product-small", fixedAs({ a: 23 }, 322), /multiplying two two-digit numbers needs b/],
    ["long-product-small", onlyParameters({ first: { min: 20, max: 20 }, second: { min: 11, max: 19 } }), /give two two-digit numbers/],
  ]));

test("accepts each family of expected numbers, and only draws that the balls can share", (t) =>
  checkTopic(t, "statistics.expected-number", [
    ["expected-count-small", (d) => d],
    ["expected-count-medium", (d) => d],
    ["expected-count-large", (d) => d],
    ["expected-count-small", fixedAs({ a: 3, b: 2, c: 50 }, 30)],
    ["expected-count-large", fixedAs({ a: 8, b: 12, c: 100 }, 40)],
    ["expected-count-small", fixedAs({ a: 3, b: 4, c: 50 }, 21), /a question on expected numbers needs .*; here a is 3 and b is 4 and c is 50/],
    ["expected-count-small", fixedAs({ a: 3, b: 3, c: 60 }, 30), /here a is 3 and b is 3 and c is 60/],
    ["expected-count-small", fixedAs({ a: 3, b: 2 }, 30), /expected numbers needs c/],
    ["expected-count-large", onlyParameters({ red: { min: 3, max: 3 }, blue: { min: 4, max: 4 }, draws: { min: 20, max: 60 } }), /give a bag and a number of draws/],
  ]));

test("accepts each family of angles in polygons, and only polygons that make a question", (t) =>
  checkTopic(t, "geometry.polygon-angles", [
    ["polygon-sum", (d) => d],
    ["polygon-each", (d) => d],
    ["polygon-last", (d) => d],
    ["polygon-sum", fixedAs({ a: 5, b: 0 }, 540)],
    ["polygon-each", fixedAs({ a: 6, b: 1 }, 120)],
    ["polygon-last", fixedAs({ a: 4, b: 290 }, 70)],
    ["polygon-each", fixedAs({ a: 7, b: 1 }, 128), /a question on the angles of a polygon needs .*; here a is 7 and b is 1/],
    ["polygon-last", fixedAs({ a: 4, b: 270 }, 90), /here a is 4 and b is 270/],
    ["polygon-sum", fixedAs({ a: 5 }, 540), /the angles of a polygon needs b/],
    ["polygon-each", onlyParameters({ sides: { min: 7, max: 7 }, known: { min: 1, max: 1 } }), /give a polygon/],
  ]));

test("accepts each family of speeds, and only speeds with a short answer", (t) =>
  checkTopic(t, "numbers.speed-units", [
    ["speed-unit-small", (d) => d],
    ["speed-unit-medium", (d) => d],
    ["speed-unit-large", (d) => d],
    ["speed-unit-small", fixedAs({ a: 5, b: 1 }, "18")],
    ["speed-unit-large", fixedAs({ a: 45, b: 2 }, "12.5")],
    ["speed-unit-large", fixedAs({ a: 100, b: 2 }, "27.8"), /a question on a speed in another unit needs .*; here a is 100 and b is 2/],
    ["speed-unit-large", onlyParameters({ speed: { min: 10, max: 17 }, direction: { min: 2, max: 2 } }), /give a speed/],
  ]));

test("accepts each family of lines, and only lines with a whole zero", (t) =>
  checkTopic(t, "functions.line-zero", [
    ["line-zero-small", (d) => d],
    ["line-zero-medium", (d) => d],
    ["line-zero-large", (d) => d],
    ["line-zero-small", fixedAs({ a: 2, b: -6 }, 3)],
    ["line-zero-large", fixedAs({ a: -2, b: 10 }, 5)],
    ["line-zero-medium", fixedAs({ a: 2, b: 7 }, -3), /a question on where a line crosses the x-axis needs .*; here a is 2 and b is 7/],
    ["line-zero-small", fixedAs({ a: 3, b: -9 }, 3), /here a is 3 and b is -9/],
    ["line-zero-large", onlyParameters({ slope: { min: -1, max: 1 }, constant: { min: -40, max: 40 } }), /give a line/],
  ]));

test("accepts each family of area units, and only whole areas in units near each other", (t) =>
  checkTopic(t, "geometry.area-units", [
    ["area-to-smaller", (d) => d],
    ["area-to-larger", (d) => d],
    ["area-two-steps", (d) => d],
    ["area-to-smaller", fixedAs({ a: 3, b: 100, c: 10 }, 300)],
    ["area-two-steps", fixedAs({ a: 50000, b: 10, c: 1000 }, 5)],
    ["area-to-larger", fixedAs({ a: 350, b: 10, c: 100 }, 3), /a question on an area in another unit needs .*; here a is 350 and b is 10 and c is 100/],
    ["area-to-smaller", fixedAs({ a: 3, b: 1000, c: 1 }, 3000000), /here a is 3 and b is 1000 and c is 1/],
    ["area-to-smaller", fixedAs({ a: 3, b: 7, c: 10 }, 300), /here a is 3 and b is 7/],
    ["area-to-smaller", onlyParameters({ direction: { min: 0, max: 0 }, large: { min: 1, max: 1 }, steps: { min: 2, max: 2 }, amount: { min: 2, max: 20 } }), /give an area to change/],
  ]));

test("accepts each family of pyramids, and only whole volumes that are not the sum of the lengths", (t) =>
  checkTopic(t, "geometry.pyramid-volume", [
    ["pyramid-square", (d) => d],
    ["pyramid-rectangle", (d) => d],
    ["pyramid-any-height", (d) => d],
    ["pyramid-square", fixedAs({ a: 6, b: 4, c: 9 }, 72)],
    ["pyramid-square", fixedAs({ a: 5, b: 4, c: 7 }, 46), /a question on the volume of a pyramid needs .*; here a is 5 and b is 4 and c is 7/],
    ["pyramid-square", fixedAs({ a: 4, b: 6, c: 9 }, 72), /here a is 4 and b is 6 and c is 9/],
    ["pyramid-square", fixedAs({ a: 2, b: 2, c: 12 }, 16), /here a is 2 and b is 2 and c is 12/],
    ["pyramid-square", onlyParameters({ kind: { min: 0, max: 0 }, length: { min: 2, max: 10 }, width: { min: 2, max: 10 }, height: { min: 4, max: 5 } }), /give a pyramid/],
  ]));

async function addCircle(f, file, mutate = (d) => d) {
  const skill = "geometry.circle-circumference";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Omkrets.", en: "Circumference." } }] });
  await f.definition(file, mutate(await json(`content/exercises/geometry/${file}.json`)));
}

test("accepts each family of a circle's circumference, generated and fixed", async (t) => {
  const cases = [
    ["circle-small", (d) => d],
    ["circle-medium", (d) => d],
    ["circle-large", (d) => d],
    ["circle-small", fixedAs({ a: 5, b: 1 }, "15.7")],
    ["circle-large", fixedAs({ a: 3, b: 2 }, "18.84")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addCircle(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a circle's circumference that is not asked", async (t) => {
  const only = (parameters) => (d) => ({ ...d, generator: { ...d.generator, parameters: { ...d.generator.parameters, ...parameters } } });
  const cases = [
    [fixedAs({ a: 4, b: 1 }, "12.56"), /not 4 or 8, or a radius a, with b 2, from 3 to 15 cm; here a is 4 and b is 1/],
    [fixedAs({ a: 31, b: 1 }, "97.34"), /here a is 31 and b is 1/],
    [fixedAs({ a: 16, b: 2 }, "100.48"), /here a is 16 and b is 2/],
    [fixedAs({ a: 5, b: 3 }, "47.1"), /here a is 5 and b is 3/],
    [fixedAs({ a: 5 }, "15.7"), /the circumference of a circle .*b/],
    [only({ length: { min: 4, max: 4 } }), /no .* give the circumference of a circle/],
  ];
  for (const [mutate, pattern] of cases) {
    const f = await fixture(t);
    await addCircle(f, "circle-small", mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addWholeByFraction(f, file, mutate = (d) => d) {
  const skill = "numbers.dividing-whole-numbers-by-fractions";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Dele på en brøk.", en: "Dividing by a fraction." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a whole number divided by a fraction, generated and fixed", async (t) => {
  const cases = [
    ["whole-by-fraction-small", (d) => d],
    ["whole-by-fraction-medium", (d) => d],
    ["whole-by-fraction-large", (d) => d],
    ["whole-by-fraction-medium", fixedAs({ a: 4, b: 2, c: 3 }, "6")],
    ["whole-by-fraction-large", fixedAs({ a: 2, b: 3, c: 4 }, "8/3")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addWholeByFraction(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a whole number divided by a fraction that the bar cannot show", async (t) => {
  const only = (parameters) => (d) => ({ ...d, generator: { ...d.generator, parameters: { ...d.generator.parameters, ...parameters } } });
  const cases = [
    [fixedAs({ a: 3, b: 3, c: 4 }, "4"), /a and b not equal, and a times c at most 40, but a is 3, b is 3, and c is 4/],
    [fixedAs({ a: 5, b: 1, c: 9 }, "45"), /but a is 5, b is 1, and c is 9/],
    [fixedAs({ a: 3, b: 2, c: 4 }, "6"), /but a is 3, b is 2, and c is 4/],
    [fixedAs({ a: 2, b: 5, c: 4 }, "8/5"), /but a is 2, b is 5, and c is 4/],
    [fixedAs({ a: 2, b: 0, c: 4 }, "8/3"), /but a is 2, b is 0, and c is 4/],
    [fixedAs({ a: 2, b: 3 }, "8/3"), /a whole number divided by a fraction .*c/],
    [only({ top: { min: 1, max: 1 } }), /give a whole number divided by a fraction/], // a unit fraction always fits, and this family leaves something over
  ];
  for (const [mutate, pattern] of cases) {
    const f = await fixture(t);
    await addWholeByFraction(f, "whole-by-fraction-large", mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addFractionShare(f, file, mutate = (d) => d) {
  const skill = "numbers.dividing-fractions-by-whole-numbers";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Dele en brøk.", en: "Dividing a fraction." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a fraction divided by a whole number, generated and fixed", async (t) => {
  const cases = [
    ["fraction-share-small", (d) => d],
    ["fraction-share-medium", (d) => d],
    ["fraction-share-large", (d) => d],
    ["fraction-share-small", fixedAs({ a: 6, b: 7, c: 3 }, "2/7")],
    ["fraction-share-large", fixedAs({ a: 3, b: 4, c: 2 }, "3/8")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addFractionShare(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a fraction divided by a whole number that a slip would answer, or that the rectangle cannot show", async (t) => {
  const only = (parameters) => (d) => ({ ...d, generator: { ...d.generator, parameters: { ...d.generator.parameters, ...parameters } } });
  const cases = [
    [fixedAs({ a: 1, b: 2, c: 2 }, "1/4"), /not both b and c equal to 2, but a is 1, b is 2, and c is 2/],
    [fixedAs({ a: 4, b: 5, c: 2 }, "2/5"), /but a is 4, b is 5, and c is 2/],
    [fixedAs({ a: 2, b: 4, c: 3 }, "2/12"), /but a is 2, b is 4, and c is 3/],
    [fixedAs({ a: 3, b: 4, c: 6 }, "3/24"), /but a is 3, b is 4, and c is 6/],
    [fixedAs({ a: 3, b: 4, c: 0 }, "3/8"), /but a is 3, b is 4, and c is 0/],
    [fixedAs({ a: 3, b: 4 }, "3/8"), /a fraction divided by a whole number .*c/],
    [only({ top: { min: 2, max: 2 }, shares: { min: 2, max: 2 } }), /give a fraction divided by a whole number/], // 2 goes into 2, and this family cuts
  ];
  for (const [mutate, pattern] of cases) {
    const f = await fixture(t);
    await addFractionShare(f, "fraction-share-large", mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addTimes(f, file, mutate = (d) => d) {
  const skill = "numbers.fractions-times-whole-numbers";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Gange en brøk.", en: "Multiplying a fraction." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a whole number times a fraction, generated and fixed", async (t) => {
  const cases = [
    ["fraction-times-small", (d) => d],
    ["fraction-times-medium", (d) => d],
    ["fraction-times-large", (d) => d],
    ["fraction-times-medium", fixedAs({ a: 3, b: 2, c: 5 }, "6/5")],
    ["fraction-times-large", fixedAs({ a: 4, b: 3, c: 8 }, "3/2")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addTimes(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a whole number times a fraction whose product is whole, or that the bars cannot show", async (t) => {
  const cases = [
    [fixedAs({ a: 3, b: 2, c: 3 }, "2"), /a not a multiple of c, and not both a and b equal to 2, but a is 3, b is 2, and c is 3/],
    [fixedAs({ a: 2, b: 2, c: 5 }, "4/5"), /but a is 2, b is 2, and c is 5/],
    [fixedAs({ a: 7, b: 2, c: 5 }, "14/5"), /but a is 7, b is 2, and c is 5/],
    [fixedAs({ a: 3, b: 2, c: 4 }, "6/4"), /but a is 3, b is 2, and c is 4/],
    [fixedAs({ a: 3, b: 2, c: 0 }, "6/5"), /but a is 3, b is 2, and c is 0/],
    [fixedAs({ a: 3, b: 2 }, "6/5"), /a whole number times a fraction .*c/],
    [(d) => ({ ...d, generator: { ...d.generator, parameters: { times: { min: 2, max: 2 }, top: { min: 2, max: 2 }, bottom: { min: 3, max: 10 } } } }), /give a whole number times a fraction/],
  ];
  for (const [mutate, pattern] of cases) {
    const f = await fixture(t);
    await addTimes(f, "fraction-times-medium", mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addSimplifying(f, file, mutate = (d) => d) {
  const skill = "numbers.simplifying-fractions";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Forkorte brøker.", en: "Simplifying fractions." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a fraction in lowest terms, generated and fixed", async (t) => {
  const cases = [
    ["simplify-small", (d) => d],
    ["simplify-medium", (d) => d],
    ["simplify-large", (d) => d],
    ["simplify-medium", fixedAs({ a: 8, b: 12 }, "2/3")],
    ["simplify-large", fixedAs({ a: 24, b: 36 }, "2/3")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addSimplifying(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a fraction in lowest terms already, above 1, or in too many parts, and an answer that can be simplified", async (t) => {
  const cases = [
    ["simplify-medium", fixedAs({ a: 3, b: 4 }, "3/4"), /a greatest common factor from 2 to 12, but a is 3 and b is 4/],
    ["simplify-medium", fixedAs({ a: 6, b: 4 }, "3/2"), /but a is 6 and b is 4/],
    ["simplify-medium", fixedAs({ a: 13, b: 26 }, "1/2"), /but a is 13 and b is 26/],
    ["simplify-medium", fixedAs({ a: 2, b: 38 }, "1/19"), /but a is 2 and b is 38/],
    ["simplify-medium", fixedAs({ a: 2, b: 0 }, "1/2"), /but a is 2 and b is 0/],
    ["simplify-medium", fixedAs({ a: 8 }, "2/3"), /a fraction in lowest terms .*b/],
    ["simplify-medium", fixedAs({ a: 8, b: 12 }, "4/6"), /expected the prompt's fraction in lowest terms for validator simplify-fraction-answer@1/],
    ["simplify-medium", fixedAs({ a: 8, b: 12 }, "1/2"), /expected the prompt's fraction in lowest terms/],
    ["simplify-medium", (d) => ({ ...d, generator: { ...d.generator, parameters: { factor: { min: 12, max: 12 }, bottom: { min: 4, max: 20 } } } }), /give a fraction to simplify/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addSimplifying(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addFractionMixed(f, file, mutate = (d) => d) {
  const skill = "numbers.fractions-as-mixed-numbers";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Brøk som blandet tall.", en: "Fractions as mixed numbers." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a fraction as a mixed number, generated and fixed", async (t) => {
  const cases = [
    ["fraction-mixed-small", (d) => d],
    ["fraction-mixed-medium", (d) => d],
    ["fraction-mixed-large", (d) => d],
    ["fraction-mixed-medium", fixedAs({ a: 11, b: 4 }, "2 3/4")],
    ["fraction-mixed-medium", fixedAs({ a: 11, b: 4 }, "2 6/8")],
    ["fraction-mixed-large", fixedAs({ a: 59, b: 10 }, "5 9/10")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addFractionMixed(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a fraction as a mixed number that is whole, below 1, too large, or not in lowest terms, and an answer of another kind", async (t) => {
  const cases = [
    ["fraction-mixed-medium", fixedAs({ a: 10, b: 4 }, "2 2/4"), /no common factor with b, but a is 10 and b is 4/],
    ["fraction-mixed-medium", fixedAs({ a: 8, b: 4 }, "2 0/4"), /but a is 8 and b is 4/],
    ["fraction-mixed-medium", fixedAs({ a: 3, b: 4 }, "0 3/4"), /but a is 3 and b is 4/],
    ["fraction-mixed-medium", fixedAs({ a: 27, b: 4 }, "6 3/4"), /but a is 27 and b is 4/],
    ["fraction-mixed-medium", fixedAs({ a: 11, b: 0 }, "2 3/4"), /but a is 11 and b is 0/],
    ["fraction-mixed-medium", fixedAs({ a: 11 }, "2 3/4"), /a fraction as a mixed number .*b/],
    ["fraction-mixed-medium", fixedAs({ a: 11, b: 4 }, "11/4"), /expected a mixed number for validator fraction-mixed-answer@1/],
    ["fraction-mixed-medium", fixedAs({ a: 11, b: 4 }, "2 3/0"), /expected a mixed number for validator fraction-mixed-answer@1/],
    ["fraction-mixed-medium", fixedAs({ a: 11, b: 4 }, "1 7/4"), /expected a mixed number for validator fraction-mixed-answer@1/],
    ["fraction-mixed-medium", fixedAs({ a: 11, b: 4 }, "0 11/4"), /expected a mixed number for validator fraction-mixed-answer@1/],
    ["fraction-mixed-medium", fixedAs({ a: 11, b: 4 }, "2 0/4"), /expected a mixed number for validator fraction-mixed-answer@1/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addFractionMixed(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addMixedFraction(f, file, mutate = (d) => d) {
  const skill = "numbers.mixed-numbers-as-fractions";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Blandede tall som brøk.", en: "Mixed numbers as fractions." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a mixed number as a fraction, generated and fixed", async (t) => {
  const cases = [
    ["mixed-fraction-small", (d) => d],
    ["mixed-fraction-medium", (d) => d],
    ["mixed-fraction-large", (d) => d],
    ["mixed-fraction-medium", fixedAs({ a: 2, b: 3, c: 4 }, "11/4")],
    ["mixed-fraction-large", fixedAs({ a: 5, b: 9, c: 10 }, "59/10")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addMixedFraction(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a mixed number as a fraction with no wholes, too many, or a fraction that is not proper and in lowest terms", async (t) => {
  const cases = [
    ["mixed-fraction-medium", fixedAs({ a: 2, b: 2, c: 4 }, "10/4"), /no common factor with c, but a is 2, b is 2, and c is 4/],
    ["mixed-fraction-medium", fixedAs({ a: 2, b: 5, c: 4 }, "13/4"), /but a is 2, b is 5, and c is 4/],
    ["mixed-fraction-medium", fixedAs({ a: 0, b: 3, c: 4 }, "3/4"), /but a is 0, b is 3, and c is 4/],
    ["mixed-fraction-medium", fixedAs({ a: 6, b: 3, c: 4 }, "27/4"), /but a is 6, b is 3, and c is 4/],
    ["mixed-fraction-medium", fixedAs({ a: 2, b: 1, c: 11 }, "23/11"), /but a is 2, b is 1, and c is 11/],
    ["mixed-fraction-medium", fixedAs({ a: 2, b: 3 }, "11/4"), /a mixed number as a fraction .*c/],
    ["mixed-fraction-small", withParameters({ bottom: { min: 1, max: 1 } }), /no .* give a mixed number to write as a fraction|outside/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addMixedFraction(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addDecimalFraction(f, file, mutate = (d) => d) {
  const skill = "numbers.decimals-as-fractions";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Desimaltall som brøk.", en: "Decimals as fractions." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a decimal as a fraction, generated and fixed", async (t) => {
  const cases = [
    ["decimal-fraction-small", (d) => d],
    ["decimal-fraction-medium", (d) => d],
    ["decimal-fraction-large", (d) => d],
    ["decimal-fraction-medium", fixedAs({ a: 75, b: 100 }, "75/100")],
    ["decimal-fraction-large", fixedAs({ a: 16, b: 10 }, "8/5")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addDecimalFraction(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a decimal as a fraction that is not in tenths or hundredths, or ends in a zero", async (t) => {
  const cases = [
    ["decimal-fraction-medium", fixedAs({ a: 3, b: 4 }, "3/4"), /not a multiple of 10, but a is 3 and b is 4/],
    ["decimal-fraction-medium", fixedAs({ a: 40, b: 100 }, "2/5"), /but a is 40 and b is 100/],
    ["decimal-fraction-large", fixedAs({ a: 20, b: 10 }, "2"), /but a is 20 and b is 10/],
    ["decimal-fraction-large", fixedAs({ a: 31, b: 10 }, "31/10"), /but a is 31 and b is 10/],
    ["decimal-fraction-small", fixedAs({ a: 4 }, "4/10"), /a decimal as a fraction .*b/],
    ["decimal-fraction-small", withParameters({ top: { min: 10, max: 10 } }), /no .* give a decimal to write as a fraction/],
    ["decimal-fraction-small", withParameters({ wholes: { min: 1, max: 1 } }), /no .* give a decimal to write as a fraction/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addDecimalFraction(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addFractionDecimal(f, file, mutate = (d) => d) {
  const skill = "numbers.fractions-as-decimals";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Brøk som desimaltall.", en: "Fractions as decimals." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a fraction as a decimal, generated and fixed", async (t) => {
  const cases = [
    ["fraction-decimal-small", (d) => d],
    ["fraction-decimal-medium", (d) => d],
    ["fraction-decimal-large", (d) => d],
    ["fraction-decimal-medium", fixedAs({ a: 3, b: 4 }, "0.75")],
    ["fraction-decimal-large", fixedAs({ a: 7, b: 5 }, "1.4")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addFractionDecimal(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a fraction as a decimal that is not in tenths or hundredths, or is a whole number", async (t) => {
  const cases = [
    ["fraction-decimal-medium", fixedAs({ a: 1, b: 3 }, "0.33"), /not a multiple of b, but a is 1 and b is 3/],
    ["fraction-decimal-medium", fixedAs({ a: 1, b: 8 }, "0.125"), /but a is 1 and b is 8/],
    ["fraction-decimal-large", fixedAs({ a: 8, b: 4 }, "2"), /but a is 8 and b is 4/],
    ["fraction-decimal-large", fixedAs({ a: 13, b: 4 }, "3.25"), /but a is 13 and b is 4/],
    ["fraction-decimal-small", fixedAs({ a: 2 }, "0.4"), /a fraction as a decimal .*b/],
    ["fraction-decimal-small", withParameters({ bottom: { min: 6, max: 9 } }), /no .* give a fraction to write as a decimal/],
    ["fraction-decimal-small", withParameters({ bottom: { min: 4, max: 4 } }), /no .* give a fraction to write as a decimal/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addFractionDecimal(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addDecimalQuotient(f, file, mutate = (d) => d) {
  const skill = "numbers.dividing-decimals";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Dele desimaltall.", en: "Dividing decimals." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a decimal divided by a number, generated and fixed", async (t) => {
  const cases = [
    ["decimal-quotient-small", (d) => d],
    ["decimal-quotient-medium", (d) => d],
    ["decimal-quotient-large", (d) => d],
    ["decimal-quotient-small", fixedAs({ a: 120, b: 300 }, "0.4")],
    ["decimal-quotient-medium", fixedAs({ a: 200, b: 40 }, "5")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addDecimalQuotient(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a decimal divided by a number that does not come out even or subtracting would answer", async (t) => {
  const cases = [
    ["decimal-quotient-large", fixedAs({ a: 450, b: 150 }, "3"), /nor a − b, but they are 450 and 150/],
    ["decimal-quotient-small", fixedAs({ a: 450, b: 300 }, "1.5"), /but they are 450 and 300/],
    ["decimal-quotient-small", fixedAs({ a: 600, b: 300 }, "2"), /but they are 600 and 300/],
    ["decimal-quotient-medium", fixedAs({ a: 160, b: 40 }, "4"), /but they are 160 and 40/],
    ["decimal-quotient-medium", fixedAs({ a: 130, b: 30 }, "4.3"), /but they are 130 and 30/],
    ["decimal-quotient-small", fixedAs({ a: 120, b: 100 }, "1.2"), /but they are 120 and 100/],
    ["decimal-quotient-small", fixedAs({ a: 120 }, "0.4"), /dividing decimals .*b/],
    ["decimal-quotient-small", withParameters({ second: { min: 210, max: 290 } }), /no .* give two numbers for dividing decimals in hundredths/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addDecimalQuotient(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addDecimalSum(f, file, mutate = (d) => d) {
  const skill = "numbers.adding-decimals";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Legge sammen desimaltall.", en: "Adding decimals." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a decimal plus a decimal, generated and fixed", async (t) => {
  const cases = [
    ["decimal-sum-small", (d) => d],
    ["decimal-sum-medium", (d) => d],
    ["decimal-sum-large", (d) => d],
    ["decimal-sum-small", fixedAs({ a: 30, b: 25 }, "0.55")],
    ["decimal-sum-small", fixedAs({ a: 70, b: 30 }, "1")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addDecimalSum(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a decimal plus a decimal the help cannot write in its columns", async (t) => {
  const cases = [
    ["decimal-sum-small", fixedAs({ a: 100, b: 25 }, "1.25"), /neither a whole number, with a sum of at most 999, but they are 100 and 25/],
    ["decimal-sum-small", fixedAs({ a: 550, b: 450 }, "10"), /but they are 550 and 450/],
    ["decimal-sum-small", fixedAs({ a: 0, b: 25 }, "0.25"), /but they are 0 and 25/],
    ["decimal-sum-small", fixedAs({ a: 30 }, "0.55"), /adding decimals .*b/],
    ["decimal-sum-small", fixedAs({ a: 30, b: 25 }, 55), /expected a decimal for validator/],
    ["decimal-sum-small", fixedAs({ a: 30, b: 25 }, "0,55"), /expected a decimal for validator/],
    ["decimal-sum-small", fixedAs({ a: 30, b: 25 }, "0.5500000"), /expected a decimal for validator/],
    ["decimal-sum-small", withParameters({ first: { min: 100, max: 100 } }), /no .* give two decimals in hundredths/],
    ["decimal-sum-small", withParameters({ firstPlaces: { min: 2, max: 2 }, first: { min: 10, max: 10 } }), /no .* give two decimals in hundredths/],
    ["decimal-sum-large", withParameters({ first: { min: 101, max: 599 } }), /more than the 4500 questions on adding decimals/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addDecimalSum(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addFractionQuotient(f, file, mutate = (d) => d) {
  const skill = "numbers.dividing-fractions";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Dele brøker.", en: "Dividing fractions." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a fraction divided by a fraction, generated and fixed", async (t) => {
  const cases = [
    ["fraction-quotient-small", (d) => d],
    ["fraction-quotient-medium", (d) => d],
    ["fraction-quotient-large", (d) => d],
    ["fraction-quotient-small", fixedAs({ a: 3, b: 4, c: 2, d: 3 }, "9/8")],
    ["fraction-quotient-small", fixedAs({ a: 6, b: 7, c: 2, d: 7 }, "3")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addFractionQuotient(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a fraction divided by a fraction the help cannot draw, or would answer too early", async (t) => {
  const cases = [
    ["fraction-quotient-small", fixedAs({ a: 3, b: 4, c: 1, d: 8 }, "6"), /a\/b : c\/d needs two different .* but they are 3\/4 and 1\/8/],
    ["fraction-quotient-small", fixedAs({ a: 1, b: 4, c: 1, d: 2 }, "1/2"), /but they are 1\/4 and 1\/2/],
    ["fraction-quotient-small", fixedAs({ a: 2, b: 3, c: 2, d: 3 }, "1"), /but they are 2\/3 and 2\/3/],
    ["fraction-quotient-large", fixedAs({ a: 2, b: 5, c: 3, d: 8 }, "16/15"), /but they are 2\/5 and 3\/8/],
    ["fraction-quotient-small", fixedAs({ a: 3, b: 4, c: 2 }, "9/8"), /a\/b : c\/d .*d/],
    ["fraction-quotient-small", fixedAs({ a: 3, b: 4, c: 2, d: 0 }, "9/8"), /but they are 3\/4 and 2\/0/],
    ["fraction-quotient-large", fixedAs({ a: 5, b: 3, c: 2, d: 5 }, "25/6"), /but they are 5\/3 and 2\/5/],
    ["fraction-quotient-small", withParameters({ first: { min: 2, max: 2 }, second: { min: 2, max: 2 }, cuts: { min: 1, max: 1 } }), /no .* give two proper fractions to divide/],
    ["fraction-quotient-large", withParameters({ first: { min: 5, max: 5 }, second: { min: 8, max: 8 }, cuts: { min: 1, max: 24 } }), /no .* give two proper fractions to divide/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addFractionQuotient(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addFractionProduct(f, file, mutate = (d) => d) {
  const skill = "numbers.multiplying-fractions";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Gange brøker.", en: "Multiplying fractions." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of a fraction times a fraction, generated and fixed", async (t) => {
  const cases = [
    ["fraction-product-small", (d) => d],
    ["fraction-product-medium", (d) => d],
    ["fraction-product-large", (d) => d],
    ["fraction-product-small", fixedAs({ a: 2, b: 3, c: 4, d: 5 }, "8/15")],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addFractionProduct(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects a fraction times a fraction the help cannot draw", async (t) => {
  const halves = { firstTop: { min: 1, max: 1 }, first: { min: 2, max: 2 }, secondTop: { min: 1, max: 1 }, second: { min: 2, max: 2 } };
  const cases = [
    ["fraction-product-small", fixedAs({ a: 1, b: 2, c: 1, d: 2 }, "1/4"), /a\/b · c\/d needs two proper fractions .* but they are 1\/2 and 1\/2/],
    ["fraction-product-small", fixedAs({ a: 2, b: 4, c: 1, d: 3 }, "2/12"), /but they are 2\/4 and 1\/3/],
    ["fraction-product-large", fixedAs({ a: 5, b: 3, c: 2, d: 5 }, "10/15"), /but they are 5\/3 and 2\/5/],
    ["fraction-product-large", fixedAs({ a: 2, b: 9, c: 2, d: 5 }, "4/45"), /but they are 2\/9 and 2\/5/],
    ["fraction-product-small", withParameters(halves), /no .* give two proper fractions in lowest terms/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addFractionProduct(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

// A limit on a quantity no generator gives is skipped, and so checks nothing (PR 140 review).
test("every form's limits are on quantities its generators give", async () => {
  const { entries } = await json("content/registry/generators.json");
  for (const [form, limits] of Object.entries(FORM_LIMITS)) {
    const given = entries.filter((e) => e.relation === FORM_RELATIONS[form]).flatMap((e) => Object.values(e.parameters).map((p) => p.quantity));
    for (const quantity of Object.keys(limits)) assert.ok(given.includes(quantity), `${form}: no generator gives ${quantity}`);
  }
});

async function addPercentWhole(f, file, mutate = (d) => d) {
  const skill = "numbers.whole-from-percent";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Det hele.", en: "The whole." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of the whole from a percent, generated and fixed", async (t) => {
  const cases = [
    ["whole-from-percent-small", (d) => d],
    ["whole-from-percent-medium", (d) => d],
    ["whole-from-percent-large", (d) => d],
    ["whole-from-percent-small", fixedAs({ a: 6, b: 20 }, 30)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addPercentWhole(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the whole from a percent that would show the answer early or are not such questions", async (t) => {
  const cases = [
    ["whole-from-percent-small", fixedAs({ a: 5, b: 30 }, 17), /a question on the whole from a percent needs .* but a is 5 and b is 30/], // not a whole number of pupils
    ["whole-from-percent-small", fixedAs({ a: 25, b: 25 }, 100), /but a is 25 and b is 25/], // the working writes 100 %
    ["whole-from-percent-small", fixedAs({ a: 2, b: 40 }, 5), /but a is 2 and b is 40/], // as many pupils as parts
    ["whole-from-percent-large", fixedAs({ a: 300, b: 50 }, 600), /but a is 300 and b is 50/], // more than 400 pupils
    ["whole-from-percent-small", withParameters({ percent: { min: 3, max: 3 }, part: { min: 2, max: 3 } }), /no .* give a part that is a whole percent of a whole number of pupils/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addPercentWhole(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addCutPercent(f, file, mutate = (d) => d) {
  const skill = "numbers.cut-percent";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Avslaget.", en: "The cut." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of the percentage a price is cut by, generated and fixed", async (t) => {
  const cases = [
    ["cut-percent-small", (d) => d],
    ["cut-percent-medium", (d) => d],
    ["cut-percent-large", (d) => d],
    ["cut-percent-small", fixedAs({ a: 200, b: 140 }, 30)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addCutPercent(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the percentage a price is cut by that would show the answer early or are not such questions", async (t) => {
  const cases = [
    ["cut-percent-small", fixedAs({ a: 150, b: 100 }, 33), /a question on the percentage a price is cut by needs .* but a is 150 and b is 100/], // not a whole percent
    ["cut-percent-small", fixedAs({ a: 100, b: 90 }, 10), /but a is 100 and b is 90/], // the percent is the cut in kroner
    ["cut-percent-small", fixedAs({ a: 55, b: 45 }, 18), /but a is 55 and b is 45/], // not multiples of 10
    ["cut-percent-large", fixedAs({ a: 1000, b: 990 }, 1), /but a is 1000 and b is 990/], // 100 parts
    ["cut-percent-small", withParameters({ price: { min: 30, max: 30 }, now: { min: 10, max: 20 } }), /no .* give two prices, multiples of 10, whose cut is a whole percent/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addCutPercent(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

async function addRisePercent(f, file, mutate = (d) => d) {
  const skill = "numbers.rise-percent";
  await f.skill(skill, [], `${skill}.json`, { ladder: [{ definition: `${skill}.${file}`, version: 1, description: { nb: "Økningen.", en: "The rise." } }] });
  await f.definition(file, mutate(await json(`content/exercises/numbers/${file}.json`)));
}

test("accepts each family of the percentage a price is raised by, generated and fixed", async (t) => {
  const cases = [
    ["rise-percent-small", (d) => d],
    ["rise-percent-medium", (d) => d],
    ["rise-percent-large", (d) => d],
    ["rise-percent-small", fixedAs({ a: 80, b: 140 }, 75)],
  ];
  for (const [file, mutate] of cases) {
    const f = await fixture(t);
    await addRisePercent(f, file, mutate);
    expectPass(f.run());
  }
});

test("rejects questions on the percentage a price is raised by that would show the answer early or are not such questions", async (t) => {
  const cases = [
    ["rise-percent-small", fixedAs({ a: 150, b: 200 }, 33), /a question on the percentage a price is raised by needs .* but a is 150 and b is 200/], // not a whole percent
    ["rise-percent-small", fixedAs({ a: 100, b: 110 }, 10), /but a is 100 and b is 110/], // the percent is the rise in kroner
    ["rise-percent-small", fixedAs({ a: 55, b: 65 }, 18), /but a is 55 and b is 65/], // not multiples of 10
    ["rise-percent-small", fixedAs({ a: 100, b: 200 }, 100), /but a is 100 and b is 200/], // a rise of 100 %
    ["rise-percent-large", fixedAs({ a: 500, b: 510 }, 2), /but a is 500 and b is 510/], // 50 parts
    ["rise-percent-small", withParameters({ price: { min: 30, max: 30 }, now: { min: 40, max: 50 } }), /no .* give two prices, multiples of 10, whose rise is a whole percent/],
  ];
  for (const [file, mutate, pattern] of cases) {
    const f = await fixture(t);
    await addRisePercent(f, file, mutate);
    expectFailure(f.run(), pattern);
  }
});

// Lesson areas (specs/105).
async function twoLessons(t) {
  const f = await fixture(t);
  await f.pilot();
  await f.lesson("bonds", { json: { skills: ["numbers.number-bonds-to-ten", "numbers.addition-within-20"] } });
  await f.skill("numbers.later", ["numbers.addition-within-20"]);
  await f.lesson("later", { json: { skills: ["numbers.later", "numbers.addition-within-20"] } });
  return f;
}

test("accepts every lesson in one area, after those it builds on", async (t) => {
  const f = await twoLessons(t);
  await f.areas([["first", "bonds"], ["second", "later"]]);
  expectPass(f.run(), /2 lesson\(s\)/);
  // The order is within an area: areas may build on each other both ways.
  await f.areas([["second", "later"], ["first", "bonds"]]);
  expectPass(f.run());
});

test("rejects lessons without areas, and areas in another file", async (t) => {
  const f = await twoLessons(t);
  await rm(path.join(f.root, "content/lesson-areas.json"));
  expectFailure(f.run(), /content\/lesson-areas\.json no lesson areas/);
  await f.write("content/more-areas.json", { $schema: "../schemas/lesson-areas.schema.json", schemaVersion: "0.1-pilot", areas: [{ id: "all", name: { nb: "a", en: "a" }, lessons: ["bonds", "later"] }] });
  expectFailure(f.run(), /content\/more-areas\.json the lesson areas belong in content\/lesson-areas\.json/);
});

test("rejects a lesson in no area, in two, or unknown, and a duplicate area", async (t) => {
  const f = await twoLessons(t);
  await f.areas([["first", "bonds", "nope"], ["first", "bonds"]]);
  expectFailure(f.run(),
    /areas\[0\]\.lessons\[1\]: nope is not a defined lesson/,
    /areas\[1\]\.id: duplicate area first/,
    /areas\[1\]\.lessons\[0\]: bonds is listed already, in first/,
    /areas: lesson later is in no area/);
});

test("rejects a lesson before one it builds on, directly or through another skill", async (t) => {
  const f = await twoLessons(t);
  await f.skill("numbers.between", ["numbers.addition-within-20"]);
  await f.skill("numbers.later", ["numbers.between"]);
  await f.lesson("later", { json: { skills: ["numbers.later"] } });
  await f.areas([["all", "later", "bonds"]]);
  expectFailure(f.run(), /areas\[0\]\.lessons\[0\]: later builds on numbers\.(addition-within-20|number-bonds-to-ten), which bonds teaches further down/);
  // The lesson's own prerequisites count too: when its skills name none, and when it teaches the skill again.
  // That skill builds on nothing, so only the lesson's own field can ask for it.
  await f.skill("numbers.later");
  for (const skills of [["numbers.later"], ["numbers.later", "numbers.number-bonds-to-ten"]]) {
    await f.lesson("later", { json: { skills, prerequisites: ["numbers.number-bonds-to-ten"] } });
    await f.areas([["all", "later", "bonds"]]);
    expectFailure(f.run(), /areas\[0\]\.lessons\[0\]: later builds on numbers\.number-bonds-to-ten, which bonds teaches further down/);
  }
});
