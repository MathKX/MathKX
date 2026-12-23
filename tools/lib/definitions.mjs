// Exercise definitions: the exploratory 0.1 examples and the 0.1-pilot definitions.
// Indexes them by id@version and checks pilot definitions against the registries.
import { range } from "./diagnostics.mjs";
import { listKeys, versioned } from "./registry.mjs";
import { missingSkillOptions } from "./skills.mjs";
import { FORM_LIMITS, FORM_RELATIONS, RELATIONS, containment, domainBox, feasible, infeasible, pointBox } from "./quantities.mjs";

const isInteger = (v) => Number.isInteger(v);

export function indexDefinitions(entries, { skills, registries, diagnostics }) {
  const definitions = new Map(); // id@version -> { file, data, kind }

  for (const entry of entries) {
    const { file, data } = entry;
    const key = versioned(data.id, data.version);
    if (definitions.has(key)) {
      const other = diagnostics.relative(definitions.get(key).file);
      diagnostics.error(file, `duplicate exercise identity ${data.id} version ${data.version}; also defined in ${other}`);
      continue;
    }
    definitions.set(key, entry);
  }

  for (const { file, data, kind } of definitions.values()) {
    if (!skills.has(data.skill)) {
      diagnostics.error(file, `skill ${data.skill} is not a defined skill`, missingSkillOptions(data.skill));
    }
    if (kind === "definition") checkPilotDefinition(file, data, registries, diagnostics);
  }
  return definitions;
}

function checkPilotDefinition(file, data, registries, diagnostics) {
  const error = (message, options) => diagnostics.error(file, message, options);

  // Validator.
  const validatorKey = versioned(data.validator.name, data.validator.version);
  const validator = registries.validators.get(validatorKey)?.entry;
  if (!validator) error(`${validatorKey} is not registered`, { field: "validator", expected: listKeys(registries.validators) });

  // Domain box: from generator parameters, or from the authored prompt.
  let box = null;
  if (data.source === "generated") {
    const generatorKey = versioned(data.generator.name, data.generator.version);
    const generator = registries.generators.get(generatorKey)?.entry;
    if (!generator) {
      error(`${generatorKey} is not registered`, { field: "generator", expected: listKeys(registries.generators) });
    } else {
      const declared = Object.keys(generator.parameters);
      for (const [name, bounds] of Object.entries(data.generator.parameters)) {
        const field = `generator.parameters.${name}`;
        const domain = generator.parameters[name];
        if (!domain) {
          error(`not a parameter of ${generatorKey}`, { field, expected: `one of: ${declared.join(", ")}` });
          continue;
        }
        if (bounds.min > bounds.max) error(`min ${bounds.min} is greater than max ${bounds.max}`, { field });
        for (const edge of ["min", "max"]) {
          const value = bounds[edge];
          if (value < domain.min || value > domain.max) {
            error(`${edge} ${value} is outside the generator's domain ${range(domain.min, domain.max)}`, { field });
          }
        }
      }
      for (const name of declared) {
        if (!(name in data.generator.parameters)) error(`parameter ${name} of ${generatorKey} is not given`, { field: "generator.parameters" });
      }
      const allowed = generator.constraints ?? [];
      (data.generator.constraints ?? []).forEach((name, i) => {
        if (!allowed.includes(name)) {
          error(`${name} is not a constraint of ${generatorKey}`, {
            field: `generator.constraints[${i}]`,
            expected: allowed.length ? `one of: ${allowed.join(", ")}` : `${generatorKey} declares none`,
          });
        }
      });
      box = domainBox(generator, data.generator.parameters);
      // Quantities the generator fixes rather than takes as parameters, such as the whole ten (specs/014).
      box = RELATIONS[generator.relation]?.complete?.(box) ?? box;
      // The validator decides how practice asks the question; the generator must make questions of that form (PR 63 review).
      const wanted = validator ? FORM_RELATIONS[validator.form] : undefined;
      if (wanted && generator.relation !== wanted) {
        error(`${validatorKey} judges ${validator.form} questions, but ${generatorKey} generates ${generator.relation ?? "values without a relation"}; use a generator with the relation ${wanted}`, { field: "validator" });
      }
      if (generator.relation && !feasible(generator.relation, box, data.generator.constraints)) {
        error(infeasible(generator.relation, box, data.generator.constraints), { field: "generator.parameters" });
      }
    }
  } else {
    const prompt = data.instance.prompt;
    const relation = (validator && FORM_RELATIONS[validator.form]) || undefined;
    box = pointBox(prompt, relation);
    // Checked whatever the representations, every operand included: the validator itself needs a whole-number answer
    // (PR 64 review), and the service refuses a prompt without one of its numbers (PR 65 review).
    // A fixed prompt, as against a lesson's visual, gives every number the instance carries (PR 108 review).
    const unsolvable = relation ? RELATIONS[relation]?.unsolvable?.(prompt, { fixed: true }) : undefined;
    if (unsolvable) error(unsolvable, { field: "instance.prompt" });
    for (const role of ["help", "explanation"]) {
      data.representations[role].forEach((name) => {
        const representation = registries.representations.get(name)?.entry;
        if (!representation) return;
        for (const quantity of representation.reads) {
          if (!isInteger(prompt[quantity])) {
            error(`representation ${name} reads ${quantity}, which is missing or not an integer`, { field: "instance.prompt" });
          }
        }
      });
    }
    if (validator) checkValidationArtifact(file, data.instance, validator, validatorKey, diagnostics);
  }

  // A figure the question itself draws, whatever its help (specs/018, PR 99 review).
  const limits = validator && box ? FORM_LIMITS[validator.form] : undefined;
  for (const [quantity, [min, max]] of Object.entries(limits ?? {})) {
    const actual = box[quantity];
    if (!actual || (actual[0] >= min && actual[1] <= max)) continue;
    const field = data.source === "generated" ? "generator.parameters" : "instance.prompt";
    const has = data.source === "generated" ? `allows ${quantity} ${range(...actual)}` : `has ${quantity} ${actual[0]}`;
    error(`${validator.form} questions need ${quantity} within ${range(min, max)}, but the ${data.source === "generated" ? "definition" : "task"} ${has}`, { field });
  }

  // Representations: registered, offering the role, and covering the domain box.
  for (const role of ["help", "explanation"]) {
    data.representations[role].forEach((name, i) => {
      const field = `representations.${role}[${i}]`;
      const representation = registries.representations.get(name)?.entry;
      if (!representation) {
        error(`${name} is not a registered representation`, { field, expected: listKeys(registries.representations) });
        return;
      }
      if (!representation.role.includes(role)) {
        error(`${name} does not offer the ${role} role`, { field, expected: `one of: ${representation.role.join(", ")}` });
      }
      // Help for another form would explain another equation and give another answer (PR 65 review).
      if (validator && !representation.forms.includes(validator.form)) {
        error(`${name} draws ${representation.forms.join(", ")} questions, but ${validatorKey} judges ${validator.form} questions`, { field, expected: `a representation for ${validator.form}` });
      }
      if (!box) return;
      for (const v of containment(representation.supports, box)) {
        if (!v.actual) {
          error(`${name} needs quantity ${v.quantity}, which the definition does not determine`, { field });
        } else if (data.source === "generated") {
          error(`${name} supports ${v.quantity} ${range(...v.supports)} but the definition allows ${v.quantity} ${range(...v.actual)}`, { field });
        } else {
          error(`${name} supports ${v.quantity} ${range(...v.supports)} but the task has ${v.quantity} ${v.actual[0]}`, { field });
        }
      }
    });
  }

  // Misconception codes: registered and emitted by the named validator.
  data.misconceptionCodes.forEach((code, i) => {
    const field = `misconceptionCodes[${i}]`;
    if (!registries.codes.has(code)) {
      error(`${code} is not a registered misconception code`, { field, expected: listKeys(registries.codes) });
    } else if (validator && !(validator.emits ?? []).includes(code)) {
      error(`${code} is not emitted by validator ${validatorKey}`, { field, expected: `one of: ${(validator.emits ?? []).join(", ")}` });
    }
  });
}

