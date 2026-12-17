// T098: a screen reader need not read an `aria-label` on an element without a role of its own. NVDA did not: a question
// labelled that way was read as "blank". Such words are hidden text instead (`mkx-visually-hidden`).
import { readFileSync, readdirSync, statSync } from "node:fs";
import { join, relative } from "node:path";
import { expect, it } from "vitest";

const root = join(__dirname, "..", "src");
const files = (dir: string): string[] =>
  readdirSync(dir).flatMap((name) => {
    const full = join(dir, name);
    return statSync(full).isDirectory() ? files(full) : full.endsWith(".tsx") ? [full] : [];
  });

it("no paragraph, list item, or plain container has its words in an aria-label", () => {
  const found = files(root).flatMap((file) =>
    [...readFileSync(file, "utf8").matchAll(/<(p|li|span|div|strong|em)\b(?:=>|[^>])*>/g)]
      .filter(([tag]) => /\saria-label=/.test(tag) && !/\srole=/.test(tag))
      .map(([tag]) => `${relative(root, file)}: ${tag}`),
  );
  expect(found, found.join("\n")).toEqual([]);
});
