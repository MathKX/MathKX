// Lesson areas (specs/105): the one file that groups the lesson list. Every lesson is in exactly one area, and within an
// area no lesson comes before one that teaches a skill it builds on.
import path from "node:path";

export const AREAS_FILE = "content/lesson-areas.json";

/** `lessons` and `skills` are the entries that passed their schemas; the areas are checked against those. */
export function checkAreas(entries, { lessons, skills, repoRoot, diagnostics }) {
  const home = path.join(repoRoot, AREAS_FILE);
  const files = entries.filter((e) => {
    if (path.resolve(e.file) === home) return true;
    diagnostics.error(e.file, `the lesson areas belong in ${AREAS_FILE}`, { expected: "one file" });
    return false;
  });
  const known = new Map(lessons.map(({ data }) => [data.id, data]));
  if (files.length === 0) {
    if (known.size > 0) diagnostics.error(home, "no lesson areas: the lesson list is grouped by them", { expected: "every lesson in one area" });
    return;
  }

  const [{ file, data }] = files;
  const areaIds = new Set();
  const placed = new Map(); // lesson ID -> the area that lists it
  data.areas.forEach((area, i) => {
    if (areaIds.has(area.id)) diagnostics.error(file, `duplicate area ${area.id}`, { field: `areas[${i}].id` });
    areaIds.add(area.id);
    area.lessons.forEach((id, j) => {
      const field = `areas[${i}].lessons[${j}]`;
      if (!known.has(id)) diagnostics.error(file, `${id} is not a defined lesson`, { field, expected: "a folder under content/lessons/" });
      else if (placed.has(id)) diagnostics.error(file, `${id} is listed already, in ${placed.get(id)}`, { field, expected: "every lesson in one area, once" });
      else placed.set(id, area.id);
    });
    checkOrder(area, i, { known, skills, file, diagnostics });
  });
  for (const id of known.keys()) {
    if (!placed.has(id)) diagnostics.error(file, `lesson ${id} is in no area`, { field: "areas", expected: "every lesson in one area" });
  }
}

/** A lesson listed before one that teaches a skill it builds on: its own prerequisites, its skills', and theirs in turn. */
function checkOrder(area, i, { known, skills, file, diagnostics }) {
  const taught = area.lessons.map((id) => new Set(known.get(id)?.skills ?? []));
  area.lessons.forEach((id, j) => {
    const own = known.get(id)?.prerequisites ?? [];
    // A skill the lesson teaches too is no reason to wait for another lesson, unless it says that itself.
    const needed = prerequisitesOf([...taught[j], ...own], skills);
    for (let later = j + 1; later < area.lessons.length; later++) {
      const skill = [...taught[later]].find((s) => own.includes(s) || (needed.has(s) && !taught[j].has(s)));
      if (skill) diagnostics.error(file, `${id} builds on ${skill}, which ${area.lessons[later]} teaches further down`, { field: `areas[${i}].lessons[${j}]`, expected: "a lesson after those it builds on" });
    }
  });
}

function prerequisitesOf(ids, skills) {
  const seen = new Set();
  const queue = [...ids];
  while (queue.length > 0) {
    for (const p of skills.get(queue.pop())?.data?.prerequisites ?? []) {
      if (!seen.has(p)) {
        seen.add(p);
        queue.push(p);
      }
    }
  }
  return seen;
}