function checkValidationArtifact(file, { prompt, validation }, validator, validatorKey, diagnostics) {
  const artifact = validator.artifact;
  for (const key of Object.keys(validation)) {
    if (key !== "answer") diagnostics.error(file, `unexpected key ${key} for validator ${validatorKey}`, { field: "instance.validation", expected: "answer only" });
  }
  const answer = validation.answer;
  if (artifact.type === "fraction" && !(typeof answer === "string" && /^\d+(?:\/0*[1-9]\d*)?$/.test(answer))) {
    diagnostics.error(file, `expected a fraction for validator ${validatorKey}`, { field: "instance.validation.answer", expected: 'text such as "3/4"' });
  }
  if (artifact.type === "decimal" && !(typeof answer === "string" && /^\d{1,12}(?:\.\d{1,6})?$/.test(answer))) {
    diagnostics.error(file, `expected a decimal for validator ${validatorKey}`, { field: "instance.validation.answer", expected: 'text such as "1.25"' });
  }
  // specs/072 FR-001: only the prompt's fraction in lowest terms is right, so no other can be the answer key.
  if (validatorKey === "simplify-fraction-answer@1") {
    const { a, b } = prompt ?? {};
    const shared = (p, q) => (q === 0 ? p : shared(q, p % q));
    // What the prompt itself may hold is checked with its quantities.
    const factor = [a, b].every((n) => Number.isSafeInteger(n) && n > 0) ? shared(a, b) : undefined;
    const lowest = factor && `${a / factor}/${b / factor}`;
    if (lowest && answer !== lowest) {
      diagnostics.error(file, `expected the prompt's fraction in lowest terms for validator ${validatorKey}`, { field: "instance.validation.answer", expected: `"${lowest}"` });
    }
  }
  if (artifact.type === "mixed") {
    // A whole number and a proper fraction: the service takes 1 7/4 for an answer that is not finished (specs/071 FR-001).
    const [, wholes, top, bottom] = (typeof answer === "string" && /^(\d{1,9}) (\d{1,9})\/(\d{1,9})$/.exec(answer)) || [];
    if (!(Number(wholes) >= 1 && Number(top) >= 1 && Number(top) < Number(bottom))) {
      diagnostics.error(file, `expected a mixed number for validator ${validatorKey}`, { field: "instance.validation.answer", expected: 'a whole number and a fraction less than 1, such as "2 3/4"' });
    }
  }
  if (artifact.type === "integer") {
    if (!isInteger(answer)) {
      diagnostics.error(file, `expected integer for validator ${validatorKey}`, { field: "instance.validation.answer" });
    } else if ((artifact.min != null && answer < artifact.min) || (artifact.max != null && answer > artifact.max)) {
      diagnostics.error(file, `${answer} is outside ${range(artifact.min ?? "-∞", artifact.max ?? "∞")} for validator ${validatorKey}`, { field: "instance.validation.answer" });
    }
  }
}
