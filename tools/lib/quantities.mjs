// The pilot quantity model (specs/001 data-model.md "Quantity model").
// Registries and definitions name quantities; this module is the one place that knows how
// concrete values relate to them. A box is { quantity: [min, max] } with integer bounds.
import { range } from "./diagnostics.mjs";
import { SEEDS_TRIED, seedsCover } from "./seeds.mjs";

export const RELATIONS = {
  "sum-of-two-operands": {
    // a and b are the operands; operand covers both; sum is a + b.
    derive({ a, b }) {
      return { operand: [Math.min(a, b), Math.max(a, b)], sum: [a + b, a + b] };
    },
    feasible(box) {
      const operand = box.operand;
      const sum = box.sum;
      if (!operand || !sum) return true;
      const low = 2 * operand[0];
      const high = 2 * operand[1];
      return low <= sum[1] && sum[0] <= high;
    },
    infeasible(box) {
      return `no operand pair within ${range(...box.operand)} has a sum within ${range(...box.sum)}`;
    },
  },
  "unknown-addend": {
    // specs/009: x + a = b. a is the addend, b the total, and x = b - a the unknown.
    derive({ a, b }) {
      return { addend: [a, a], total: [b, b], unknown: [b - a, b - a] };
    },
    feasible(box) {
      const { addend, unknown, total } = box;
      if (!addend || !unknown || !total) return true;
      return addend[0] + unknown[0] <= total[1] && total[0] <= addend[1] + unknown[1];
    },
    infeasible(box) {
      return `no addend within ${range(...box.addend)} and unknown within ${range(...box.unknown)} give a total within ${range(...box.total)}`;
    },
  },
  "unknown-factor": {
    // specs/010: ax = b. a is the factor, b the product, and x = b / a the unknown (a whole number when b is a multiple).
    derive({ a, b }) {
      const x = a !== 0 && b % a === 0 ? b / a : undefined;
      return { factor: [a, a], product: [b, b], ...(x === undefined ? {} : { unknown: [x, x] }) };
    },
    feasible(box) {
      // Products of whole numbers leave gaps (factor 3, unknown 2–3 gives only 6 and 9), so comparing the bounds is
      // not enough: look for one factor with a whole unknown in range whose product falls in range (PR 64 review).
      const { factor, unknown, product } = box;
      if (!factor || !unknown || !product) return true;
      for (let f = factor[0]; f <= factor[1]; f++) {
        if (f <= 0) {
          if (f === 0 && product[0] <= 0 && 0 <= product[1] && unknown[0] <= unknown[1]) return true;
          continue;
        }
        const low = Math.max(unknown[0], Math.ceil(product[0] / f));
        const high = Math.min(unknown[1], Math.floor(product[1] / f));
        if (low <= high) return true;
      }
      return false;
    },
    infeasible(box) {
      return `no factor within ${range(...box.factor)} and unknown within ${range(...box.unknown)} give a product within ${range(...box.product)}`;
    },
    /** A fixed ax = b needs a positive factor and a product it divides exactly, or x is not a whole number (PR 64 review). */
    unsolvable({ a, b }) {
      for (const [name, value] of [["a", a], ["b", b]]) {
        if (!Number.isInteger(value)) return `ax = b needs ${name} as an integer`;
      }
      if (!(a > 0)) return `ax = b needs a factor a greater than 0, but a is ${a}`;
      if (!(b > 0) || b % a !== 0) return `ax = b needs b to be a times a whole number greater than 0, but ${a}x = ${b} gives x = ${b}/${a}`;
      return undefined;
    },
  },
};

RELATIONS["two-step"] = {
  // specs/011: ax + c = b. a is the factor, c the addend, b the total, and x = (b - c) / a the unknown.
  derive({ a, b, c }) {
    const box = { factor: [a, a], total: [b, b] };
    if (!Number.isInteger(c)) return box;
    box.addend = [c, c];
    if (a !== 0 && (b - c) % a === 0) box.unknown = [(b - c) / a, (b - c) / a];
    return box;
  },
  feasible(box) {
    // As for unknown-factor, products leave gaps: look for one factor and addend with a whole unknown in range.
    const { factor, addend, unknown, total } = box;
    if (!factor || !addend || !unknown || !total) return true;
    for (let f = Math.max(1, factor[0]); f <= factor[1]; f++) {
      for (let c = addend[0]; c <= addend[1]; c++) {
        const low = Math.max(unknown[0], Math.ceil((total[0] - c) / f));
        const high = Math.min(unknown[1], Math.floor((total[1] - c) / f));
        if (low <= high) return true;
      }
    }
    return false;
  },
  infeasible(box) {
    return `no factor within ${range(...box.factor)}, addend within ${range(...box.addend)}, and unknown within ${range(...box.unknown)} give a total within ${range(...box.total)}`;
  },
  /** A fixed ax + c = b needs integers a, b, c with a above 0 and a whole-number x of at least 1, whatever its help (PR 65 review). */
  unsolvable({ a, b, c }) {
    if (!Number.isInteger(a)) return "ax + c = b needs a, the number of boxes, as an integer";
    if (!Number.isInteger(c)) return "ax + c = b needs c, the number added to ax, as an integer";
    if (!Number.isInteger(b)) return "ax + c = b needs b, the total, as an integer";
    if (!(a > 0)) return `ax + c = b needs a factor a greater than 0, but a is ${a}`;
    if (!(b - c > 0) || (b - c) % a !== 0) return `ax + c = b needs b − c to be a times a whole number greater than 0, but ${a}x + ${c} = ${b} gives x = ${b - c}/${a}`;
    return undefined;
  },
};

RELATIONS["both-sides"] = {
  // specs/012: ax + c = dx + b. a − d is the factor (the groups), d the boxes on the right, c the addend, b the total,
  // and x = (b − c) / (a − d) the unknown.
  derive({ a, b, c, d }) {
    const box = { total: [b, b] };
    if (Number.isInteger(c)) box.addend = [c, c];
    if (!Number.isInteger(d)) return box;
    box.rightBoxes = [d, d];
    box.factor = [a - d, a - d];
    if (Number.isInteger(c) && a - d !== 0 && (b - c) % (a - d) === 0) box.unknown = [(b - c) / (a - d), (b - c) / (a - d)];
    return box;
  },
  feasible(box) {
    // The boxes on the right leave b unchanged, so this is the two-step search once a box on the right is possible.
    const { rightBoxes } = box;
    if (rightBoxes && Math.max(1, rightBoxes[0]) > rightBoxes[1]) return false;
    return RELATIONS["two-step"].feasible(box);
  },
  infeasible(box) {
    if (box.rightBoxes && Math.max(1, box.rightBoxes[0]) > box.rightBoxes[1]) return `no number of boxes on the right within ${range(...box.rightBoxes)} is at least 1`;
    return RELATIONS["two-step"].infeasible(box);
  },
  /** A fixed ax + c = dx + b needs integers a, b, c, d with d and a − d above 0 and a whole-number x of at least 1, whatever its help. */
  unsolvable({ a, b, c, d }) {
    if (!Number.isInteger(a)) return "ax + c = dx + b needs a, the boxes on the left, as an integer";
    if (!Number.isInteger(c)) return "ax + c = dx + b needs c, the number added to ax, as an integer";
    if (!Number.isInteger(d)) return "ax + c = dx + b needs d, the boxes on the right, as an integer";
    if (!Number.isInteger(b)) return "ax + c = dx + b needs b, the number added to dx, as an integer";
    if (!(d > 0)) return `ax + c = dx + b needs at least one box on the right, but d is ${d}`;
    if (!(a - d > 0)) return `ax + c = dx + b needs more boxes on the left than on the right, but ${a}x + ${c} = ${d}x + ${b} has a − d = ${a - d}`;
    if (!(b - c > 0) || (b - c) % (a - d) !== 0) return `ax + c = dx + b needs b − c to be a − d times a whole number greater than 0, but ${a}x + ${c} = ${d}x + ${b} gives x = ${b - c}/${a - d}`;
    return undefined;
  },
};

RELATIONS["missing-part-to-ten"] = {
  // specs/014: a + ? = b. a is the part, b the whole, and b − a the missing part. The generator always makes b = 10.
  derive({ a, b }) {
    return { part: [a, a], whole: [b, b], missing: [b - a, b - a] };
  },
  /** A generated definition sets the part only; its whole is always ten. */
  complete(box) {
    return { ...box, whole: [10, 10] };
  },
  feasible(box) {
    const { part } = box;
    if (!part) return true;
    return Math.max(0, part[0]) <= Math.min(10, part[1]);
  },
  infeasible(box) {
    return `no part within ${range(...box.part)} lies within 0 to 10`;
  },
  /** A fixed a + ? = b needs integers a and b with a missing part b − a of at least 0, whatever its help. */
  unsolvable({ a, b }) {
    for (const [name, value] of [["a", a], ["b", b]]) {
      if (!Number.isInteger(value)) return `a + ? = b needs ${name} as an integer`;
    }
    if (!(a >= 0)) return `a + ? = b needs a part a of at least 0, but a is ${a}`;
    if (!(b >= a)) return `a + ? = b needs b to be at least a, but ${a} + ? = ${b} gives ${b - a}`;
    return undefined;
  },
};

/**
 * specs/015: a + b or a − b, where either number may be negative. a is the start, b the change, and the result the end.
 * Adding or subtracting 0 moves nothing, so it is never a question.
 */
function integerRelation(sign, calculate) {
  return {
    derive({ a, b }) {
      return { start: [a, a], change: [b, b], end: [calculate(a, b), calculate(a, b)] };
    },
    feasible(box) {
      const { start, change, end } = box;
      if (!start || !change || !end) return true;
      // By intervals, never by listing pairs: the bounds may be any size, also after another rule has rejected them.
      // The change is below zero or above it, and the results of each part are every integer between its extremes.
      const parts = [[change[0], Math.min(change[1], -1)], [Math.max(change[0], 1), change[1]]].filter(([min, max]) => min <= max);
      return start[0] <= start[1] && parts.some((part) => {
        const results = part.flatMap((b) => [calculate(start[0], b), calculate(start[1], b)]);
        return Math.max(Math.min(...results), end[0]) <= Math.min(Math.max(...results), end[1]);
      });
    },
    infeasible(box) {
      return `no first number within ${range(...box.start)} and second number within ${range(...box.change)}, other than 0, give a result within ${range(...box.end)}`;
    },
    unsolvable({ a, b }) {
      for (const [name, value] of [["a", a], ["b", b]]) {
        if (!Number.isInteger(value)) return `a ${sign} b needs ${name} as an integer`;
      }
      if (b === 0) return `a ${sign} b needs b other than 0, because ${a} ${sign} 0 moves nothing`;
      return undefined;
    },
  };
}
RELATIONS["integer-sum"] = integerRelation("+", (a, b) => a + b);
RELATIONS["integer-difference"] = integerRelation("−", (a, b) => a - b);

/** The fraction figures draw 2 to 12 parts (specs/016 FR-005), and so do the generators. */
const PARTS = [2, 12];
/** The figures draw these many parts, also for a question that lists no representation. */
const undrawable = (parts) => (parts >= PARTS[0] && parts <= PARTS[1] ? undefined : `a fraction needs ${range(...PARTS)} parts, but has ${parts}`);
const integers = (form, values) => {
  for (const [name, value] of Object.entries(values)) if (!Number.isInteger(value)) return `${form} needs ${name} as an integer`;
  return undefined;
};

RELATIONS["fraction-part"] = {
  // specs/016: a of b equal parts, at least one and never all of them.
  derive({ a, b }) {
    return { coloured: [a, a], parts: [b, b] };
  },
  feasible({ coloured, parts }) {
    if (!coloured || !parts) return true;
    return parts[0] <= parts[1] && Math.max(1, coloured[0]) <= Math.min(coloured[1], parts[1] - 1);
  },
  infeasible(box) {
    return `no number of coloured parts within ${range(...box.coloured)} is at least 1 and less than a number of parts within ${range(...box.parts)}`;
  },
  unsolvable({ a, b }) {
    return integers("a fraction picture", { a, b }) ?? (a >= 1 && a < b ? undefined : `a fraction picture needs a from 1 to b − 1, but a is ${a} and b is ${b}`) ?? undrawable(b);
  },
};

RELATIONS["equal-fraction"] = {
  // specs/016: a/b = ?/c, where one denominator is a multiple of the other.
  derive({ b, c }) {
    const box = { from: [b, b] };
    if (Number.isInteger(c)) box.to = [c, c];
    return box;
  },
  feasible({ from, to }) {
    if (!from || !to) return true;
    // Multiples leave gaps, so look for one pair; only 2 to 12 parts can be drawn, so the search is always short.
    for (let b = Math.max(PARTS[0], from[0]); b <= Math.min(PARTS[1], from[1]); b++) {
      for (let c = Math.max(PARTS[0], to[0]); c <= Math.min(PARTS[1], to[1]); c++) {
        if (b !== c && (b % c === 0 || c % b === 0)) return true;
      }
    }
    return false;
  },
  infeasible(box) {
    return `no denominator within ${range(...box.from)} is a multiple or a divisor of another denominator within ${range(...box.to)}`;
  },
  unsolvable({ a, b, c }) {
    const missing = integers("a/b = ?/c", { a, b, c });
    if (missing) return missing;
    if (!(a >= 1 && a < b)) return `a/b = ?/c needs a from 1 to b − 1, but a is ${a} and b is ${b}`;
    if (!(c >= 2) || b === c || (b % c !== 0 && c % b !== 0)) return `a/b = ?/c needs two different denominators where one is a multiple of the other, but b is ${b} and c is ${c}`;
    if ((a * c) % b !== 0) return `a/b = ?/c needs a whole number above the line, but ${a}/${b} = ?/${c} gives ${a * c}/${b}`;
    return undrawable(b) ?? undrawable(c);
  },
};

/** specs/016: a/c + b/c, at most one whole, or a/c − b/c with something left. Any number of parts from 2 makes one. */
function fractionRelation(form, allowed, needs) {
  return {
    derive({ c }) {
      return Number.isInteger(c) ? { parts: [c, c] } : {};
    },
    feasible({ parts }) {
      return !parts || (parts[0] <= parts[1] && parts[1] >= PARTS[0]);
    },
    infeasible(box) {
      return `no number of parts within ${range(...box.parts)} is at least ${PARTS[0]}`;
    },
    unsolvable({ a, b, c }) {
      return integers(form, { a, b, c }) ?? (allowed(a, b, c) ? undefined : `${form} needs ${needs}, but a is ${a}, b is ${b}, and c is ${c}`) ?? undrawable(c);
    },
  };
}
RELATIONS["fraction-sum"] = fractionRelation("a/c + b/c", (a, b, c) => a >= 1 && b >= 1 && a + b <= c, "a and b of at least 1 with a + b at most c");
RELATIONS["fraction-difference"] = fractionRelation("a/c − b/c", (a, b, c) => b >= 1 && a > b && a <= c, "b of at least 1, a greater than b, and a at most c");

/** specs/017: one part of a number is 2 to 20, as the service's PartSize has it. */
const EACH = [2, 20];
const badPart = (whole, parts) => {
  const each = whole / parts;
  return Number.isInteger(each) && each >= EACH[0] && each <= EACH[1] ? undefined : `one part must be a whole number within ${range(...EACH)}, but ${whole} in ${parts} equal parts gives ${whole}/${parts}`;
};
/** Bars where one part is a whole number of percent (specs/017 FR-002). */
const PERCENT_PARTS = [2, 4, 5, 10];
const divisor = (a, b) => (b === 0 ? a : divisor(b, a % b));
const within = (value, [min, max]) => value >= min && value <= max;

RELATIONS["fraction-of"] = {
  // specs/017: a/b of c, where c is b parts of the same size.
  derive({ a, b, c }) {
    return { coloured: [a, a], parts: [b, b], ...(Number.isInteger(c / b) ? { each: [c / b, c / b] } : {}) };
  },
  feasible({ coloured, parts, each }) {
    return RELATIONS["fraction-part"].feasible({ coloured, parts }) && (!each || each[0] <= each[1]);
  },
  infeasible(box) {
    return RELATIONS["fraction-part"].infeasible(box);
  },
  unsolvable({ a, b, c }) {
    return integers("a/b of c", { a, b, c }) ?? (a >= 1 && a < b ? undefined : `a/b of c needs a from 1 to b − 1, but a is ${a} and b is ${b}`) ?? undrawable(b) ?? badPart(c, b);
  },
};

RELATIONS["hundred-grid"] = {
  // specs/017: a of 100 squares. The grid always has b = 100.
  derive({ a }) {
    return { coloured: [a, a] };
  },
  feasible({ coloured }) {
    return !coloured || Math.max(1, coloured[0]) <= Math.min(99, coloured[1]);
  },
  infeasible(box) {
    return `no number of coloured squares within ${range(...box.coloured)} lies within 1 to 99`;
  },
  unsolvable({ a, b }) {
    return integers("a grid", { a, b }) ?? (a >= 1 && a <= 99 && b === 100 ? undefined : `a grid needs a from 1 to 99 and b 100, but a is ${a} and b is ${b}`);
  },
};

RELATIONS["fraction-percent"] = {
  // specs/017: a/b = ? %.
  derive({ a, b }) {
    return { coloured: [a, a], parts: [b, b] };
  },
  feasible({ coloured, parts }) {
    return !coloured || !parts || PERCENT_PARTS.some((b) => within(b, parts) && Math.max(1, coloured[0]) <= Math.min(b - 1, coloured[1]));
  },
  infeasible(box) {
    return `no number of coloured parts within ${range(...box.coloured)} is at least 1 and less than 2, 4, 5, or 10 parts within ${range(...box.parts)}`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a/b = ? %", { a, b });
    if (missing) return missing;
    if (!PERCENT_PARTS.includes(b)) return `a/b = ? % needs b to be 2, 4, 5, or 10, but b is ${b}`;
    return a >= 1 && a < b ? undefined : `a/b = ? % needs a from 1 to b − 1, but a is ${a} and b is ${b}`;
  },
};

RELATIONS["percent-of"] = {
  // specs/017: a % of b. The bar has the fewest parts that show a %, so 75 % is 3 of 4 parts.
  derive({ a, b }) {
    const shared = divisor(a, 100);
    const parts = 100 / shared;
    return { coloured: [a / shared, a / shared], parts: [parts, parts], ...(Number.isInteger(b / parts) ? { each: [b / parts, b / parts] } : {}) };
  },
  feasible({ coloured, parts, each }) {
    if (each && each[0] > each[1]) return false;
    // Ten parts at most, so every fraction in lowest terms can be tried.
    return !coloured || !parts || PERCENT_PARTS.some((b) => within(b, parts) && Array.from({ length: b - 1 }, (_, i) => i + 1).some((a) => within(a, coloured) && divisor(a, b) === 1));
  },
  infeasible(box) {
    return `no number of coloured parts within ${range(...box.coloured)} makes a fraction in lowest terms with 2, 4, 5, or 10 parts within ${range(...box.parts)}`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a % of b", { a, b });
    if (missing) return missing;
    const parts = 100 / divisor(a, 100);
    if (!(a >= 1 && a <= 99) || !PERCENT_PARTS.includes(parts)) return `a % of b needs a to be 10, 20, 25, 30, 40, 50, 60, 70, 75, 80, or 90, but a is ${a}`;
    return badPart(b, parts);
  },
};

/** specs/018: a rectangle a wide and b high. The representation's supports say how large it may be drawn. */
RELATIONS.rectangle = {
  derive({ a, b }) {
    return { width: [a, a], height: [b, b] };
  },
  feasible({ width, height }) {
    return [width, height].every((side) => !side || Math.max(1, side[0]) <= side[1]);
  },
  infeasible(box) {
    // Only the sides that fail, so a bound left out is reported as missing, not as a tooling error (PR 99 review).
    const failing = ["width", "height"].filter((name) => box[name] && Math.max(1, box[name][0]) > box[name][1]);
    return `no ${failing.map((name) => `${name} within ${range(...box[name])}`).join(" or ")} is at least 1`;
  },
  unsolvable({ a, b }) {
    return integers("a rectangle", { a, b }) ?? (a >= 1 && b >= 1 ? undefined : `a rectangle needs a and b of at least 1, but a is ${a} and b is ${b}`);
  },
};

/** specs/018: a rectangle a by b with a rectangle c by d cut from its top right corner, as the service's LShapeFigure has it. */
const L_MIN = 3;
const L_PAIRS = [["width", "cutWidth"], ["height", "cutHeight"]];
/** A cut from 1 to one less than its side, on a side of at least 3; a side or cut left out is reported elsewhere. */
const lFits = (side, cut) => !side || !cut || (Math.max(L_MIN, side[0]) <= side[1] && Math.max(1, cut[0]) <= Math.min(cut[1], side[1] - 1));
RELATIONS["l-shape"] = {
  derive({ a, b, c, d }) {
    return { width: [a, a], height: [b, b], ...(Number.isInteger(c) ? { cutWidth: [c, c] } : {}), ...(Number.isInteger(d) ? { cutHeight: [d, d] } : {}) };
  },
  feasible(box) {
    return L_PAIRS.every(([side, cut]) => lFits(box[side], box[cut]));
  },
  infeasible(box) {
    // Only the pairs that fail, so a bound left out is reported as missing, not as a tooling error (PR 99 review).
    return L_PAIRS.filter(([side, cut]) => !lFits(box[side], box[cut]))
      .map(([side, cut]) => `no L-shape has a ${side} of at least ${L_MIN} within ${range(...box[side])} and a ${cut} of at least 1 and less than it within ${range(...box[cut])}`)
      .join("; ");
  },
  unsolvable({ a, b, c, d }) {
    return integers("an L-shape", { a, b, c, d }) ?? (a >= L_MIN && b >= L_MIN && c >= 1 && c < a && d >= 1 && d < b
      ? undefined
      : `an L-shape needs a and b of at least ${L_MIN}, c from 1 to a − 1, and d from 1 to b − 1, but a, b, c, and d are ${a}, ${b}, ${c}, and ${d}`);
  },
};

/** specs/019: a power a^b of at most 1000, or a square number, whose base is the side of a square on a grid. */
const POWER_MAX = 1000;
const powerOf = (a, b) => a ** b;
/** The whole root from 1 to 10 of a square number, or undefined. */
const rootOf = (n) => [...Array(10).keys()].map((i) => i + 1).find((r) => r * r === n);
/**
 * Whether some whole number from 1 within the bounds, and at most `cap`, passes the test. The cap keeps the search small
 * whatever an author writes, since no larger number can pass (PR 100 review).
 */
const someIn = ([min, max], test, cap) => { for (let v = Math.max(min, 1); v <= Math.min(max, cap); v++) if (test(v)) return true; return false; };
/** No base above 31 has a square of at most 1000, and an exponent of 10 already passes it from base 2. */
const [BASE_CAP, EXPONENT_CAP] = [31, 10];
RELATIONS.power = {
  derive({ a, b }) {
    return { base: [a, a], exponent: [b, b], side: [a, a] };
  },
  complete(box) {
    return box.base ? { ...box, side: box.base } : box;
  },
  feasible({ base, exponent }) {
    return !base || !exponent || someIn(base, (a) => someIn(exponent, (b) => b >= 2 && powerOf(a, b) <= POWER_MAX, EXPONENT_CAP), BASE_CAP);
  },
  infeasible(box) {
    return `no base within ${range(...box.base)} has an exponent of at least 2 within ${range(...box.exponent)} with a power of at most ${POWER_MAX}`;
  },
  unsolvable({ a, b }) {
    return integers("a power", { a, b }) ?? (a >= 1 && b >= 2 && powerOf(a, b) <= POWER_MAX
      ? undefined
      : `a power needs a of at least 1 and b of at least 2, with a^b at most ${POWER_MAX}, but a is ${a} and b is ${b}`);
  },
};

/** specs/019: √a, with a the square of a root from 1 to 10, the side of a square on a grid, and b = 2. */
RELATIONS["square-root"] = {
  derive({ a }) {
    const root = rootOf(a);
    return root ? { root: [root, root], side: [root, root] } : {};
  },
  complete(box) {
    return box.root ? { ...box, side: box.root } : box;
  },
  feasible({ root }) {
    return !root || Math.max(1, root[0]) <= Math.min(10, root[1]);
  },
  infeasible(box) {
    return `no root within ${range(...box.root)} is from 1 to 10`;
  },
  unsolvable({ a, b }) {
    return integers("a square root", { a, b }) ?? (rootOf(a) && b === 2
      ? undefined
      : `a square root needs a that is the square of a whole number from 1 to 10, and b = 2, but a is ${a} and b is ${b}`);
  },
};

/** specs/019: a right triangle with whole sides of at most 30 and short sides of at least 3, as the service's RightTriangle has it. */
const TRIANGLE_MIN = 3;
const TRIANGLE_MAX = 30;
const wholeRoot = (n) => (n >= 0 && Number.isInteger(Math.sqrt(n)) ? Math.sqrt(n) : undefined);
const hypotenuseOf = (a, b) => {
  const c = a >= TRIANGLE_MIN && b >= TRIANGLE_MIN ? wholeRoot(a * a + b * b) : undefined;
  return c !== undefined && c <= TRIANGLE_MAX ? c : undefined;
};
const legOf = (a, c) => {
  const b = a >= TRIANGLE_MIN && c > a && c <= TRIANGLE_MAX ? wholeRoot(c * c - a * a) : undefined;
  return b !== undefined && b >= TRIANGLE_MIN ? b : undefined;
};
const triangle = (name, quantities, sideOf, what) => ({
  derive({ a, b }) {
    return { [quantities[0]]: [a, a], [quantities[1]]: [b, b] };
  },
  feasible(box) {
    const [p, q] = quantities.map((name) => box[name]);
    return !p || !q || someIn(p, (a) => someIn(q, (b) => sideOf(a, b) !== undefined, TRIANGLE_MAX), TRIANGLE_MAX);
  },
  infeasible(box) {
    return `no ${name} within ${range(...box[quantities[0]])} and ${range(...box[quantities[1]])} has ${what}`;
  },
  unsolvable({ a, b }) {
    return integers(`a right triangle`, { a, b }) ?? (sideOf(a, b) !== undefined ? undefined : `a right triangle with ${name} ${a} and ${b} has no ${what}`);
  },
});
RELATIONS["right-triangle"] = triangle("short sides", ["across", "up"], hypotenuseOf, `a whole hypotenuse of at most ${TRIANGLE_MAX}`);
RELATIONS["right-triangle-leg"] = triangle("short side and hypotenuse", ["across", "long"], legOf, `a whole other short side of at least ${TRIANGLE_MIN}`);

/** specs/020: a · b, as a groups of b or a rows of b squares. The representation's supports say how many may be drawn. */
RELATIONS.product = {
  derive({ a, b }) {
    return { groups: [a, a], size: [b, b] };
  },
  feasible({ groups, size }) {
    return [groups, size].every((factor) => !factor || Math.max(1, factor[0]) <= factor[1]);
  },
  infeasible(box) {
    const failing = ["groups", "size"].filter((name) => box[name] && Math.max(1, box[name][0]) > box[name][1]);
    return `no ${failing.map((name) => `${name} within ${range(...box[name])}`).join(" or ")} is at least 1`;
  },
  unsolvable({ a, b }) {
    return integers("a product", { a, b }) ?? (a >= 1 && b >= 1 ? undefined : `a product needs a and b of at least 1, but a is ${a} and b is ${b}`);
  },
};

/** specs/020: a : b with a whole answer, drawn as a : b rows of b squares. */
RELATIONS.quotient = {
  derive({ a, b }) {
    const box = { divisor: [b, b] };
    return b >= 1 && a % b === 0 ? { ...box, quotient: [a / b, a / b] } : box;
  },
  feasible({ divisor, quotient }) {
    return (!divisor || Math.max(2, divisor[0]) <= divisor[1]) && (!quotient || Math.max(1, quotient[0]) <= quotient[1]);
  },
  infeasible(box) {
    // Only the bounds that are there, and only those that fail: a missing one is reported on its own (PR 101 review).
    const least = { divisor: 2, quotient: 1 };
    const failing = ["divisor", "quotient"].filter((name) => box[name] && Math.max(least[name], box[name][0]) > box[name][1]);
    return `no ${failing.map((name) => `${name} within ${range(...box[name])} of at least ${least[name]}`).join(" or ")}`;
  },
  unsolvable({ a, b }) {
    return integers("a division", { a, b }) ?? (b >= 2 && a >= b && a % b === 0
      ? undefined
      : `a division needs a divisor b of at least 2 that divides a, with a whole answer of at least 1, but a is ${a} and b is ${b}`);
  },
};

/**
 * specs/021: a · b and a : b with a negative number. Every number lies within −10 to 10 and is not 0; a divisor is at
 * least 2 away from 0; and at least one number of the question is negative, or it is a question for specs/020.
 */
const SIGNED = 10;
const nonZero = ([min, max]) => [[min, Math.min(max, -1)], [Math.max(min, 1), max]].filter(([lo, hi]) => lo <= hi);
const signedBounds = (box, names) => names.filter((name) => box[name]).map((name) => `${name} within ${range(...box[name])}`).join(" and ");

RELATIONS["signed-product"] = {
  derive({ a, b }) {
    return { first: [a, a], second: [b, b] };
  },
  feasible({ first, second }) {
    if (!first || !second) return [first, second].every((f) => !f || nonZero(f).length > 0);
    // By intervals: some factor of each is not 0, and one of them can be negative.
    return nonZero(first).length > 0 && nonZero(second).length > 0 && (first[0] < 0 || second[0] < 0);
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["first", "second"])} give two factors other than 0 with at least one negative`;
  },
  unsolvable({ a, b }) {
    return integers("a product with negative numbers", { a, b }) ?? (a !== 0 && b !== 0 && (a < 0 || b < 0)
      ? undefined
      : `a product with negative numbers needs a and b other than 0, at least one negative, but a is ${a} and b is ${b}`);
  },
};

RELATIONS["signed-quotient"] = {
  derive({ a, b }) {
    const box = { divisor: [b, b] };
    return b !== 0 && a % b === 0 ? { ...box, quotient: [a / b, a / b] } : box;
  },
  feasible({ divisor, quotient }) {
    const divisors = divisor ? [[divisor[0], Math.min(divisor[1], -2)], [Math.max(divisor[0], 2), divisor[1]]].filter(([lo, hi]) => lo <= hi) : [[-1, 1]];
    if (divisors.length === 0 || (quotient && nonZero(quotient).length === 0)) return false;
    if (!divisor || !quotient) return true;
    // a = divisor · quotient is negative when their signs differ; with a positive a, the divisor must be negative.
    return divisor[0] <= -2 || quotient[0] < 0;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["divisor", "quotient"])} give a divisor at least 2 away from 0, an answer other than 0, and a negative number`;
  },
  unsolvable({ a, b }) {
    return integers("a division with negative numbers", { a, b }) ?? (Math.abs(b) >= 2 && a % b === 0 && a !== 0 && (a < 0 || b < 0)
      ? undefined
      : `a division with negative numbers needs a divisor b at least 2 away from 0 that divides a, an answer other than 0, and a negative number, but a is ${a} and b is ${b}`);
  },
};

/**
 * specs/022: a/b + c/d or a/b − c/d with different denominators. Both fractions are proper and in lowest terms, both denominators from 2 to
 * 12, the least common multiple of them at most 12, a sum at most one whole, and a difference above 0, as the service's
 * UnlikeFractions has it.
 */
const common = (b, d) => (b / divisor(b, d)) * d;
const pairable = (b, d) => b !== d && common(b, d) <= PARTS[1];
function unlikeRelation(form, difference) {
  return {
    derive({ b, d }) {
      return { ...(Number.isInteger(b) ? { first: [b, b] } : {}), ...(Number.isInteger(d) ? { second: [d, d] } : {}) };
    },
    feasible({ first, second }) {
      const [f, s] = [first ?? PARTS, second ?? PARTS];
      // At most 11 by 11 denominators, so the search is always short; any such pair has proper fractions that fit.
      for (let b = Math.max(PARTS[0], f[0]); b <= Math.min(PARTS[1], f[1]); b++) {
        for (let d = Math.max(PARTS[0], s[0]); d <= Math.min(PARTS[1], s[1]); d++) {
          if (pairable(b, d)) return true;
        }
      }
      return false;
    },
    infeasible(box) {
      return `no first within ${range(...(box.first ?? PARTS))} and second within ${range(...(box.second ?? PARTS))} are two different denominators from ${range(...PARTS)} with a common denominator of at most ${PARTS[1]}`;
    },
    unsolvable({ a, b, c, d }) {
      const missing = integers(form, { a, b, c, d });
      if (missing) return missing;
      if (!(a >= 1 && a < b && c >= 1 && c < d)) return `${form} needs two proper fractions, but they are ${a}/${b} and ${c}/${d}`;
      if (divisor(a, b) !== 1 || divisor(c, d) !== 1) return `${form} needs both fractions in lowest terms, but they are ${a}/${b} and ${c}/${d}`;
      if (!(b >= PARTS[0] && d >= PARTS[0] && pairable(b, d))) return `${form} needs two different denominators from ${range(...PARTS)} with a common denominator of at most ${PARTS[1]}, but b is ${b} and d is ${d}`;
      const parts = common(b, d);
      const [first, second] = [(a * parts) / b, (c * parts) / d];
      if (difference ? first <= second : first + second > parts) return `${form} needs ${difference ? "a difference above 0" : "a sum of at most 1"}, but ${a}/${b} ${difference ? "−" : "+"} ${c}/${d} is ${difference ? first - second : first + second}/${parts}`;
      return undefined;
    },
  };
}
/**
 * specs/059: a/b · c/d, both proper and in lowest terms, with denominators from 2 to 8, not both 2, since a half times a
 * half is right by chance when the denominators are added.
 */
const FACTOR_PARTS = [2, 8];
const FACTOR_TOPS = [1, FACTOR_PARTS[1] - 1];
const factorFraction = (top, bottom) => bottom >= FACTOR_PARTS[0] && bottom <= FACTOR_PARTS[1] && top >= 1 && top < bottom && divisor(top, bottom) === 1;
const productSupports = (a, b, c, d) => factorFraction(a, b) && factorFraction(c, d) && !(b === 2 && d === 2);
RELATIONS["fraction-product"] = {
  derive({ a, b, c, d }) {
    return { firstTop: [a, a], first: [b, b], secondTop: [c, c], second: [d, d] };
  },
  feasible({ firstTop = FACTOR_TOPS, first = FACTOR_PARTS, secondTop = FACTOR_TOPS, second = FACTOR_PARTS }) {
    const fractions = (tops, bottoms) => {
      const found = [];
      for (let q = Math.max(bottoms[0], FACTOR_PARTS[0]); q <= Math.min(bottoms[1], FACTOR_PARTS[1]); q++)
        for (let p = Math.max(tops[0], 1); p <= Math.min(tops[1], q - 1); p++) if (factorFraction(p, q)) found.push([p, q]);
      return found;
    };
    const others = fractions(secondTop, second);
    return fractions(firstTop, first).some(([a, b]) => others.some(([c, d]) => productSupports(a, b, c, d)));
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["firstTop", "first", "secondTop", "second"])} give two proper fractions in lowest terms with denominators from 2 to 8, not both 2`;
  },
  unsolvable({ a, b, c, d }) {
    const missing = integers("a/b · c/d", { a, b, c, d });
    if (missing) return missing;
    if (productSupports(a, b, c, d)) return undefined;
    return `a/b · c/d needs two proper fractions in lowest terms with denominators from 2 to 8, not both 2, but they are ${a}/${b} and ${c}/${d}`;
  },
};

/**
 * specs/060: a/b : c/d, two different fractions as in a/b · c/d above, with a common denominator of at most 24, and an
 * answer that is none of the numbers or fractions the help shows before its last step. "cuts" says how finely that
 * denominator cuts the two fractions' parts: 1 when the denominators are the same.
 */
const QUOTIENT_COMMON = 24;
const QUOTIENT_CUTS = [1, QUOTIENT_COMMON];
const quotientCuts = (b, d) => (commonDenominator(b, d) / b) * (commonDenominator(b, d) / d);
const commonDenominator = (b, d) => (b / divisor(b, d)) * d;
function quotientSupports(a, b, c, d) {
  if (!factorFraction(a, b) || !factorFraction(c, d) || (a === c && b === d)) return false;
  const parts = commonDenominator(b, d);
  if (parts > QUOTIENT_COMMON) return false;
  const [first, second] = [a * (parts / b), c * (parts / d)];
  return first % second === 0 ? ![a, b, c, d, parts, first, second].includes(first / second) : first * d !== second * c;
}
RELATIONS["fraction-quotient"] = {
  derive({ a, b, c, d }) {
    // Without a second denominator there is nothing to derive, and unsolvable names what is missing (PR 143 review).
    if (!isInteger(b) || !isInteger(d) || b < 1 || d < 1) return {};
    const cuts = quotientCuts(b, d);
    return { first: [b, b], second: [d, d], cuts: [cuts, cuts] };
  },
  feasible({ first = FACTOR_PARTS, second = FACTOR_PARTS, cuts = QUOTIENT_CUTS }) {
    for (let b = Math.max(first[0], FACTOR_PARTS[0]); b <= Math.min(first[1], FACTOR_PARTS[1]); b++)
      for (let d = Math.max(second[0], FACTOR_PARTS[0]); d <= Math.min(second[1], FACTOR_PARTS[1]); d++) {
        if (quotientCuts(b, d) < cuts[0] || quotientCuts(b, d) > cuts[1]) continue;
        for (let a = 1; a < b; a++) for (let c = 1; c < d; c++) if (quotientSupports(a, b, c, d)) return true;
      }
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["first", "second", "cuts"])} give two proper fractions to divide that the help can draw`;
  },
  unsolvable({ a, b, c, d }) {
    const missing = integers("a/b : c/d", { a, b, c, d });
    if (missing) return missing;
    if (quotientSupports(a, b, c, d)) return undefined;
    return `a/b : c/d needs two different proper fractions in lowest terms with denominators from 2 to 8, a common denominator of at most 24, and an answer the help does not show before its last step, but they are ${a}/${b} and ${c}/${d}`;
  },
};

/**
 * specs/061: a + b, two decimals as whole numbers of hundredths, 0.3 as 30, neither of them a whole number, with a sum below
 * 10. "firstPlaces" and "secondPlaces" say how many decimals each is written with: 1 for 0.3 and 2 for 0.25.
 */
const DECIMAL = { max: 998, sum: 999, pool: 4500 };
const DECIMAL_NUMBERS = [1, DECIMAL.max];
const DECIMAL_PLACES = [1, 2];
const decimalPlaces = (n) => (n % 10 === 0 ? 1 : 2);
const decimalSumSupports = (a, b) => [a, b].every((n) => isInteger(n) && n >= 1 && n <= DECIMAL.max && n % 100 !== 0) && a + b <= DECIMAL.sum;
const decimalPool = (supports, { first = DECIMAL_NUMBERS, second = DECIMAL_NUMBERS, firstPlaces = DECIMAL_PLACES, secondPlaces = DECIMAL_PLACES }) => {
  const within = (n, [lo, hi]) => decimalPlaces(n) >= lo && decimalPlaces(n) <= hi;
  let size = 0;
  for (let a = Math.max(first[0], 1); a <= Math.min(first[1], DECIMAL.max); a++) {
    if (!within(a, firstPlaces)) continue;
    for (let b = Math.max(second[0], 1); b <= Math.min(second[1], DECIMAL.max); b++)
      if (within(b, secondPlaces) && supports(a, b) && ++size > DECIMAL.pool) return size;
  }
  return size;
};
/** specs/062: a − b keeps to the same numbers; a is greater than b, and not twice as great, so b is never the answer. */
const decimalDifferenceSupports = (a, b) => [a, b].every((n) => isInteger(n) && n >= 1 && n <= DECIMAL.max && n % 100 !== 0) && a > b && a !== 2 * b;
const decimalRelation = (doing, supports, rule) => ({
  derive({ a, b }) {
    return { first: [a, a], second: [b, b], firstPlaces: [decimalPlaces(a), decimalPlaces(a)], secondPlaces: [decimalPlaces(b), decimalPlaces(b)] };
  },
  feasible(box) {
    const size = decimalPool(supports, box);
    return size > 0 && size <= DECIMAL.pool;
  },
  infeasible(box) {
    const names = ["first", "second", "firstPlaces", "secondPlaces"];
    if (decimalPool(supports, box) > DECIMAL.pool) return `${signedBounds(box, names)} give more than the ${DECIMAL.pool} questions on ${doing} decimals the service's seeds cover; narrow first or second`;
    return `no ${signedBounds(box, names)} give two decimals in hundredths, neither a whole number, with ${rule}`;
  },
  unsolvable({ a, b }) {
    const missing = integers(`a question on ${doing} decimals`, { a, b });
    if (missing) return missing;
    if (supports(a, b)) return undefined;
    return `a question on ${doing} decimals needs two numbers a and b in hundredths, from 1 to ${DECIMAL.max}, neither a whole number, with ${rule}, but they are ${a} and ${b}`;
  },
});
RELATIONS["decimal-sum"] = decimalRelation("adding", decimalSumSupports, `a sum of at most ${DECIMAL.sum}`);
RELATIONS["decimal-difference"] = decimalRelation("subtracting", decimalDifferenceSupports, "a greater than b and not twice as great");

/**
 * specs/063: a · b in hundredths, both tens from 0.2 to 5: a has one decimal, and b one, or none when "secondPlaces" is 0.
 * Neither is 1, and the sum is not also the product, as for 1.5 and 3. At most 2,200 questions.
 */
const DECIMAL_FACTORS = [20, 500];
const wholeHundredths = (n) => n % 100 === 0;
const decimalProductSupports = (a, b) =>
  [a, b].every((n) => isInteger(n) && n >= DECIMAL_FACTORS[0] && n <= DECIMAL_FACTORS[1] && n % 10 === 0) && !wholeHundredths(a) && b !== 100 && a * b !== (a + b) * 100;
const DECIMAL_PRODUCT_RULE = "both tens from 20 to 500, a not a whole number, b not 1, and a product that is not also their sum";
/** a and b in hundredths, both tens, with "secondPlaces" 0 when b is whole and 1 when it has tenths. */
const tenthsRelation = (doing, [firsts, seconds], supports, rule) => ({
  derive({ a, b }) {
    const places = wholeHundredths(b) ? 0 : 1;
    return { first: [a, a], second: [b, b], secondPlaces: [places, places] };
  },
  feasible({ first = firsts, second = seconds, secondPlaces = [0, 1] }) {
    for (let a = firsts[0]; a <= firsts[1]; a += 10) {
      if (a < first[0] || a > first[1]) continue;
      for (let b = seconds[0]; b <= seconds[1]; b += 10) {
        const places = wholeHundredths(b) ? 0 : 1;
        if (b >= second[0] && b <= second[1] && places >= secondPlaces[0] && places <= secondPlaces[1] && supports(a, b)) return true;
      }
    }
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["first", "second", "secondPlaces"])} give two numbers for ${doing} decimals in hundredths, ${rule}`;
  },
  unsolvable({ a, b }) {
    const missing = integers(`a question on ${doing} decimals`, { a, b });
    if (missing) return missing;
    if (supports(a, b)) return undefined;
    return `a question on ${doing} decimals needs two numbers a and b in hundredths, ${rule}, but they are ${a} and ${b}`;
  },
});
RELATIONS["decimal-product"] = tenthsRelation("multiplying", [DECIMAL_FACTORS, DECIMAL_FACTORS], decimalProductSupports, DECIMAL_PRODUCT_RULE);

/**
 * specs/064: a : b in hundredths, both tens. A whole b shares an a with tenths into parts of whole tenths; a b with tenths
 * goes a whole number of times into a. The answer is neither the number of tenths in b, which the help shows, nor a − b.
 */
const DECIMAL_DIVIDED = [40, 990];
const DECIMAL_DIVISORS = [20, 900];
const decimalQuotientSupports = (a, b) => {
  const within = (n, [lo, hi]) => isInteger(n) && n >= lo && n <= hi && n % 10 === 0;
  if (!within(a, DECIMAL_DIVIDED) || !within(b, DECIMAL_DIVISORS) || b === 100) return false;
  const whole = wholeHundredths(b);
  const by = whole ? b / 100 : b / 10;
  const count = a / 10 / by;
  return isInteger(count) && count >= 2 && (whole ? !wholeHundredths(a) : count !== by) && a - b !== (a * 100) / b;
};
RELATIONS["decimal-quotient"] = tenthsRelation(
  "dividing",
  [DECIMAL_DIVIDED, DECIMAL_DIVISORS],
  decimalQuotientSupports,
  "both tens, a from 40 to 990 and b from 20 to 900 but not 100, that divide evenly into at least 2 tenths when b is whole and a is not, or at least 2 times when b has tenths, with an answer that is neither the number of tenths in b nor a − b",
);

/** specs/065: a/b as a decimal, with parts that can be cut into tenths or hundredths, below 3 and not a whole number. */
const DECIMAL_PARTS = [2, 4, 5, 10, 20, 25, 50];
const FRACTION_WHOLES = 2;
const fractionDecimalSupports = (a, b) => isInteger(a) && DECIMAL_PARTS.includes(b) && a >= 1 && a < b * (FRACTION_WHOLES + 1) && a % b !== 0;
const placesOfParts = (b) => (10 % b === 0 ? 1 : 2);
const FRACTION_DECIMAL_RULE = "b to be 2, 4, 5, 10, 20, 25, or 50, and a below 3 · b and not a multiple of b";
RELATIONS["fraction-decimal"] = {
  derive({ a, b }) {
    const wholes = Math.floor(a / b);
    return { bottom: [b, b], top: [a, a], places: [placesOfParts(b), placesOfParts(b)], wholes: [wholes, wholes] };
  },
  feasible({ bottom = [2, 50], top = [1, 149], places = [1, 2], wholes = [0, FRACTION_WHOLES] }) {
    return DECIMAL_PARTS.some((b) => {
      if (!within(b, bottom) || !within(placesOfParts(b), places)) return false;
      for (let a = Math.max(1, top[0]); a <= Math.min(top[1], b * (FRACTION_WHOLES + 1)); a++) if (fractionDecimalSupports(a, b) && within(Math.floor(a / b), wholes)) return true;
      return false;
    });
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["bottom", "top", "places", "wholes"])} give a fraction to write as a decimal, with ${FRACTION_DECIMAL_RULE}`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on a fraction as a decimal", { a, b });
    if (missing) return missing;
    return fractionDecimalSupports(a, b) ? undefined : `a question on a fraction as a decimal needs ${FRACTION_DECIMAL_RULE}, but a is ${a} and b is ${b}`;
  },
};

/** specs/066: a decimal below 3 as a fraction, a tenths or hundredths whose last digit is not a zero. */
const decimalFractionSupports = (a, b) => isInteger(a) && (b === 10 || b === 100) && a >= 1 && a < b * (FRACTION_WHOLES + 1) && a % 10 !== 0;
const placesAfterPoint = (b) => (b === 10 ? 1 : 2);
const DECIMAL_FRACTION_RULE = "b to be 10 or 100, and a below 3 · b and not a multiple of 10";
RELATIONS["decimal-fraction"] = {
  derive({ a, b }) {
    const wholes = Math.floor(a / b);
    return { top: [a, a], places: [placesAfterPoint(b), placesAfterPoint(b)], wholes: [wholes, wholes] };
  },
  feasible({ top = [1, 299], places = [1, 2], wholes = [0, FRACTION_WHOLES] }) {
    return [10, 100].some((b) => {
      if (!within(placesAfterPoint(b), places)) return false;
      for (let a = Math.max(1, top[0]); a <= Math.min(top[1], b * (FRACTION_WHOLES + 1)); a++) if (decimalFractionSupports(a, b) && within(Math.floor(a / b), wholes)) return true;
      return false;
    });
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["top", "places", "wholes"])} give a decimal to write as a fraction, with ${DECIMAL_FRACTION_RULE}`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on a decimal as a fraction", { a, b });
    if (missing) return missing;
    return decimalFractionSupports(a, b) ? undefined : `a question on a decimal as a fraction needs ${DECIMAL_FRACTION_RULE}, but a is ${a} and b is ${b}`;
  },
};

/** specs/067: a decimal below 10 times 10 or 100, both in hundredths. */
const DECIMAL_SHIFTED = [1, 999];
const decimalShiftSupports = (a, b) => isInteger(a) && a >= DECIMAL_SHIFTED[0] && a <= DECIMAL_SHIFTED[1] && a % 100 !== 0 && (b === 1000 || b === 10000);
const decimalsOf = (a) => (a % 10 === 0 ? 1 : 2);
const DECIMAL_SHIFT_RULE = "a in hundredths, from 1 to 999 and not a whole number, and b to be 1000 or 10000, which is 10 or 100";
RELATIONS["decimal-shift"] = {
  derive({ a, b }) {
    const zeros = b === 1000 ? 1 : 2;
    return { first: [a, a], places: [decimalsOf(a), decimalsOf(a)], zeros: [zeros, zeros] };
  },
  feasible({ first = DECIMAL_SHIFTED, places = [1, 2], zeros = [1, 2] }) {
    if (!within(1, zeros) && !within(2, zeros)) return false;
    for (let a = Math.max(DECIMAL_SHIFTED[0], first[0]); a <= Math.min(DECIMAL_SHIFTED[1], first[1]); a++) if (a % 100 !== 0 && within(decimalsOf(a), places)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["first", "places", "zeros"])} give a decimal to multiply by 10 or 100, with ${DECIMAL_SHIFT_RULE}`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on a decimal times 10 or 100", { a, b });
    if (missing) return missing;
    return decimalShiftSupports(a, b) ? undefined : `a question on a decimal times 10 or 100 needs ${DECIMAL_SHIFT_RULE}, but a is ${a} and b is ${b}`;
  },
};

/** specs/068: a whole number divided by 10 or 100, or one with tenths by 10, in hundredths, with at most three digits and no zero last. */
const PLACE_DIVIDED = [10, 99900];
const placeQuotientSupports = (a, b) => {
  if (!isInteger(a) || a < PLACE_DIVIDED[0] || a > PLACE_DIVIDED[1] || a % 10 !== 0) return false;
  const digits = wholeHundredths(a) ? a / 100 : a / 10;
  return digits <= 999 && digits % 10 !== 0 && (b === 1000 || (b === 10000 && wholeHundredths(a)));
};
const PLACE_QUOTIENT_RULE = "a and b in hundredths: a number a of at most three digits, whole or with one decimal, whose last digit is not a zero, and b to be 1000 or 10000, which is 10 or 100, but only 10 when a has a decimal";
RELATIONS["place-quotient"] = {
  derive({ a, b }) {
    const zeros = b === 1000 ? 1 : 2;
    const places = wholeHundredths(a) ? 0 : 1;
    return { first: [a, a], places: [places, places], zeros: [zeros, zeros] };
  },
  feasible({ first = PLACE_DIVIDED, places = [0, 1], zeros = [1, 2] }) {
    return [1000, 10000].some((b, i) => {
      if (!within(i + 1, zeros)) return false;
      for (let a = Math.max(PLACE_DIVIDED[0], first[0]); a <= Math.min(PLACE_DIVIDED[1], first[1]); a++) if (placeQuotientSupports(a, b) && within(wholeHundredths(a) ? 0 : 1, places)) return true;
      return false;
    });
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["first", "places", "zeros"])} give a number to divide by 10 or 100, with ${PLACE_QUOTIENT_RULE}`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on dividing by 10 or 100", { a, b });
    if (missing) return missing;
    return placeQuotientSupports(a, b) ? undefined : `a question on dividing by 10 or 100 needs ${PLACE_QUOTIENT_RULE}; here a is ${a} and b is ${b}`;
  },
};

/** specs/069: a decimal of at most three digits rounded to the nearest tenth, 10, or whole number, 100, all in hundredths. */
const DECIMAL_ROUNDED = [11, 9990];
const decimalRoundSupports = (a, b) => isInteger(a) && (b === 10 || b === 100) && a > b && a <= DECIMAL_ROUNDED[1] && a % b !== 0 && (a <= 999 || a % 10 === 0);
const DECIMAL_ROUND_RULE = "a and b in hundredths: b to be 10, a tenth, or 100, a whole number, and a number a above b, with at most three digits and a decimal to round away";
RELATIONS["decimal-round"] = {
  derive({ a, b }) {
    const places = a % 10 === 0 ? 1 : 2;
    const kept = b === 10 ? 1 : 0;
    return { number: [a, a], places: [places, places], kept: [kept, kept] };
  },
  feasible({ number = DECIMAL_ROUNDED, places = [1, 2], kept = [0, 1] }) {
    return [100, 10].some((b, i) => {
      if (!within(i, kept)) return false;
      for (let a = Math.max(DECIMAL_ROUNDED[0], number[0]); a <= Math.min(DECIMAL_ROUNDED[1], number[1]); a++) if (decimalRoundSupports(a, b) && within(a % 10 === 0 ? 1 : 2, places)) return true;
      return false;
    });
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["number", "places", "kept"])} give a decimal to round, with ${DECIMAL_ROUND_RULE}`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on rounding a decimal", { a, b });
    if (missing) return missing;
    return decimalRoundSupports(a, b) ? undefined : `a question on rounding a decimal needs ${DECIMAL_ROUND_RULE}; here a is ${a} and b is ${b}`;
  },
};

/**
 * A relation whose parameters are the operands a, b, c, and d in order, few enough that every question can be tried (specs/077).
 * Where they are not, `parameters` gives them from a question (specs/078). `supports` takes the parameters; `asks` names a question, `gives` what the parameters cannot give, and `rule` what is asked.
 */
const triedRelation = ({ limits, supports, asks, gives, rule, parameters, operands, values = {} }) => {
  const names = Object.keys(limits);
  const letters = [..."abcd"].slice(0, operands ?? names.length); // as many numbers as parameters, unless a question has fewer (specs/094)
  const read = parameters ?? ((question) => letters.map((letter) => question[letter]));
  // How many questions the bounds give, counted no further than `most`.
  const count = (box, most, chosen = []) => {
    const i = chosen.length;
    if (i === names.length) return supports(...chosen) ? 1 : 0;
    const [low, high] = box[names[i]] ?? limits[names[i]];
    // Few values spread over a wide range, as the scales of maps, are listed instead of tried one by one (PR 165 review).
    const [first, last] = [Math.max(low, limits[names[i]][0]), Math.min(high, limits[names[i]][1])];
    const tried = values[names[i]]?.filter((n) => n >= low && n <= high) ?? Array.from({ length: Math.max(0, last - first + 1) }, (_, k) => first + k);
    let found = 0;
    for (const n of tried) if ((found += count(box, most - found, [...chosen, n])) >= most) return found;
    return found;
  };
  return {
    derive: (question) => Object.fromEntries(read(question).map((value, i) => [names[i], [value, value]])),
    feasible: (box) => seedsCover(count(box, SEEDS_TRIED + 1)),
    infeasible: (box) => count(box, 1) > 0
      ? `${signedBounds(box, names)} give more questions than the ${SEEDS_TRIED} seeds the service tries reach`
      : `no ${signedBounds(box, names)} give ${gives}, with ${rule}`,
    unsolvable(question) {
      const numbers = Object.fromEntries(letters.map((letter) => [letter, question[letter]]));
      const missing = integers(asks, numbers);
      if (missing) return missing;
      return supports(...read(numbers), numbers.a) ? undefined : `${asks} needs ${rule}; here ${letters.map((letter) => `${letter} is ${numbers[letter]}`).join(" and ")}`;
    },
  };
};

/** specs/077: the area of a circle. */
const CIRCLE_AREA = { length: [3, 30], given: [1, 2] };
RELATIONS["circle-area"] = triedRelation({ limits: CIRCLE_AREA, asks: "a question on the area of a circle", gives: "the area of a circle", rule: "an even diameter a, with b 1, from 6 to 30 cm and not 20, or a radius a, with b 2, from 3 to 19 cm and not 10", supports: (a, b) => (b === 1 && a >= 6 && a <= 30 && a % 2 === 0 && a !== 20) || (b === 2 && a >= 3 && a <= 19 && a !== 10) });

/** specs/078: the diameter or the radius of a circle from its circumference. */
const CIRCLE_DIAMETER = { diameter: [3, 30], asked: [1, 2] };
RELATIONS["circle-diameter"] = triedRelation({ limits: CIRCLE_DIAMETER, asks: "a question on a circle's diameter or radius", gives: "a circle's diameter or radius", rule: "a circumference a, in hundredths of a centimetre, of 3.14 times a whole diameter from 3 to 30 cm, with b 1 for the diameter, or b 2 for the radius of an even one from 6", parameters: ({ a, b }) => [a / 314, b], supports: (d, b) => isInteger(d) && d >= 3 && d <= 30 && (b === 1 || (b === 2 && d >= 6 && d % 2 === 0)) });

/** specs/080: whether a distance takes from 2 to 6 hours at a speed, in whole or half hours. */
const travelHalves = (a, b) => isInteger(a) && (2 * a) % b === 0 && 2 * a >= 4 * b && 2 * a <= 12 * b;

/** specs/079: whether a cylinder with this radius and height has slips that can be told from each other. */
const cylinderFits = (r, h) => r >= 3 && r <= 9 && isInteger(h) && h >= 2 && h <= 20 && h !== 10 && h !== r && 2 * h !== r;

/** specs/079: the volume of a cylinder. */
const CYLINDER_VOLUME = { length: [3, 18], height: [2, 20], given: [1, 2] };
RELATIONS["cylinder-volume"] = triedRelation({ limits: CYLINDER_VOLUME, asks: "a question on the volume of a cylinder", gives: "the volume of a cylinder", rule: "a radius a from 3 to 9 cm with c 2, or an even diameter a from 6 to 18 cm with c 1, and a height b from 2 to 20 cm that is not the radius, half of it, or 10", supports: (a, b, c) => isInteger(a) && (c === 2 || (c === 1 && a % 2 === 0)) && cylinderFits(c === 2 ? a : a / 2, b) });

/** specs/080: the time from a distance and a speed. */
const TRAVEL_TIME = { speed: [25, 120], halves: [1, 2] };
RELATIONS["travel-time"] = triedRelation({ limits: TRAVEL_TIME, asks: "a question on the time from a distance and a speed", gives: "a time of whole or half hours", rule: "a speed b in fives of km/h from 25 to 120, and a distance a in km that takes from 2 to 6 whole hours at that speed, or half an hour more than 2 to 5", parameters: ({ a, b }) => [b, a % b === 0 ? 1 : 2], supports: (b, halves, a) => isInteger(b) && b >= 25 && b <= 120 && b % 5 === 0 && (a === undefined ? halves === 1 || b % 2 === 0 : travelHalves(a, b)) });

/** specs/081: the speed from a distance and a time. */
const TRAVEL_SPEED = { speed: [25, 120], halves: [1, 2] };
RELATIONS["travel-speed"] = triedRelation({ limits: TRAVEL_SPEED, asks: "a question on the speed from a distance and a time", gives: "a speed for whole or half hours", rule: "a distance a in km and a time b in half hours, from 4 to 12, that give a speed in fives of km/h from 25 to 120", parameters: ({ a, b }) => [(2 * a) / b, b % 2 === 0 ? 1 : 2], supports: (speed, halves, a) => isInteger(speed) && speed >= 25 && speed <= 120 && speed % 5 === 0 && (a === undefined ? halves === 1 || speed % 2 === 0 : travelHalves(a, speed)) });

/** specs/082: a length from the scale of a map or a drawing. */
const MAP_SCALE = { paper: [3, 12], scale: [200, 500000], asked: [1, 2] };
const MAP_SCALES = { paper: [3, 6, 7, 8, 9, 11, 12], scale: [200, 500, 20000, 25000, 50000, 200000, 500000] };
RELATIONS["map-scale"] = triedRelation({ limits: MAP_SCALE, values: MAP_SCALES, asks: "a question on the scale of a map or a drawing", gives: "a length from a scale", rule: "a scale 1 : b with b 200, 500, 20000, 25000, 50000, 200000, or 500000, and a length of 3, 6, 7, 8, 9, 11, or 12 cm on paper: a is that length with c 1, and the real length in metres with c 2", parameters: ({ a, b, c }) => [c === 2 ? (100 * a) / b : a, b, c], supports: (paper, b, c) => MAP_SCALES.paper.includes(paper) && MAP_SCALES.scale.includes(b) && (c === 1 || c === 2) });

/** specs/083: the interest on an amount. */
const INTEREST_VALUES = { amount: [700, 800, 900, 1200, 1500, 2000, 2500, 3000, 4000, 5000, 6000], months: [3, 4, 6, 8, 9, 24, 36, 48, 60] };
const SIMPLE_INTEREST = { amount: [700, 6000], rate: [2, 8], months: [3, 60] };
RELATIONS["simple-interest"] = triedRelation({ limits: SIMPLE_INTEREST, values: INTEREST_VALUES, asks: "a question on the interest on an amount", gives: "the interest on an amount", rule: "an amount a of 700, 800, 900, 1200, 1500, 2000, 2500, 3000, 4000, 5000, or 6000 kr, a yearly rate b from 2 to 8, and a time c in months: 24, 36, 48, or 60; or, from 1200 kr, 3, 4, 6, 8, or 9, with b times c not 12 and an interest in whole kroner", parameters: ({ a, b, c }) => [a, b, c], supports: (a, b, c) => INTEREST_VALUES.amount.includes(a) && isInteger(b) && b >= 2 && b <= 8 && ([24, 36, 48, 60].includes(c) || (a >= 1200 && [3, 4, 6, 8, 9].includes(c) && b * c !== 12 && (a * b * c) % 1200 === 0)) });

/** specs/084: whether the numbers of two kinds of things (c is 1) or three have slips that can be told from each other. */
const combinationsFit = (a, b, c) => {
  if (![a, b, c].every(isInteger) || a < 2 || b < 2) return false;
  if (c === 1) return a <= 9 && b <= 9 && a + b !== a * b;
  if (a > 6 || b > 6 || c < 2 || c > 4) return false;
  const slips = [[a + b + c], [a, b, c], [a * b, a * c, b * c], [a * b + c, a * c + b, b * c + a], [2 * a * b * c], [a * b * c]].flatMap((values) => [...new Set(values)]);
  return new Set(slips).size === slips.length;
};

/** specs/084: the number of combinations. */
const COMBINATIONS = { first: [2, 9], second: [2, 9], third: [1, 4] };
RELATIONS["combinations"] = triedRelation({ limits: COMBINATIONS, asks: "a question on the number of combinations", gives: "a number of combinations", rule: "two numbers a and b from 2 to 9, not both 2, with c 1; or a and b from 2 to 6 and c from 2 to 4 where no usual slip gives the answer or the number of another slip", parameters: ({ a, b, c }) => [a, b, c], supports: combinationsFit });

/** specs/085: whether two powers of the same base have an exponent whose slips can be told from each other; c is negative to divide. */
const powerRuleFits = (a, b, c) => {
  const [x, second] = [b + c, Math.abs(c)];
  if (![a, b, c].every(isInteger) || a < 2 || a > 10 || b < 2 || b > 9 || second < 2 || c > 9 || c < -7 || x < 2 || x === a || a ** x > 999_999_999) return false;
  const slips = [c > 0 ? [b * second] : b % second === 0 ? [b / second] : [], c > 0 ? [b - second, second - b] : [b + second], [b, second], [a ** x], [x]].flatMap((values) => [...new Set(values.map((n) => n + 0))]);
  return new Set(slips).size === slips.length;
};

/** specs/085: the exponent when powers are multiplied or divided. */
const POWER_RULE = { base: [2, 10], first: [2, 9], second: [-7, 9] };
RELATIONS["power-rule"] = triedRelation({ limits: POWER_RULE, asks: "a question on the exponent when powers are multiplied or divided", gives: "powers to multiply or divide", rule: "a base a from 2 to 10, an exponent b from 2 to 9, and c from 2 to 9 to multiply or from -7 to -2 to divide, with an answer of at least 2 that is not the base, a power below a billion, and no usual slip that gives the answer or the number of another slip", supports: powerRuleFits });

/** specs/086: whether a tenths times 10 to the power of b is a number to write out, c = 1, or to find the exponent of, c = 2. */
const standardFormFits = (a, b, c) => [a, b, c].every(isInteger) && a >= 11 && a <= 99 && (c === 1 ? b >= 3 && b <= 6 : c === 2 && a !== 10 * b && ((b >= 3 && b <= 8) || (b >= -5 && b <= -3)));

/** specs/086: a number in standard form. */
const STANDARD_FORM = { tenths: [11, 99], exponent: [-5, 8], find: [1, 2] };
RELATIONS["standard-form"] = triedRelation({ limits: STANDARD_FORM, asks: "a question on a number in standard form", gives: "numbers in standard form", rule: "a number of tenths a from 11 to 99, an exponent b from 3 to 8 or from -5 to -3, and c, 1 to write the number out, with b from 3 to 6, or 2 to find the exponent, when it is not the number in front", supports: standardFormFits });

/** specs/087: whether the slips of collecting ax + b + cx can be told from each other and from the answer; c is negative to subtract. */
const likeTermsFit = (a, b, c) => {
  if (![a, b, c].every(isInteger) || a < 2 || a > 10 || b < 1 || b > 9 || c < -10 || c > 9 || Math.abs(c) < 2) return false;
  const x = a + c;
  if (Math.abs(x) < 2 || x === b) return false;
  const slips = [[a + b + c], c > 0 ? [a * c] : [a * c, -a * c], c > 0 ? [a, c] : [a, -a, c, -c], ...(c > 0 ? [] : [[a - c], [-x]]), [x]].flatMap((values) => [...new Set(values)]);
  return new Set(slips).size === slips.length;
};

/** specs/087: the number before x when like terms are collected. */
const LIKE_TERMS = { first: [2, 10], constant: [1, 9], last: [-10, 9] };
RELATIONS["like-terms"] = triedRelation({ limits: LIKE_TERMS, asks: "a question on the number before x when like terms are collected", gives: "like terms to collect", rule: "numbers a from 2 to 10 and c from 2 to 9 or from -10 to -2 before x, and a number b from 1 to 9, with an answer that is not b, not from -1 to 1, and not given by a usual slip, and no two slips that give the same number", supports: likeTermsFit });

/** specs/088: whether the slips of expanding a(bx + c) can be told from each other and from the answer; c is negative to subtract. */
const bracketsFit = (a, b, c) =>
  [a, b, c].every(isInteger) && ((a >= 2 && a <= 9) || (a >= -5 && a <= -2)) && b >= 1 && b <= 5 && Math.abs(c) >= 2 && Math.abs(c) <= 9 &&
  new Set([a * c, c, a + c, -a * c, a * b, a * b + a * c]).size === 6;

/** specs/088: the number without x when brackets are expanded. */
const EXPAND_BRACKETS = { factor: [-5, 9], coefficient: [1, 5], constant: [-9, 9] };
RELATIONS["expand-brackets"] = triedRelation({ limits: EXPAND_BRACKETS, asks: "a question on the number without x when brackets are expanded", gives: "brackets to expand", rule: "a number a from 2 to 9 or from -5 to -2 before the brackets, and in them a number b from 1 to 5 before x and a number c from 2 to 9 or from -9 to -2, with an answer that no usual slip gives, and no two slips that give the same number", supports: bracketsFit });

/** The greatest common factor of two whole numbers. */
const sharedFactor = (p, q) => (q === 0 ? p : sharedFactor(q, p % q));

/** specs/089: the largest number outside brackets in ax + b, and whether the question can be asked; b is negative to subtract. */
const outsideOf = (a, b) => sharedFactor(a, Math.abs(b));
const outsideFits = (a, b) => {
  if (![a, b].every(isInteger) || a < 2 || a > 60 || b === 0 || Math.abs(b) > 60) return false;
  const x = outsideOf(a, b);
  return x >= 2 && x <= 9 && [a / x, Math.abs(b) / x].every((left) => left >= 2 && left <= 9) && Math.abs(a + b) !== x;
};

/** specs/089: the largest number that can be taken outside brackets. */
const FACTOR_OUT = { factor: [2, 9], constant: [-60, 60] };
RELATIONS["factor-out"] = triedRelation({
  limits: FACTOR_OUT, asks: "a question on the largest number outside brackets", gives: "a number to take outside brackets", rule: "a number a before x and a number b without it, negative when it is subtracted, both up to 60, with a greatest common factor from 2 to 9 that leaves two numbers from 2 to 9 in the brackets, and that is not what the two numbers come to together",
  parameters: ({ a, b }) => [isInteger(a) && isInteger(b) ? outsideOf(a, b) : a, b],
  // A question gives a too; the parameters alone are met by any number before x.
  supports: (factor, b, a) => (a === undefined ? [2, 3, 4, 5, 6, 7, 8, 9].some((left) => outsideFits(factor * left, b) && outsideOf(factor * left, b) === factor) : outsideFits(a, b)),
});

/** specs/090: the growth factor of a change in percent. */
const GROWTH_FACTOR = { percent: [1, 99], direction: [1, 2] };
RELATIONS["growth-factor"] = triedRelation({ limits: GROWTH_FACTOR, asks: "a question on the growth factor of a change in percent", gives: "a change to find the growth factor of", rule: "a percent a from 1 to 99 and a direction b, 1 up or 2 down, and not 50 percent down", supports: (a, b) => isInteger(a) && a >= 1 && a <= 99 && (b === 1 || (b === 2 && a !== 50)) });

/** specs/091: an amount after several years of growth. */
const GROWTH_VALUES = { amount: [...Array.from({ length: 19 }, (_, i) => (i + 2) * 1000), ...Array.from({ length: 31 }, (_, i) => (i + 10) * 10000)] };
const supportsRepeatedGrowth = (a, b, c) =>
  GROWTH_VALUES.amount.includes(a) && (c === 2 || c === 3) && (a < 100000 ? [2, 3, 4, 5, 6, 8, 10, 15, 20] : [-5, -10, -15, -20]).includes(b) && (a * (100 + b) ** c) % 100 ** c === 0;
const REPEATED_GROWTH = { amount: [2000, 400000], rate: [-20, 20], years: [2, 3] };
RELATIONS["repeated-growth"] = triedRelation({ limits: REPEATED_GROWTH, values: GROWTH_VALUES, asks: "a question on an amount after several years of growth", gives: "an amount after several years of growth", rule: "an amount a of 2000 to 20000 in whole thousands that grows by b percent, 2, 3, 4, 5, 6, 8, 10, 15, or 20, or of 100000 to 400000 in whole ten thousands that falls, with b -5, -10, -15, or -20, for c years, 2 or 3, and with whole kroner after every year", supports: supportsRepeatedGrowth });

/** specs/092: whether ax + y = c and bx + y = d, or |b|x - y = d for a b below 0, can be asked: see EquationPair.cs. */
const equationPairFits = (a, b, c, d) => {
  if (![a, b, c, d].every(isInteger) || a < 1 || a > 5 || b < -4 || b > 4 || b === 0 || a - b < 2 || d < 1) return false;
  const [total, wrong] = b < 0 ? [c + d, c - d] : [c - d, c + d];
  const x = total / (a - b);
  const y = c - a * x;
  if (![x, y].every((n) => isInteger(n) && n >= 1 && n <= 12) || x === a - b) return false;
  const shared = (n, by) => (by !== 0 && n % by === 0 ? [n / by] : []);
  const slips = [[y], [total], [wrong, ...shared(wrong, a + b)], [...shared(c, a), ...shared(d, Math.abs(b))], [x]].flatMap((values) => [...new Set(values)].map((n) => n + 0));
  return new Set(slips).size === slips.length;
};

/** specs/092: x in two equations with two unknowns. */
const EQUATION_PAIR = { first: [1, 5], second: [-4, 4], total: [2, 72], secondTotal: [1, 60] };
RELATIONS["equation-pair"] = triedRelation({ limits: EQUATION_PAIR, asks: "a question on two equations with two unknowns", gives: "two equations with two unknowns", rule: "numbers a from 1 to 5 and b from -4 to 4 before x, not 0 and at least 2 apart, and totals c and d that give two different whole numbers x and y from 1 to 12, with x not a - b, and with no slip that gives the answer or the number of another slip", supports: equationPairFits });

/** specs/093: subtraction within 20. */
const TAKE_AWAY = { first: [2, 20], left: [1, 19] };
RELATIONS["take-away"] = triedRelation({ limits: TAKE_AWAY, parameters: ({ a, b }) => [a, a - b], asks: "a question on subtraction within 20", gives: "a subtraction within 20", rule: "a first number a from 2 to 20 and a number b from 1 to 9 to take away, with at least 1 left", supports: (first, left) => [first, left].every(isInteger) && first <= 20 && left >= 1 && first - left >= 1 && first - left <= 9 });

/** specs/094: adding two-digit numbers. */
const TWO_DIGIT_SUM = { first: [11, 89], ones: [2, 18], sum: [22, 178] };
RELATIONS["two-digit-sum"] = triedRelation({ limits: TWO_DIGIT_SUM, operands: 2, parameters: ({ a, b }) => [a, (a % 10) + (b % 10), a + b], asks: "a question on adding two-digit numbers", gives: "a sum of two two-digit numbers", rule: "two numbers a and b from 11 to 89, neither of them whole tens", supports: (first, ones, sum) => [first, sum - first].every((n) => isInteger(n) && n >= 11 && n <= 89 && n % 10 !== 0) && (first % 10) + ((sum - first) % 10) === ones });

/** specs/095: subtracting two-digit numbers. */
const TWO_DIGIT_DIFFERENCE = { first: [12, 140], missing: [0, 9], left: [1, 129] };
RELATIONS["two-digit-difference"] = triedRelation({ limits: TWO_DIGIT_DIFFERENCE, operands: 2, parameters: ({ a, b }) => [a, Math.max(0, (b % 10) - (a % 10)), a - b], asks: "a question on subtracting two-digit numbers", gives: "a subtraction of a two-digit number", rule: "a first number a up to 140 and a number b from 11 to 89, not whole tens, to take away, with at least 1 left", supports: (first, missing, left) => [first, left].every(isInteger) && first <= 140 && left >= 1 && first - left >= 11 && first - left <= 89 && (first - left) % 10 !== 0 && Math.max(0, ((first - left) % 10) - (first % 10)) === missing });

/** specs/096: multiplying two-digit numbers. */
const TWO_DIGIT_PRODUCT = { first: [11, 99], times: [2, 9], ones: [2, 81] };
RELATIONS["two-digit-product"] = triedRelation({ limits: TWO_DIGIT_PRODUCT, operands: 2, parameters: ({ a, b }) => [a, b, (a % 10) * b], asks: "a question on multiplying two-digit numbers", gives: "a two-digit number times a one-digit number", rule: "a number a from 11 to 99, not whole tens, and a number b from 2 to 9", supports: (first, times, ones) => [first, times].every(isInteger) && first >= 11 && first <= 99 && first % 10 !== 0 && times >= 2 && times <= 9 && (first % 10) * times === ones });

/** specs/097: division with a remainder. */
const DIVISION_REMAINDER = { by: [2, 9], times: [2, 49], rest: [1, 8] };
RELATIONS["division-remainder"] = triedRelation({ limits: DIVISION_REMAINDER, operands: 2, parameters: ({ a, b }) => [b, Math.floor(a / b), a % b], asks: "a question on division with a remainder", gives: "a division with a remainder", rule: "a number a up to 99 and a number b from 2 to 9 that goes into a at least twice, with a remainder that is not also the number of times", supports: (by, times, rest) => [by, times, rest].every(isInteger) && by >= 2 && by <= 9 && times >= 2 && rest >= 1 && rest < by && rest !== times && times * by + rest <= 99 });

/** specs/098: dividing larger numbers. */
const TWO_DIGIT_QUOTIENT = { whole: [22, 999], by: [2, 9], over: [0, 8] };
RELATIONS["two-digit-quotient"] = triedRelation({ limits: TWO_DIGIT_QUOTIENT, operands: 2, parameters: ({ a, b }) => [a, b, Math.floor(a / 10) % b], asks: "a question on dividing larger numbers", gives: "a larger number to divide", rule: "a number a up to 999 and a number b from 2 to 9 that goes into it from 11 to 99 times, and not a whole number of tens", supports: (whole, by, over) => [whole, by].every(isInteger) && by >= 2 && by <= 9 && whole % by === 0 && whole / by >= 11 && whole / by <= 99 && (whole / by) % 10 !== 0 && Math.floor(whole / 10) % by === over });

/** specs/099: whether two sides of the smaller of two similar triangles, and how many tenths as large the second is, make a question. */
const supportsSimilar = (side, other, change) => {
  const [large, longer] = [(side * Math.abs(change)) / 10, (other * Math.abs(change)) / 10];
  if (![side, other, change, large, longer].every(isInteger) || ![-50, -40, -30, -20, 15, 20, 30, 40, 50].includes(change)) return false;
  if (side === other || Math.min(side, other) < 2 || Math.max(side, other) > 20 || Math.max(large, longer) > 60) return false;
  const [a, b, c, x] = change > 0 ? [side, other, large, longer] : [large, longer, side, other];
  return x !== a && b !== c && x * 10 !== Math.abs(change);
};

/** specs/099: sides of similar triangles. */
const SIMILAR_TRIANGLES = { side: [2, 20], other: [2, 20], change: [-50, 50] };
RELATIONS["similar-triangles"] = triedRelation({ limits: SIMILAR_TRIANGLES, values: { change: [-50, -40, -30, -20, 15, 20, 30, 40, 50] }, parameters: ({ a, b, c }) => (c > a ? [a, b, (c * 10) / a] : [c, (b * c) / a, (a * -10) / c]), asks: "a question on sides of similar triangles", gives: "two similar triangles", rule: "sides a and b of one triangle and the side c of the other that matches a, where the smaller triangle has two different sides from 2 to 20 cm, the other has sides 1.5, 2, 3, 4, or 5 times as long and at most 60 cm, or the first is 2, 3, 4, or 5 times as large, and b, c, and the answer are different, and the answer is neither a nor the number of times", supports: supportsSimilar });

/** specs/100: multiplying two two-digit numbers. */
const LONG_PRODUCT = { first: [11, 99], second: [11, 99] };
RELATIONS["long-product"] = triedRelation({ limits: LONG_PRODUCT, asks: "a question on multiplying two two-digit numbers", gives: "two two-digit numbers", rule: "two numbers a and b from 11 to 99 that are not whole tens", supports: (first, second) => [first, second].every((n) => isInteger(n) && n >= 11 && n <= 99 && n % 10 !== 0) });

/** specs/101: whether a bag and a number of draws make a question. */
const supportsExpected = (red, blue, draws) =>
  [red, blue, draws].every(isInteger) && red !== blue && Math.min(red, blue) >= 2 && red + blue <= 20 && draws >= 20 && draws <= 300 && draws % 10 === 0 && draws % (red + blue) === 0 && draws >= 2 * (red + blue);

/** specs/101: expected numbers. */
const EXPECTED_COUNT = { red: [2, 18], blue: [2, 18], draws: [20, 300] };
RELATIONS["expected-count"] = triedRelation({ limits: EXPECTED_COUNT, values: { draws: Array.from({ length: 29 }, (_, i) => (i + 2) * 10) }, asks: "a question on expected numbers", gives: "a bag and a number of draws", rule: "different numbers a of red and b of blue balls, at least 2 of each and at most 20 in all, and a number c of draws, 20 to 300 in tens, that is at least twice the number of balls and can be divided by it", supports: supportsExpected });

/** specs/102: whether a number of sides and what is asked for or known make a question. */
const polygonFits = (sides, known) => {
  if (![sides, known].every(isInteger) || sides < 4 || sides > 12) return false;
  const last = (sides - 2) * 180 - known;
  return known === 0 || (known === 1 ? sides > 4 && 360 % sides === 0 : sides <= 8 && known % 5 === 0 && last >= 40 && last <= 170 && last * sides !== (sides - 2) * 180);
};

/** specs/102: the angles of a polygon. */
const POLYGON_ANGLES = { sides: [4, 12], known: [0, 1040] };
RELATIONS["polygon-angles"] = triedRelation({ limits: POLYGON_ANGLES, asks: "a question on the angles of a polygon", gives: "a polygon", rule: "4 to 12 sides a, with b 0; 5, 6, 8, 9, 10, or 12 sides with b 1; or 4 to 8 sides and in b what every angle but the last makes together, in fives, that leaves a last angle from 40 to 170 degrees that is not the mean of them all", supports: polygonFits });

/** specs/103: a speed in another unit. */
const SPEED_UNIT = { speed: [2, 144], direction: [1, 2] };
RELATIONS["speed-unit"] = triedRelation({ limits: SPEED_UNIT, asks: "a question on a speed in another unit", gives: "a speed", rule: "a whole number a from 2 to 50 of metres per second with b 1, or a multiple of 9 from 9 to 144 of kilometres per hour with b 2", supports: (a, b) => isInteger(a) && ((b === 1 && a >= 2 && a <= 50) || (b === 2 && a >= 9 && a <= 144 && a % 9 === 0)) });

/** specs/104: whether a slope and a constant make a line that crosses the x-axis at a whole number the topic asks for. */
const lineZeroFits = (a, b) => {
  if (![a, b].every(isInteger) || Math.abs(a) < 2 || Math.abs(a) > 6 || Math.abs(b) > 40 || b % a !== 0) return false;
  const size = Math.abs(b / a);
  return size >= 2 && size <= 9 && size !== Math.abs(a);
};

/** specs/104: where a line crosses the x-axis. */
const LINE_ZERO = { slope: [-6, 6], constant: [-40, 40] };
RELATIONS["line-zero"] = triedRelation({ limits: LINE_ZERO, asks: "a question on where a line crosses the x-axis", gives: "a line", rule: "a slope a from 2 to 6 or from -6 to -2, and a constant b from -40 to 40 that is a times a whole number from 2 to 9 or from -9 to -2, not as large as a itself", supports: lineZeroFits });

/** specs/106: the direction, the larger unit, the steps between the two, and how many of the larger there are, from a question. */
const areaUnitParameters = ({ a, b, c }) => {
  const [from, to] = [b, c].map((side) => [1, 10, 100, 1000].indexOf(side));
  if (from < 0 || to < 0) return [0, NaN, NaN, NaN];
  const steps = Math.abs(from - to);
  return [from > to ? 0 : 1, Math.max(from, to), steps, from > to ? a : a / 100 ** steps];
};

/** specs/106: an area in another unit. */
const AREA_UNIT = { direction: [0, 1], large: [1, 3], steps: [1, 2], amount: [2, 20] };
RELATIONS["area-unit"] = triedRelation({ limits: AREA_UNIT, operands: 3, parameters: areaUnitParameters, asks: "a question on an area in another unit", gives: "an area to change", rule: "an area a in the unit b, written in the unit c, each unit given by its side in millimetres, 1, 10, 100, or 1000, one or two steps apart, and from 2 to 20 of the larger unit, not 10", supports: (direction, large, steps, amount) => [direction, large, steps, amount].every(isInteger) && (direction === 0 || direction === 1) && large <= 3 && (steps === 1 || steps === 2) && large - steps >= 0 && amount >= 2 && amount <= 20 && amount !== 10 });

/** specs/107: whether a base and a height, and which kind of pyramid they are said to give, make a question. */
const supportsPyramid = (kind, length, width, height) =>
  [kind, length, width, height].every(isInteger) && width >= 2 && width <= length && length <= 10 && height >= 4 && height <= 12
  && (length * width * height) % 3 === 0 && (length * width * height) / 3 !== length + width + height
  && kind === (height % 3 !== 0 ? 2 : length === width ? 0 : 1);

/** specs/107: the volume of a pyramid. */
const PYRAMID_VOLUME = { kind: [0, 2], length: [2, 10], width: [2, 10], height: [4, 12] };
RELATIONS["pyramid-volume"] = triedRelation({ limits: PYRAMID_VOLUME, operands: 3, parameters: ({ a, b, c }) => [c % 3 !== 0 ? 2 : a === b ? 0 : 1, a, b, c], asks: "a question on the volume of a pyramid", gives: "a pyramid", rule: "a pyramid on a rectangle a long and b wide, from 2 to 10 cm with b no longer than a, and c high, from 4 to 12 cm, where 3 divides a · b · c and the volume is not the sum of the three lengths", supports: supportsPyramid });

/** specs/076: the circumference of a circle; `length` is its diameter when `given` is 1, and its radius when it is 2. */
const CIRCLE = { length: [3, 30], given: [1, 2] };
const CIRCLE_RULE = "a diameter a, with b 1, from 3 to 30 cm and not 4 or 8, or a radius a, with b 2, from 3 to 15 cm";
const circleSupports = (a, b) => isInteger(a) && a >= 3 && ((b === 1 && a <= 30 && a !== 4 && a !== 8) || (b === 2 && a <= 15));
RELATIONS["circle-circumference"] = {
  derive({ a, b }) {
    return { length: [a, a], given: [b, b] };
  },
  feasible({ length = CIRCLE.length, given = CIRCLE.given }) {
    return CIRCLE.given.some((b) => {
      if (!within(b, given)) return false;
      for (let a = Math.max(CIRCLE.length[0], length[0]); a <= Math.min(CIRCLE.length[1], length[1]); a++) if (circleSupports(a, b)) return true;
      return false;
    });
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["length", "given"])} give the circumference of a circle, with ${CIRCLE_RULE}`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on the circumference of a circle", { a, b });
    if (missing) return missing;
    return circleSupports(a, b) ? undefined : `a question on the circumference of a circle needs ${CIRCLE_RULE}; here a is ${a} and b is ${b}`;
  },
};

/** specs/070: a mixed number, a wholes and b/c, as one fraction. */
const MIXED = { wholes: [1, 5], bottom: [2, 10] };
const MIXED_RULE = "a from 1 to 5, c from 2 to 10, and b below c with no common factor with c";
const mixedSupports = (a, b, c) => [a, b, c].every(isInteger) && within(a, MIXED.wholes) && within(c, MIXED.bottom) && b >= 1 && b < c && sharedFactor(b, c) === 1;
RELATIONS["mixed-fraction"] = {
  derive({ a, c }) {
    return { wholes: [a, a], bottom: [c, c] };
  },
  // One part of any number of parts is a fraction in lowest terms.
  feasible({ wholes = MIXED.wholes, bottom = MIXED.bottom }) {
    return [[wholes, MIXED.wholes], [bottom, MIXED.bottom]].every(([given, all]) => Math.max(given[0], all[0]) <= Math.min(given[1], all[1]));
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["wholes", "bottom"])} give a mixed number to write as a fraction, with ${MIXED_RULE}`;
  },
  unsolvable({ a, b, c }) {
    const missing = integers("a question on a mixed number as a fraction", { a, b, c });
    if (missing) return missing;
    return mixedSupports(a, b, c) ? undefined : `a question on a mixed number as a fraction needs ${MIXED_RULE}, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/** specs/071: a fraction above 1, a/b, as a mixed number: the same numbers the other way. */
const TO_MIXED_RULE = "b from 2 to 10, and a from b + 1 to 6b - 1 with no common factor with b";
RELATIONS["fraction-mixed"] = {
  derive({ a, b }) {
    return b > 0 ? { wholes: [Math.floor(a / b), Math.floor(a / b)], bottom: [b, b] } : {};
  },
  feasible: RELATIONS["mixed-fraction"].feasible,
  infeasible(box) {
    return `no ${signedBounds(box, ["wholes", "bottom"])} give a fraction to write as a mixed number, with ${TO_MIXED_RULE}`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on a fraction as a mixed number", { a, b });
    if (missing) return missing;
    return b > 0 && mixedSupports(Math.floor(a / b), a % b, b) ? undefined : `a question on a fraction as a mixed number needs ${TO_MIXED_RULE}, but a is ${a} and b is ${b}`;
  },
};

/** specs/072: a fraction below 1, a/b, in lowest terms. */
const SIMPLIFY = { factor: [2, 12], bottom: [4, 36] };
const SIMPLIFY_RULE = "b up to 36, and a below b with a greatest common factor from 2 to 12";
RELATIONS["simplify-fraction"] = {
  derive({ a, b }) {
    if (![a, b].every((n) => isInteger(n) && n > 0)) return {};
    const factor = sharedFactor(a, b);
    return { factor: [factor, factor], bottom: [b, b] };
  },
  // A number of groups from 2 up has one group in lowest terms, so a multiple of the factor is all it takes.
  feasible({ factor = SIMPLIFY.factor, bottom = SIMPLIFY.bottom }) {
    for (let f = Math.max(factor[0], SIMPLIFY.factor[0]); f <= Math.min(factor[1], SIMPLIFY.factor[1]); f++)
      for (let b = 2 * f; b <= Math.min(bottom[1], SIMPLIFY.bottom[1]); b += f) if (b >= bottom[0]) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["factor", "bottom"])} give a fraction to simplify, with ${SIMPLIFY_RULE}`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on a fraction in lowest terms", { a, b });
    if (missing) return missing;
    return a >= 1 && a < b && b <= SIMPLIFY.bottom[1] && within(sharedFactor(a, b), SIMPLIFY.factor) ? undefined : `a question on a fraction in lowest terms needs ${SIMPLIFY_RULE}, but a is ${a} and b is ${b}`;
  },
};

/** specs/073: a whole number times a fraction, a · b/c. */
const TIMES = { times: [2, 6], top: [1, 9], bottom: [2, 10] };
const TIMES_RULE = "a from 2 to 6, c from 2 to 10, b below c with no common factor with c, a not a multiple of c, and not both a and b equal to 2";
const timesSupports = (a, b, c) => [a, b, c].every(isInteger) && within(a, TIMES.times) && within(c, TIMES.bottom) && b >= 1 && b < c && sharedFactor(b, c) === 1 && a % c !== 0 && !(a === 2 && b === 2);
RELATIONS["fraction-times"] = {
  derive({ a, b, c }) {
    return { times: [a, a], top: [b, b], bottom: [c, c] };
  },
  feasible({ times = TIMES.times, top = TIMES.top, bottom = TIMES.bottom }) {
    for (let a = Math.max(times[0], TIMES.times[0]); a <= Math.min(times[1], TIMES.times[1]); a++)
      for (let b = Math.max(top[0], TIMES.top[0]); b <= Math.min(top[1], TIMES.top[1]); b++)
        for (let c = Math.max(bottom[0], TIMES.bottom[0]); c <= Math.min(bottom[1], TIMES.bottom[1]); c++) if (timesSupports(a, b, c)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["times", "top", "bottom"])} give a whole number times a fraction, with ${TIMES_RULE}`;
  },
  unsolvable({ a, b, c }) {
    const missing = integers("a question on a whole number times a fraction", { a, b, c });
    if (missing) return missing;
    return timesSupports(a, b, c) ? undefined : `a question on a whole number times a fraction needs ${TIMES_RULE}, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/** specs/075: a whole number divided by a fraction, a : b/c; `rest` is 1 when the fraction does not fit a whole number of times. */
const FIT = { wholes: [2, 10], top: [1, 9], bottom: [2, 10], rest: [0, 1] };
const FIT_RULE = "a from 2 to 10, c from 2 to 10, b below c with no common factor with c, a and b not equal, and a times c at most 40";
const fitSupports = (a, b, c) => [a, b, c].every(isInteger) && within(a, FIT.wholes) && within(c, FIT.bottom) && b >= 1 && b < c && a !== b && a * c <= 40 && sharedFactor(b, c) === 1;
const fitRest = (a, b, c) => ((a * c) % b === 0 ? 0 : 1);
RELATIONS["whole-by-fraction"] = {
  derive({ a, b, c }) {
    if (![a, b, c].every((n) => isInteger(n) && n > 0)) return {};
    return { wholes: [a, a], top: [b, b], bottom: [c, c], rest: [fitRest(a, b, c), fitRest(a, b, c)] };
  },
  feasible({ wholes = FIT.wholes, top = FIT.top, bottom = FIT.bottom, rest = FIT.rest }) {
    for (let a = Math.max(wholes[0], FIT.wholes[0]); a <= Math.min(wholes[1], FIT.wholes[1]); a++)
      for (let b = Math.max(top[0], FIT.top[0]); b <= Math.min(top[1], FIT.top[1]); b++)
        for (let c = Math.max(bottom[0], FIT.bottom[0]); c <= Math.min(bottom[1], FIT.bottom[1]); c++) if (fitSupports(a, b, c) && within(fitRest(a, b, c), rest)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["wholes", "top", "bottom", "rest"])} give a whole number divided by a fraction, with ${FIT_RULE}`;
  },
  unsolvable({ a, b, c }) {
    const missing = integers("a question on a whole number divided by a fraction", { a, b, c });
    if (missing) return missing;
    return fitSupports(a, b, c) ? undefined : `a question on a whole number divided by a fraction needs ${FIT_RULE}, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/** specs/074: a fraction divided by a whole number, a/b : c; `cut` is 1 when c does not go into a, and each part is cut. */
const SHARE = { top: [1, 9], bottom: [2, 10], shares: [2, 5], cut: [0, 1] };
const SHARE_RULE = "b from 2 to 10, c from 2 to 5, a below b with no common factor with b, not both a equal to 4 and c equal to 2, and not both b and c equal to 2";
const shareSupports = (a, b, c) => [a, b, c].every(isInteger) && within(b, SHARE.bottom) && within(c, SHARE.shares) && a >= 1 && a < b && sharedFactor(a, b) === 1 && !(a === 4 && c === 2) && !(b === 2 && c === 2);
const shareCut = (a, c) => (a % c === 0 ? 0 : 1);
RELATIONS["fraction-share"] = {
  derive({ a, b, c }) {
    if (![a, b, c].every((n) => isInteger(n) && n > 0)) return {};
    return { top: [a, a], bottom: [b, b], shares: [c, c], cut: [shareCut(a, c), shareCut(a, c)] };
  },
  feasible({ top = SHARE.top, bottom = SHARE.bottom, shares = SHARE.shares, cut = SHARE.cut }) {
    for (let a = Math.max(top[0], SHARE.top[0]); a <= Math.min(top[1], SHARE.top[1]); a++)
      for (let b = Math.max(bottom[0], SHARE.bottom[0]); b <= Math.min(bottom[1], SHARE.bottom[1]); b++)
        for (let c = Math.max(shares[0], SHARE.shares[0]); c <= Math.min(shares[1], SHARE.shares[1]); c++) if (shareSupports(a, b, c) && within(shareCut(a, c), cut)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["top", "bottom", "shares", "cut"])} give a fraction divided by a whole number, with ${SHARE_RULE}`;
  },
  unsolvable({ a, b, c }) {
    const missing = integers("a question on a fraction divided by a whole number", { a, b, c });
    if (missing) return missing;
    return shareSupports(a, b, c) ? undefined : `a question on a fraction divided by a whole number needs ${SHARE_RULE}, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

RELATIONS["unlike-fraction-sum"] = unlikeRelation("a/b + c/d", false);
RELATIONS["unlike-fraction-difference"] = unlikeRelation("a/b − c/d", true);

/**
 * specs/018: how large the figure of each form may be, whatever its help: the service draws the question itself, and
 * refuses a figure larger than this (PR 99 review). A grid has at most 10 squares each way, a sketch sides of at most 20 cm.
 */
/**
 * specs/023: ax + c = b with negative numbers. a and x lie within −10 to 10 and are not 0, c lies within −20 to 20,
 * there is something to undo, and a negative number is in the equation or its answer, or it is a question for specs/011.
 */
const signedEquation = (a, c, x) => a !== 0 && x !== 0 && !(a === 1 && c === 0) && (a < 0 || c < 0 || x < 0 || a * x + c < 0);

RELATIONS["signed-equation"] = {
  derive({ a, b, c }) {
    const box = { factor: [a, a] };
    if (!Number.isInteger(c)) return box;
    box.addend = [c, c];
    if (a !== 0 && (b - c) % a === 0) box.unknown = [(b - c) / a, (b - c) / a];
    return box;
  },
  feasible({ factor = [-10, 10], addend = [-20, 20], unknown = [-10, 10] }, constraints = []) {
    // At most 21 · 41 · 21 questions: try them, within the domain even if the bounds leave it (that is reported apart).
    const within = ([min, max], limit) => [Math.max(min, -limit), Math.min(max, limit)];
    const [f, d, u] = [within(factor, 10), within(addend, 20), within(unknown, 10)];
    const twoOperations = constraints.includes("two-operations");
    for (let a = f[0]; a <= f[1]; a++)
      for (let c = d[0]; c <= d[1]; c++)
        for (let x = u[0]; x <= u[1]; x++) if (signedEquation(a, c, x) && (!twoOperations || (a !== 1 && c !== 0))) return true;
    return false;
  },
  infeasible(box, constraints = []) {
    const both = constraints.includes("two-operations") ? ", two operations to undo (a other than 1 and c other than 0)," : "";
    return `no ${signedBounds(box, ["factor", "addend", "unknown"])} give an equation with a and x other than 0, something to undo${both} and a negative number`;
  },
  unsolvable({ a, b, c }) {
    const missing = integers("an equation with negative numbers", { a, b, c });
    if (missing) return missing;
    const x = a !== 0 && (b - c) % a === 0 ? (b - c) / a : undefined;
    if (x !== undefined && Math.abs(a) <= 10 && Math.abs(c) <= 20 && Math.abs(x) <= 10 && signedEquation(a, c, x)) return undefined;
    return `an equation ax + c = b with negative numbers needs a from −10 to 10 and a whole x from −10 to 10, both other than 0, c from −20 to 20, something to undo, and a negative number, but a is ${a}, c is ${c}, and b is ${b}`;
  },
};

/**
 * specs/024: the order of operations, a + b · c, a − b · c, and (a + b) · c. a lies within 1 to 50, b within 1 to 10, and
 * c within 2 to 10; a − b · c is never below 0, and a + b in brackets is at most 10, so the product is from the times tables.
 * At most 50 · 10 · 9 questions, a pool the service covers within its seeds (PR 105 review).
 */
const ORDER_FORMS = { "plus-times": "a + b · c", "minus-times": "a − b · c", "brackets-times": "(a + b) · c" };
const orderSupports = (form, a, b, c) =>
  a >= 1 && a <= 50 && b >= 1 && b <= 10 && c >= 2 && c <= 10 && (form !== "minus-times" || a >= b * c) && (form !== "brackets-times" || a + b <= 10);
const orderNeeds = (form) =>
  `a from 1 to 50, b from 1 to 10, and c from 2 to 10${form === "minus-times" ? ", and a of at least b · c" : form === "brackets-times" ? ", and a + b of at most 10" : ""}`;
for (const [form, written] of Object.entries(ORDER_FORMS)) {
  RELATIONS[form] = {
    derive({ a, b, c }) {
      return { first: [a, a], second: [b, b], ...(Number.isInteger(c) ? { third: [c, c] } : {}) };
    },
    feasible({ first = [1, 50], second = [1, 10], third = [2, 10] }) {
      // At most 50 · 10 · 9 questions, within the domain even if the bounds leave it (that is reported apart).
      for (let a = Math.max(first[0], 1); a <= Math.min(first[1], 50); a++)
        for (let b = Math.max(second[0], 1); b <= Math.min(second[1], 10); b++)
          for (let c = Math.max(third[0], 2); c <= Math.min(third[1], 10); c++) if (orderSupports(form, a, b, c)) return true;
      return false;
    },
    infeasible(box) {
      return `no ${signedBounds(box, ["first", "second", "third"])} give ${written} with ${orderNeeds(form)}`;
    },
    unsolvable({ a, b, c }) {
      const missing = integers(`a question ${written}`, { a, b, c });
      if (missing) return missing;
      if (orderSupports(form, a, b, c)) return undefined;
      return `a question ${written} needs ${orderNeeds(form)}, but a is ${a}, b is ${b}, and c is ${c}`;
    },
  };
}

/**
 * specs/025: the greatest common factor of a and b, 2 ≤ a < b ≤ 60 with a common factor other than 1, and the least
 * common multiple of a and b, 2 ≤ a < b ≤ 12.
 */
const gcd = (a, b) => (b === 0 ? a : gcd(b, a % b));
const COMMON_FORMS = { "common-factor": ["the greatest common factor", 60], "common-multiple": ["the least common multiple", 12] };
const commonSupports = (form, a, b) => a >= 2 && a < b && b <= COMMON_FORMS[form][1] && (form !== "common-factor" || gcd(a, b) > 1);
const commonNeeds = (form) => `2 ≤ a < b ≤ ${COMMON_FORMS[form][1]}${form === "common-factor" ? " and a common factor other than 1" : ""}`;
for (const [form, [written, limit]] of Object.entries(COMMON_FORMS)) {
  RELATIONS[form] = {
    derive({ a, b }) {
      return { first: [a, a], second: [b, b] };
    },
    feasible({ first = [2, limit], second = [2, limit] }) {
      // At most 60 · 60 pairs, within the domain even if the bounds leave it (that is reported apart).
      for (let a = Math.max(first[0], 2); a <= Math.min(first[1], limit); a++)
        for (let b = Math.max(second[0], 2); b <= Math.min(second[1], limit); b++) if (commonSupports(form, a, b)) return true;
      return false;
    },
    infeasible(box) {
      return `no ${signedBounds(box, ["first", "second"])} give ${written} of a and b with ${commonNeeds(form)}`;
    },
    unsolvable({ a, b }) {
      const missing = integers(`${written} of a and b`, { a, b });
      if (missing) return missing;
      if (commonSupports(form, a, b)) return undefined;
      return `${written} of a and b needs ${commonNeeds(form)}, but a is ${a} and b is ${b}`;
    },
  };
}

/**
 * specs/026: a rounded to the nearest place b, ten or hundred (digits 1 or 2), with b < a ≤ 999 and a no multiple of b.
 * At most 2 · 999 questions.
 */
const roundSupports = (a, b) => (b === 10 || b === 100) && a > b && a <= 999 && a % b !== 0;
RELATIONS.round = {
  derive({ a, b }) {
    return { number: [a, a], ...(b === 10 ? { digits: [1, 1] } : b === 100 ? { digits: [2, 2] } : {}) };
  },
  feasible({ number = [11, 999], digits = [1, 2] }) {
    for (let d = Math.max(digits[0], 1); d <= Math.min(digits[1], 2); d++)
      for (let a = Math.max(number[0], 11); a <= Math.min(number[1], 999); a++) if (roundSupports(a, 10 ** d)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["number", "digits"])} give a number to round to the nearest ten or hundred, above the place, at most 999, and no multiple of it`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a rounding", { a, b });
    if (missing) return missing;
    if (roundSupports(a, b)) return undefined;
    return `a rounding needs a place b of 10 or 100 and a number a from b + 1 to 999 that is no multiple of b, but a is ${a} and b is ${b}`;
  },
};

/**
 * specs/027: what the digit c is worth in a, standing in the place b, 10, 100, or 1000 (digits 1 to 3): a ≤ 9999, and
 * the digit is not 0 and stands once in a.
 */
const placeDigit = (a, b) => Math.floor(a / b) % 10;
const placeSupports = (a, b) => {
  if (![10, 100, 1000].includes(b) || a < b || a > 9999) return false;
  const digit = placeDigit(a, b);
  return digit !== 0 && [...String(a)].filter((ch) => Number(ch) === digit).length === 1;
};
const PLACE_POOL_LIMIT = 4500;
const placePool = ({ number = [10, 9999], digits = [1, 3] }) => {
  let size = 0;
  for (let d = Math.max(digits[0], 1); d <= Math.min(digits[1], 3); d++)
    for (let a = Math.max(number[0], 10); a <= Math.min(number[1], 9999); a++) if (placeSupports(a, 10 ** d)) size++;
  return size;
};
RELATIONS["place-value"] = {
  derive({ a, b }) {
    const digits = { 10: 1, 100: 2, 1000: 3 }[b];
    return { number: [a, a], ...(digits ? { digits: [digits, digits] } : {}) };
  },
  // At least one question, and at most what the service's seeds cover: all four-digit numbers would be too many (PR 108 review).
  feasible(box) {
    const size = placePool(box);
    return size > 0 && size <= PLACE_POOL_LIMIT;
  },
  infeasible(box) {
    const size = placePool(box);
    if (size > PLACE_POOL_LIMIT) return `${signedBounds(box, ["number", "digits"])} give ${size} place value questions, more than the ${PLACE_POOL_LIMIT} the service's seeds cover; narrow number`;
    return `no ${signedBounds(box, ["number", "digits"])} give a number with a digit other than 0, standing once in it, in the place of tens, hundreds, or thousands`;
  },
  // A lesson's visual gives a and b alone; a fixed question gives the digit c too, which the service also requires.
  unsolvable({ a, b, c }, { fixed = false } = {}) {
    const missing = integers("a place value question", c === undefined && !fixed ? { a, b } : { a, b, c });
    if (missing) return missing;
    if (placeSupports(a, b) && (c === undefined || c === placeDigit(a, b))) return undefined;
    return `a place value question needs a place b of 10, 100, or 1000, a number a from b to 9999 whose digit in that place is not 0 and stands once in it, and that digit as c, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/**
 * specs/028: the length a in the unit b, written in the unit c. Units are millimetres: mm 1, cm 10, dm 100, m 1000, and
 * km 1000000, as 10 to the generator's exponents large and small. The units are 10, 100, or 1000 apart, the length is
 * whole in both, and from 2 to 1000 in the larger one, the generator's amount. direction 0 goes down to the smaller unit.
 */
const LENGTH_UNITS = { 0: 1, 1: 10, 2: 100, 3: 1000, 6: 1000000 };
const EXPONENTS = [0, 1, 2, 3, 6];
const isLengthUnit = (u) => Object.values(LENGTH_UNITS).includes(u);
const lengthSupports = (a, b, c) => {
  if (!Number.isInteger(a) || !isLengthUnit(b) || !isLengthUnit(c) || b === c || a < 1) return false;
  const factor = b > c ? b / c : c / b;
  if (factor > 1000) return false;
  // At least 2 of the larger unit: 1 m in cm is the fact the help and the lesson state (PR 109 review).
  const amount = b > c ? a : a / factor;
  return (b > c || a % factor === 0) && amount >= 2 && amount <= 1000;
};
const lengthPool = ({ direction = [0, 1], large = [0, 6], small = [0, 6], amount = [1, 1000] }, exponents = EXPONENTS) => {
  let size = 0;
  for (let d = Math.max(direction[0], 0); d <= Math.min(direction[1], 1); d++)
    // The units in use, not the authored range, so an oversized range is reported rather than walked (PR 109 review).
    for (const l of exponents.filter((e) => e >= large[0] && e <= large[1]))
      for (const s of exponents.filter((e) => e >= small[0] && e <= small[1])) {
        const [big, little] = [LENGTH_UNITS[l], LENGTH_UNITS[s]];
        if (big <= little) continue;
        for (let n = Math.max(amount[0], 2); n <= Math.min(amount[1], 1000); n++) {
          const a = d === 1 ? n * (big / little) : n;
          if (d === 1 ? lengthSupports(a, little, big) : lengthSupports(a, big, little)) size++;
        }
      }
  return size;
};
const LENGTH_POOL_LIMIT = 4500;
RELATIONS["length-unit"] = {
  derive({ a, b, c }) {
    const exponent = (u) => Number(Object.keys(LENGTH_UNITS).find((k) => LENGTH_UNITS[k] === u));
    if (!isLengthUnit(b) || !isLengthUnit(c) || b === c) return {};
    const down = b > c;
    const [big, little] = down ? [b, c] : [c, b];
    const amount = down ? a : a / (big / little);
    return { direction: [down ? 0 : 1, down ? 0 : 1], large: [exponent(big), exponent(big)], small: [exponent(little), exponent(little)], amount: [amount, amount] };
  },
  // At least one question, and no more than the service's seeds cover.
  feasible(box) {
    const size = lengthPool(box);
    return size > 0 && size <= LENGTH_POOL_LIMIT;
  },
  infeasible(box) {
    const names = ["direction", "large", "small", "amount"];
    const size = lengthPool(box);
    if (size > LENGTH_POOL_LIMIT) return `${signedBounds(box, names)} give ${size} questions on units of length, more than the ${LENGTH_POOL_LIMIT} the service's seeds cover; narrow amount`;
    return `no ${signedBounds(box, names)} give two units of length 10, 100, or 1000 apart, as exponents 0, 1, 2, 3, or 6, with large above small, and a length from 2 to 1000 in the larger unit`;
  },
  // A visual and a fixed question both give the three numbers.
  unsolvable({ a, b, c }) {
    const missing = integers("a question on units of length", { a, b, c });
    if (missing) return missing;
    if (lengthSupports(a, b, c)) return undefined;
    return `a question on units of length needs units b and c of 1, 10, 100, 1000, or 1000000 millimetres, 10, 100, or 1000 apart, and a length a that is whole in both and from 2 to 1000 in the larger, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/**
 * specs/029: the time a in the unit b, written in the unit c. Units are seconds: a second 1, a minute 60, an hour 3600,
 * and a day 86400. The two units stand next to each other, the generator's large (1 a minute, 2 an hour, 3 a day) over
 * the one below it, and the time is whole in both and from 2 to 100 in the larger, the generator's amount.
 */
const TIME_LADDER = [1, 60, 3600, 86400];
const timeSupports = (a, b, c) => {
  const [i, j] = [TIME_LADDER.indexOf(b), TIME_LADDER.indexOf(c)];
  if (!Number.isInteger(a) || i < 0 || j < 0 || Math.abs(i - j) !== 1 || a < 1) return false;
  const factor = b > c ? b / c : c / b;
  const amount = b > c ? a : a / factor;
  return (b > c || a % factor === 0) && amount >= 2 && amount <= 100;
};
const timePool = ({ direction = [0, 1], large = [1, 3], amount = [2, 100] }) => {
  let size = 0;
  for (let d = Math.max(direction[0], 0); d <= Math.min(direction[1], 1); d++)
    for (let l = Math.max(large[0], 1); l <= Math.min(large[1], 3); l++)
      for (let n = Math.max(amount[0], 2); n <= Math.min(amount[1], 100); n++) size++;
  return size;
};
RELATIONS["time-unit"] = {
  derive({ a, b, c }) {
    const [i, j] = [TIME_LADDER.indexOf(b), TIME_LADDER.indexOf(c)];
    if (i < 0 || j < 0 || Math.abs(i - j) !== 1) return {};
    const down = b > c;
    const large = Math.max(i, j);
    const amount = down ? a : a / (c / b);
    return { direction: [down ? 0 : 1, down ? 0 : 1], large: [large, large], amount: [amount, amount] };
  },
  feasible(box) {
    return timePool(box) > 0;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["direction", "large", "amount"])} give two units of time next to each other, large 1 to 3, with a time from 2 to 100 in the larger unit`;
  },
  // A visual and a fixed question both give the three numbers.
  unsolvable({ a, b, c }) {
    const missing = integers("a question on units of time", { a, b, c });
    if (missing) return missing;
    if (timeSupports(a, b, c)) return undefined;
    return `a question on units of time needs units b and c of 1, 60, 3600, or 86400 seconds, next to each other, and a time a that is whole in both and from 2 to 100 in the larger, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/**
 * specs/030: the volume a in the unit b, written in the unit c. Units are millilitres: ml 1, cl 10, dl 100, and l 1000,
 * as 10 to the generator's exponents large and small, 0 to 3: the length ladder from mm to m under other names.
 */
const isVolumeUnit = (u) => [1, 10, 100, 1000].includes(u);
const volumeBox = (box) => ({ ...box, large: [box.large?.[0] ?? 0, Math.min(box.large?.[1] ?? 3, 3)], small: [box.small?.[0] ?? 0, Math.min(box.small?.[1] ?? 3, 3)] });
RELATIONS["volume-unit"] = {
  derive(prompt) {
    return RELATIONS["length-unit"].derive(prompt);
  },
  feasible(box) {
    return RELATIONS["length-unit"].feasible(volumeBox(box));
  },
  infeasible(box) {
    const names = ["direction", "large", "small", "amount"];
    const size = lengthPool(volumeBox(box));
    if (size > LENGTH_POOL_LIMIT) return `${signedBounds(box, names)} give ${size} questions on units of volume, more than the ${LENGTH_POOL_LIMIT} the service's seeds cover; narrow amount`;
    return `no ${signedBounds(box, names)} give two units of volume 10, 100, or 1000 apart, as exponents 0 to 3, with large above small, and a volume from 2 to 1000 in the larger unit`;
  },
  // A visual and a fixed question both give the three numbers.
  unsolvable({ a, b, c }) {
    const missing = integers("a question on units of volume", { a, b, c });
    if (missing) return missing;
    if (isVolumeUnit(b) && isVolumeUnit(c) && lengthSupports(a, b, c)) return undefined;
    return `a question on units of volume needs units b and c of 1, 10, 100, or 1000 millilitres, and a volume a that is whole in both and from 2 to 1000 in the larger, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/**
 * specs/031: the mass a in the unit b, written in the unit c. Units are grams: g 1, hg 100, kg 1000, and t 1000000, as
 * 10 to the generator's exponents 0, 2, 3, and 6: the length ladder's mm, dm, m, and km under other names.
 */
const MASS_EXPONENTS = [0, 2, 3, 6];
const isMassUnit = (u) => [1, 100, 1000, 1000000].includes(u);
RELATIONS["mass-unit"] = {
  derive(prompt) {
    return RELATIONS["length-unit"].derive(prompt);
  },
  feasible(box) {
    const size = lengthPool(box, MASS_EXPONENTS);
    return size > 0 && size <= LENGTH_POOL_LIMIT;
  },
  infeasible(box) {
    const names = ["direction", "large", "small", "amount"];
    const size = lengthPool(box, MASS_EXPONENTS);
    if (size > LENGTH_POOL_LIMIT) return `${signedBounds(box, names)} give ${size} questions on units of mass, more than the ${LENGTH_POOL_LIMIT} the service's seeds cover; narrow amount`;
    return `no ${signedBounds(box, names)} give two units of mass 10, 100, or 1000 apart, as exponents 0, 2, 3, or 6, with large above small, and a mass from 2 to 1000 in the larger unit`;
  },
  // A visual and a fixed question both give the three numbers.
  unsolvable({ a, b, c }) {
    const missing = integers("a question on units of mass", { a, b, c });
    if (missing) return missing;
    if (isMassUnit(b) && isMassUnit(c) && lengthSupports(a, b, c)) return undefined;
    return `a question on units of mass needs units b and c of 1, 100, 1000, or 1000000 grams, 10, 100, or 1000 apart, and a mass a that is whole in both and from 2 to 1000 in the larger, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/**
 * specs/032: the missing angle of a figure c, 0 a line, 1 a triangle, or 2 a point, with the angles a and b given; a line
 * gives one angle, so its b is 0. The angles make 180, or 360 around a point, and every one, the missing one too, is at
 * least 30, so the figure has room for each size. The generator's angles are multiples of its step; a question two
 * steps both give counts once.
 */
const ANGLE_MIN = 30;
const ANGLE_POOL_LIMIT = 4500;
const angleTotal = (kind) => (kind === 2 ? 360 : 180);
const angleSupports = (a, b, kind) =>
  [0, 1, 2].includes(kind) && Number.isInteger(a) && Number.isInteger(b) && a >= ANGLE_MIN && (kind === 0 ? b === 0 : b >= ANGLE_MIN) && angleTotal(kind) - a - b >= ANGLE_MIN;
const anglePool = ({ kind = [0, 2], step = [1, 90], first = [30, 300], second = [0, 300] }) => {
  const seen = new Set();
  for (let k = Math.max(kind[0], 0); k <= Math.min(kind[1], 2); k++)
    for (let s = Math.max(step[0], 1); s <= Math.min(step[1], 90); s++)
      // Only the multiples of the step, and only angles that can be given, so an oversized range is counted, not walked.
      for (let a = Math.ceil(Math.max(first[0], ANGLE_MIN) / s) * s; a <= Math.min(first[1], 300); a += s)
        for (let b = Math.ceil(Math.max(second[0], 0) / s) * s; b <= Math.min(second[1], 300); b += s) {
          if (angleSupports(a, b, k)) seen.add(`${a} ${b} ${k}`);
          if (seen.size > ANGLE_POOL_LIMIT) return seen.size;
        }
  return seen.size;
};
RELATIONS["missing-angle"] = {
  derive({ a, b, c }) {
    return Number.isInteger(c) ? { kind: [c, c], step: [1, 1], first: [a, a], second: [b, b] } : { first: [a, a], second: [b, b] };
  },
  feasible(box) {
    const size = anglePool(box);
    return size > 0 && size <= ANGLE_POOL_LIMIT;
  },
  infeasible(box) {
    const names = ["kind", "step", "first", "second"];
    const size = anglePool(box);
    if (size > ANGLE_POOL_LIMIT) return `${signedBounds(box, names)} give more than the ${ANGLE_POOL_LIMIT} questions on angles the service's seeds cover; narrow first, second, or kind, or raise step`;
    return `no ${signedBounds(box, names)} give a figure, 0 a line, 1 a triangle, or 2 a point, with angles that are multiples of step, a line's second angle 0, and every angle, the missing one too, at least 30`;
  },
  // A visual and a fixed question both give the three numbers.
  unsolvable({ a, b, c }) {
    const missing = integers("a question on angles", { a, b, c });
    if (missing) return missing;
    if (angleSupports(a, b, c)) return undefined;
    return `a question on angles needs a figure c of 0 (a line), 1 (a triangle), or 2 (a point), an angle a, and an angle b of 0 on a line, every angle, the missing one too, at least 30, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/**
 * specs/033: the mean of three whole numbers a, b, and c, each from 1 to 1000, not all the same, whose sum 3 divides. The
 * generator's numbers are multiples of its step; a question two steps both give counts once.
 */
const MEAN_MAX = 1000;
const MEAN_POOL_LIMIT = 4500;
const meanSupports = (a, b, c) =>
  [a, b, c].every((n) => Number.isInteger(n) && n >= 1 && n <= MEAN_MAX) && !(a === b && b === c) && (a + b + c) % 3 === 0;
const meanPool = ({ step = [1, 100], first = [1, MEAN_MAX], second = [1, MEAN_MAX], third = [1, MEAN_MAX] }) => {
  const seen = new Set();
  const multiples = ([lo, hi], s) => {
    const out = [];
    for (let n = Math.ceil(Math.max(lo, 1) / s) * s; n <= Math.min(hi, MEAN_MAX); n += s) out.push(n);
    return out;
  };
  for (let s = Math.max(step[0], 1); s <= Math.min(step[1], 100); s++)
    for (const a of multiples(first, s))
      for (const b of multiples(second, s))
        for (const c of multiples(third, s)) {
          if (meanSupports(a, b, c)) seen.add(`${a} ${b} ${c}`);
          if (seen.size > MEAN_POOL_LIMIT) return seen.size;
        }
  return seen.size;
};
RELATIONS.mean = {
  derive({ a, b, c }) {
    return { step: [1, 1], first: [a, a], second: [b, b], third: [c, c] };
  },
  feasible(box) {
    const size = meanPool(box);
    return size > 0 && size <= MEAN_POOL_LIMIT;
  },
  infeasible(box) {
    const names = ["step", "first", "second", "third"];
    const size = meanPool(box);
    if (size > MEAN_POOL_LIMIT) return `${signedBounds(box, names)} give more than the ${MEAN_POOL_LIMIT} questions on the mean the service's seeds cover; narrow first, second, or third, or raise step`;
    return `no ${signedBounds(box, names)} give three numbers that are multiples of step, from 1 to 1000, not all the same, with a whole mean`;
  },
  // A visual and a fixed question both give the three numbers.
  unsolvable({ a, b, c }) {
    const missing = integers("a question on the mean", { a, b, c });
    if (missing) return missing;
    if (meanSupports(a, b, c)) return undefined;
    return `a question on the mean needs three numbers a, b, and c from 1 to 1000, not all the same, whose sum 3 divides, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/** specs/034: the volume of a box a long, b wide, and c high, each from 1 to 10 cm, more than one cube in all. */
const CUBOID_MAX = 10;
const cuboidSupports = (a, b, c) => [a, b, c].every((n) => Number.isInteger(n) && n >= 1 && n <= CUBOID_MAX) && a * b * c >= 2;
const cuboidBounded = (box) => ["length", "width", "height"].every((n) => box[n] && box[n][0] <= box[n][1]);
RELATIONS.cuboid = {
  derive({ a, b, c }) {
    return { length: [a, a], width: [b, b], height: [c, c] };
  },
  feasible(box) {
    if (!cuboidBounded(box)) return false;
    const lo = (n) => Math.max(box[n][0], 1);
    const hi = (n) => Math.min(box[n][1], CUBOID_MAX);
    if (["length", "width", "height"].some((n) => lo(n) > hi(n))) return false;
    return hi("length") * hi("width") * hi("height") >= 2;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["length", "width", "height"])} give a box with sides from 1 to 10 cm and more than one cube`;
  },
  // A visual and a fixed question both give the three sides.
  unsolvable({ a, b, c }) {
    const missing = integers("a question on a box's volume", { a, b, c });
    if (missing) return missing;
    if (cuboidSupports(a, b, c)) return undefined;
    return `a question on a box's volume needs a length a, a width b, and a height c from 1 to 10 cm, more than one cube in all, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/** specs/035: the surface area of the same boxes. */
RELATIONS["cuboid-surface"] = {
  ...RELATIONS.cuboid,
  unsolvable({ a, b, c }) {
    const missing = integers("a question on a box's surface area", { a, b, c });
    if (missing) return missing;
    if (cuboidSupports(a, b, c)) return undefined;
    return `a question on a box's surface area needs a length a, a width b, and a height c from 1 to 10 cm, more than one cube in all, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/** specs/036: the area of a triangle with base a from 2 to 12 cm and height b from 2 to 10 cm, whose product is even. */
const TRIANGLE_BASE = 12;
const TRIANGLE_HEIGHT = 10;
const triangleSupports = (a, b) => a >= 2 && a <= TRIANGLE_BASE && b >= 2 && b <= TRIANGLE_HEIGHT && (a * b) % 2 === 0;
RELATIONS["triangle-area"] = {
  derive({ a, b }) {
    return { base: [a, a], height: [b, b] };
  },
  feasible({ base = [2, TRIANGLE_BASE], height = [2, TRIANGLE_HEIGHT] }) {
    // At most 11 · 9 pairs, within the domain even if the bounds leave it (that is reported apart).
    for (let a = Math.max(base[0], 2); a <= Math.min(base[1], TRIANGLE_BASE); a++)
      for (let b = Math.max(height[0], 2); b <= Math.min(height[1], TRIANGLE_HEIGHT); b++) if (triangleSupports(a, b)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["base", "height"])} give a triangle with a base from 2 to 12 cm and a height from 2 to 10 cm whose product is even`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on a triangle's area", { a, b });
    if (missing) return missing;
    if (triangleSupports(a, b)) return undefined;
    return `a question on a triangle's area needs a base a from 2 to 12 cm and a height b from 2 to 10 cm whose product is even, but a is ${a} and b is ${b}`;
  },
};

/** specs/049: the area of a parallelogram with base a from 2 to 12 cm and height b from 2 to 10 cm. */
const PARALLELOGRAM_BASE = 12;
const PARALLELOGRAM_HEIGHT = 10;
const parallelogramSupports = (a, b) => a >= 2 && a <= PARALLELOGRAM_BASE && b >= 2 && b <= PARALLELOGRAM_HEIGHT;
RELATIONS["parallelogram-area"] = {
  derive({ a, b }) {
    return { base: [a, a], height: [b, b] };
  },
  feasible({ base = [2, PARALLELOGRAM_BASE], height = [2, PARALLELOGRAM_HEIGHT] }) {
    // Every base and height in the domain gives a parallelogram; bounds outside it are reported apart.
    return Math.max(base[0], 2) <= Math.min(base[1], PARALLELOGRAM_BASE) && Math.max(height[0], 2) <= Math.min(height[1], PARALLELOGRAM_HEIGHT);
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["base", "height"])} give a parallelogram with a base from 2 to 12 cm and a height from 2 to 10 cm`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on a parallelogram's area", { a, b });
    if (missing) return missing;
    if (parallelogramSupports(a, b)) return undefined;
    return `a question on a parallelogram's area needs a base a from 2 to 12 cm and a height b from 2 to 10 cm, but a is ${a} and b is ${b}`;
  },
};

/**
 * specs/050: the area of a trapezoid with a bottom a from 3 to 12 cm, a shorter top b from 1 cm, and a height c from 2
 * to 10 cm, with (a + b) · c even, and an area that is none of the numbers the help gives before its last step: a, b, c,
 * a + b, or where the top starts, (a − b) : 2 rounded down and at least 1. At most 10 · 11 · 9 questions.
 */
const TRAPEZOID_BOTTOM = 12;
const TRAPEZOID_HEIGHT = 10;
const trapezoidSupports = (a, b, c) => {
  if (![a, b, c].every(Number.isInteger) || a < 3 || a > TRAPEZOID_BOTTOM || b < 1 || b >= a || c < 2 || c > TRAPEZOID_HEIGHT || ((a + b) * c) % 2 !== 0) return false;
  const x = ((a + b) * c) / 2;
  return ![a, b, c, a + b, Math.max(1, Math.floor((a - b) / 2))].includes(x);
};
RELATIONS["trapezoid-area"] = {
  derive({ a, b, c }) {
    return { bottom: [a, a], top: [b, b], height: [c, c] };
  },
  feasible(box) {
    if (!["bottom", "top", "height"].every((n) => box[n] && box[n][0] <= box[n][1])) return false;
    for (let a = Math.max(box.bottom[0], 3); a <= Math.min(box.bottom[1], TRAPEZOID_BOTTOM); a++)
      for (let b = Math.max(box.top[0], 1); b <= Math.min(box.top[1], a - 1); b++)
        for (let c = Math.max(box.height[0], 2); c <= Math.min(box.height[1], TRAPEZOID_HEIGHT); c++) if (trapezoidSupports(a, b, c)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["bottom", "top", "height"])} give a trapezoid with a bottom from 3 to 12 cm, a shorter top, and a height from 2 to 10 cm whose area the help can show`;
  },
  // A visual and a fixed question both give the two parallel sides and the height.
  unsolvable({ a, b, c }) {
    const missing = integers("a question on a trapezoid's area", { a, b, c });
    if (missing) return missing;
    if (trapezoidSupports(a, b, c)) return undefined;
    return `a question on a trapezoid's area needs a bottom a from 3 to 12 cm, a shorter top b, and a height c from 2 to 10 cm, with (a + b) · c even and an area that is none of a, b, c, a + b, or where the top starts, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/**
 * specs/051: putting a number in an expression, the value of a · x + b when x = c, with a from 2 to 10, b from 1 to 50,
 * and c from 2 to 10. At most 9 · 50 · 9 questions.
 */
const SUBSTITUTION = { coefficient: 10, constant: 50, value: 10 };
const substitutionSupports = (a, b, c) =>
  [a, b, c].every(Number.isInteger) && a >= 2 && a <= SUBSTITUTION.coefficient && b >= 1 && b <= SUBSTITUTION.constant && c >= 2 && c <= SUBSTITUTION.value;
RELATIONS.substitution = {
  derive({ a, b, c }) {
    return { coefficient: [a, a], constant: [b, b], value: [c, c] };
  },
  feasible(box) {
    const limits = { coefficient: [2, SUBSTITUTION.coefficient], constant: [1, SUBSTITUTION.constant], value: [2, SUBSTITUTION.value] };
    return Object.entries(limits).every(([n, [lo, hi]]) => box[n] && Math.max(box[n][0], lo) <= Math.min(box[n][1], hi));
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["coefficient", "constant", "value"])} give an expression a · x + b with a from 2 to 10, b from 1 to 50, and x from 2 to 10`;
  },
  // A visual and a fixed question both give the coefficient, the constant, and the value of x.
  unsolvable({ a, b, c }) {
    const missing = integers("a question on putting a number in an expression", { a, b, c });
    if (missing) return missing;
    if (substitutionSupports(a, b, c)) return undefined;
    return `a question on putting a number in an expression needs a coefficient a from 2 to 10, a constant b from 1 to 50, and a value c of x from 2 to 10, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/**
 * specs/037: going through one. a things cost b kr, a from 2 to 10 and b : a a whole price from 1 to 50 kr; what do c
 * cost, c from 2 to 12 and not a. At most 9 · 50 · 11 questions.
 */
const RATE = { count: 10, price: 50, asked: 12 };
const rateSupports = (a, b, c) => a >= 2 && a <= RATE.count && b >= a && b % a === 0 && b / a <= RATE.price && c >= 2 && c <= RATE.asked && c !== a;
RELATIONS["unit-rate"] = {
  derive({ a, b, c }) {
    return { count: [a, a], ...(Number.isInteger(a) && a !== 0 && b % a === 0 ? { price: [b / a, b / a] } : {}), asked: [c, c] };
  },
  feasible({ count = [2, RATE.count], price = [1, RATE.price], asked = [2, RATE.asked] }) {
    for (let a = Math.max(count[0], 2); a <= Math.min(count[1], RATE.count); a++)
      for (let p = Math.max(price[0], 1); p <= Math.min(price[1], RATE.price); p++)
        for (let c = Math.max(asked[0], 2); c <= Math.min(asked[1], RATE.asked); c++) if (rateSupports(a, a * p, c)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["count", "price", "asked"])} give a number from 2 to 10 at a whole price from 1 to 50 kr each and another number from 2 to 12 to price`;
  },
  unsolvable({ a, b, c }) {
    const missing = integers("a question on going through one", { a, b, c });
    if (missing) return missing;
    if (rateSupports(a, b, c)) return undefined;
    return `a question on going through one needs a number a from 2 to 10, a price b that a divides into 1 to 50 kr each, and a number c from 2 to 12 other than a, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/**
 * specs/038: sharing in a ratio. c kr shared in the ratio a : b, with a and b different, from 1 to 7, and with no
 * common factor, and one part, c : (a + b), a whole number of kroner from 1 to 50.
 */
const RATIO = { share: 7, part: 50 };
const ratioSupports = (a, b, c) =>
  a >= 1 && a <= RATIO.share && b >= 1 && b <= RATIO.share && a !== b && gcd(a, b) === 1 && c >= a + b && c % (a + b) === 0 && c / (a + b) <= RATIO.part;
RELATIONS["ratio-share"] = {
  derive({ a, b, c }) {
    const parts = a + b;
    return { first: [a, a], second: [b, b], ...(Number.isInteger(parts) && parts !== 0 && c % parts === 0 ? { part: [c / parts, c / parts] } : {}) };
  },
  feasible({ first = [1, RATIO.share], second = [1, RATIO.share], part = [1, RATIO.part] }) {
    for (let a = Math.max(first[0], 1); a <= Math.min(first[1], RATIO.share); a++)
      for (let b = Math.max(second[0], 1); b <= Math.min(second[1], RATIO.share); b++)
        for (let p = Math.max(part[0], 1); p <= Math.min(part[1], RATIO.part); p++) if (ratioSupports(a, b, (a + b) * p)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["first", "second", "part"])} give a ratio of two different numbers from 1 to 7 with no common factor and a whole part from 1 to 50 kr`;
  },
  unsolvable({ a, b, c }) {
    const missing = integers("a question on sharing in a ratio", { a, b, c });
    if (missing) return missing;
    if (ratioSupports(a, b, c)) return undefined;
    return `a question on sharing in a ratio needs different numbers a and b from 1 to 7 with no common factor and a whole c that a + b divides into 1 to 50 kr a part, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/**
 * specs/039: a price cut by a percent. a kr in tens from 10 to 1000, cut by b % in tens from 10 to 90, or 25 or 75,
 * so that the cut, a · b : 100, is whole.
 */
const DISCOUNT = { price: 1000 };
const discountPercent = (b) => b >= 10 && b <= 90 && (b % 10 === 0 || b === 25 || b === 75);
const discountSupports = (a, b) =>
  a >= 10 && a <= DISCOUNT.price && a % 10 === 0 && discountPercent(b) && (a * b) % 100 === 0 && a - (a * b) / 100 !== b && a - (a * b) / 100 !== 100;
RELATIONS["discount"] = {
  derive({ a, b }) {
    return { price: [a, a], percent: [b, b] };
  },
  feasible({ price = [10, DISCOUNT.price], percent = [10, 90] }) {
    for (let a = Math.max(price[0], 10); a <= Math.min(price[1], DISCOUNT.price); a++)
      for (let b = Math.max(percent[0], 10); b <= Math.min(percent[1], 90); b++) if (discountSupports(a, b)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["price", "percent"])} give a price in tens of kroner and a percent in tens, or 25 or 75, that cut it by whole kroner to a price unlike the percent and 100`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on a price cut by a percent", { a, b });
    if (missing) return missing;
    if (discountSupports(a, b)) return undefined;
    return `a question on a price cut by a percent needs a price a in tens of kroner from 10 to 1000 and a percent b in tens from 10 to 90, or 25 or 75, that cut it by whole kroner to a price unlike b and 100, but a is ${a} and b is ${b}`;
  },
};

/**
 * specs/045: finding the percent. Of a whole b from 3 to 400, a part a from 2 below it that is a whole percent of it, whose
 * fraction in lowest terms has at most 25 parts, and whose percent differs from a, from b, and from that fraction's
 * numbers, which the working shows before its last step.
 */
const FIND_PERCENT = { whole: 400, parts: 25 };
const gcdOf = (a, b) => (b === 0 ? a : gcdOf(b, a % b));
const findPercentSupports = (a, b) => {
  if (!(b >= 3 && b <= FIND_PERCENT.whole && a >= 2 && a < b && (a * 100) % b === 0)) return false;
  const g = gcdOf(a, b);
  const [p, q, x] = [a / g, b / g, (a * 100) / b];
  return q <= FIND_PERCENT.parts && x !== a && x !== b && x !== p && x !== q;
};
RELATIONS["find-percent"] = {
  derive({ a, b }) {
    return { whole: [b, b], part: [a, a] };
  },
  feasible({ whole = [3, FIND_PERCENT.whole], part = [2, FIND_PERCENT.whole - 1] }) {
    for (let b = Math.max(whole[0], 3); b <= Math.min(whole[1], FIND_PERCENT.whole); b++)
      for (let a = Math.max(part[0], 2); a <= Math.min(part[1], b - 1); a++) if (findPercentSupports(a, b)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["whole", "part"])} give a part that is a whole percent of the whole, with at most 25 parts in lowest terms and a percent unlike the numbers the working shows first`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on finding the percent", { a, b });
    if (missing) return missing;
    if (findPercentSupports(a, b)) return undefined;
    return `a question on finding the percent needs a whole b from 3 to 400 and a part a from 2 below it that is a whole percent of it, with at most 25 parts in lowest terms and a percent unlike a, b, and the fraction's numbers, but a is ${a} and b is ${b}`;
  },
};

/**
 * specs/057: the probability of one draw. A bag holds a red and b blue balls, at least 2 of each and at most 20 together,
 * and one is drawn; the generator gives all the balls, total, and the red ones.
 */
const PROBABILITY = { least: 2, total: 20 };
const probabilitySupports = (a, b) => Number.isInteger(a) && Number.isInteger(b) && a >= PROBABILITY.least && b >= PROBABILITY.least && a + b <= PROBABILITY.total;
const someProbability = ({ total = [0, PROBABILITY.total], red = [0, PROBABILITY.total] }) => {
  for (let t = Math.max(total[0], 0); t <= Math.min(total[1], PROBABILITY.total); t++)
    for (let a = Math.max(red[0], 0); a <= Math.min(red[1], t); a++) if (probabilitySupports(a, t - a)) return true;
  return false;
};
RELATIONS["probability"] = {
  derive({ a, b }) {
    return { total: [a + b, a + b], red: [a, a] };
  },
  feasible: someProbability,
  infeasible(box) {
    return `no ${signedBounds(box, ["total", "red"])} give a bag with at least 2 red and 2 blue balls and at most 20 together`;
  },
  // A visual and a fixed question both give the red and the blue balls.
  unsolvable({ a, b }) {
    const missing = integers("a question on the probability of a draw", { a, b });
    if (missing) return missing;
    if (probabilitySupports(a, b)) return undefined;
    return `a question on the probability of a draw needs a red and b blue balls, at least 2 of each and at most 20 together, but a is ${a} and b is ${b}`;
  },
};

/**
 * specs/047: the percentage a price is cut by. Prices that are multiples of 10, an old price a from 20 to 1000 and a new
 * price b from 10 below it, whose cut d = a − b is a whole percent of a with at most 25 parts in lowest terms, p/q; and an
 * answer unlike a, b, d, p, q, one part's percent when the cut is more than one part, and 100, which the working shows
 * before its last step.
 */
const CUT_PERCENT = { price: 1000, parts: 25 };
const cutPercentSupports = (a, b) => {
  if (!(a >= 20 && a <= CUT_PERCENT.price && a % 10 === 0 && b >= 10 && b < a && b % 10 === 0)) return false;
  const d = a - b;
  if ((d * 100) % a !== 0) return false;
  const g = gcdOf(d, a);
  const [p, q, x] = [d / g, a / g, (d * 100) / a];
  if (q > CUT_PERCENT.parts) return false;
  return ![a, b, d, p, q, 100].includes(x) && (p === 1 || x !== 100 / q);
};
RELATIONS["cut-percent"] = {
  derive({ a, b }) {
    return { price: [a, a], now: [b, b] };
  },
  feasible({ price = [20, CUT_PERCENT.price], now = [10, CUT_PERCENT.price - 10] }) {
    for (let a = Math.max(price[0], 20); a <= Math.min(price[1], CUT_PERCENT.price); a++)
      for (let b = Math.max(now[0], 10); b <= Math.min(now[1], a - 1); b++) if (cutPercentSupports(a, b)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["price", "now"])} give two prices, multiples of 10, whose cut is a whole percent of the old price with at most 25 parts in lowest terms and an answer unlike the numbers the working shows first`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on the percentage a price is cut by", { a, b });
    if (missing) return missing;
    if (cutPercentSupports(a, b)) return undefined;
    return `a question on the percentage a price is cut by needs prices that are multiples of 10, an old price a from 20 to 1000 and a new price b from 10 below it, whose cut is a whole percent of a with at most 25 parts in lowest terms, unlike a, b, the cut, the fraction's numbers, one part's percent, and 100, but a is ${a} and b is ${b}`;
  },
};

/**
 * specs/048: the percentage a price is raised by. Prices that are multiples of 10, an old price a from 20 and a new price
 * b from 10 above it to below 2a and at most 1000, whose rise d = b − a is a whole percent of a with at most 25 parts in
 * lowest terms, p/q; and an answer unlike a, b, d, p, q, one part's percent when the rise is more than one part, and 100,
 * which the working shows before its last step.
 */
const RISE_PERCENT = { price: 1000, parts: 25 };
const risePercentSupports = (a, b) => {
  if (!(a >= 20 && a % 10 === 0 && b > a && b < 2 * a && b <= RISE_PERCENT.price && b % 10 === 0)) return false;
  const d = b - a;
  if ((d * 100) % a !== 0) return false;
  const g = gcdOf(d, a);
  const [p, q, x] = [d / g, a / g, (d * 100) / a];
  if (q > RISE_PERCENT.parts) return false;
  return ![a, b, d, p, q, 100].includes(x) && (p === 1 || x !== 100 / q);
};
RELATIONS["rise-percent"] = {
  derive({ a, b }) {
    return { price: [a, a], now: [b, b] };
  },
  feasible({ price = [20, RISE_PERCENT.price - 10], now = [30, RISE_PERCENT.price] }) {
    for (let a = Math.max(price[0], 20); a <= Math.min(price[1], RISE_PERCENT.price - 10); a++)
      for (let b = Math.max(now[0], a + 1); b <= Math.min(now[1], 2 * a - 1, RISE_PERCENT.price); b++) if (risePercentSupports(a, b)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["price", "now"])} give two prices, multiples of 10, whose rise is a whole percent of the old price with at most 25 parts in lowest terms and an answer unlike the numbers the working shows first`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on the percentage a price is raised by", { a, b });
    if (missing) return missing;
    if (risePercentSupports(a, b)) return undefined;
    return `a question on the percentage a price is raised by needs prices that are multiples of 10, an old price a from 20 and a new price b from 10 above it to below 2a and at most 1000, whose rise is a whole percent of a with at most 25 parts in lowest terms, unlike a, b, the rise, the fraction's numbers, one part's percent, and 100, but a is ${a} and b is ${b}`;
  },
};

/**
 * specs/046: the whole from a part and its percent. A percent b from 1 to 99 whose fraction in lowest terms has at most 25
 * parts, and a part a from 2 that makes a whole number of pupils up to 400, unlike a, b, the fraction's numbers, one
 * part, and 100, which the working shows before its last step.
 */
const PERCENT_WHOLE = { whole: 400, parts: 25 };
const percentWholeSupports = (a, b) => {
  if (!(b >= 1 && b <= 99 && a >= 2 && (a * 100) % b === 0)) return false;
  const g = gcdOf(b, 100);
  const [p, q, x] = [b / g, 100 / g, (a * 100) / b];
  if (x > PERCENT_WHOLE.whole || q > PERCENT_WHOLE.parts || a % p !== 0) return false;
  return ![a, b, p, q, a / p, 100].includes(x);
};
RELATIONS["percent-whole"] = {
  derive({ a, b }) {
    return { percent: [b, b], part: [a, a] };
  },
  feasible({ percent = [1, 99], part = [2, PERCENT_WHOLE.whole] }) {
    for (let b = Math.max(percent[0], 1); b <= Math.min(percent[1], 99); b++)
      for (let a = Math.max(part[0], 2); a <= Math.min(part[1], PERCENT_WHOLE.whole); a++) if (percentWholeSupports(a, b)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["percent", "part"])} give a part that is a whole percent of a whole number of pupils up to 400, with at most 25 parts in lowest terms and a whole unlike the numbers the working shows first`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on the whole from a percent", { a, b });
    if (missing) return missing;
    if (percentWholeSupports(a, b)) return undefined;
    return `a question on the whole from a percent needs a percent b from 1 to 99 with at most 25 parts in lowest terms and a part a from 2 that makes a whole number of pupils up to 400, unlike a, b, the fraction's numbers, one part, and 100, but a is ${a} and b is ${b}`;
  },
};

/**
 * specs/044: a price raised by a percent. A price in tens of kroner from 10 to 1000 and a percent in tens from 10 to
 * 100, or 25 or 75, that raise it by whole kroner to a new price unlike the percent and unlike 100.
 */
const MARKUP = { price: 1000 };
const markupPercent = (b) => b >= 10 && b <= 100 && (b % 10 === 0 || b === 25 || b === 75);
const markupSupports = (a, b) =>
  a >= 10 && a <= MARKUP.price && a % 10 === 0 && markupPercent(b) && (a * b) % 100 === 0 && a + (a * b) / 100 !== b && a + (a * b) / 100 !== 100;
RELATIONS["markup"] = {
  derive({ a, b }) {
    return { price: [a, a], percent: [b, b] };
  },
  feasible({ price = [10, MARKUP.price], percent = [10, 100] }) {
    for (let a = Math.max(price[0], 10); a <= Math.min(price[1], MARKUP.price); a++)
      for (let b = Math.max(percent[0], 10); b <= Math.min(percent[1], 100); b++) if (markupSupports(a, b)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["price", "percent"])} give a price in tens of kroner and a percent in tens, or 25 or 75, that raises it by a whole number of kroner`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on a price raised by a percent", { a, b });
    if (missing) return missing;
    if (markupSupports(a, b)) return undefined;
    return `a question on a price raised by a percent needs a price a in tens of kroner from 10 to 1000 and a percent b in tens from 10 to 100, or 25 or 75, that raise it by whole kroner to a price unlike b and 100, but a is ${a} and b is ${b}`;
  },
};

/**
 * specs/052: the distance from a speed and a time. A speed in fives of km/h from 20 to 120 and a time of 2 to 6 whole
 * hours; the distance is their product.
 */
const DISTANCE = { minSpeed: 20, speed: 120, hours: 6 };
const distanceSupports = (a, b) => a >= DISTANCE.minSpeed && a <= DISTANCE.speed && a % 5 === 0 && b >= 2 && b <= DISTANCE.hours;
RELATIONS["distance"] = {
  derive({ a, b }) {
    return { speed: [a, a], hours: [b, b] };
  },
  feasible({ speed = [DISTANCE.minSpeed, DISTANCE.speed], hours = [2, DISTANCE.hours] }) {
    for (let a = Math.max(speed[0], DISTANCE.minSpeed); a <= Math.min(speed[1], DISTANCE.speed); a++)
      for (let b = Math.max(hours[0], 2); b <= Math.min(hours[1], DISTANCE.hours); b++) if (distanceSupports(a, b)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["speed", "hours"])} give a speed in fives of km/h from 20 to 120 and a time of 2 to 6 whole hours`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on the distance from a speed and a time", { a, b });
    if (missing) return missing;
    if (distanceSupports(a, b)) return undefined;
    return `a question on the distance from a speed and a time needs a speed a in fives of km/h from 20 to 120 and a time b of 2 to 6 whole hours, but a is ${a} and b is ${b}`;
  },
};

/**
 * specs/053: the slope of the line through (a, b) and (c, d). Every coordinate from 0 to 10, the second point 2 to 5
 * to the right of the first, and a whole slope from -5 to 5, not 0, that is none of the coordinates or the run, so the
 * help's grid holds both points and no step before the last names the answer.
 */
const SLOPE = { coordinate: 10, run: [2, 5], slope: 5 };
const slopeSupports = (a, b, c, d) => {
  if (![a, b, c, d].every((n) => Number.isInteger(n) && n >= 0 && n <= SLOPE.coordinate)) return false;
  const [run, rise] = [c - a, d - b];
  if (run < SLOPE.run[0] || run > SLOPE.run[1] || rise % run !== 0) return false;
  const m = rise / run;
  return m !== 0 && Math.abs(m) <= SLOPE.slope && ![a, b, c, d, run].includes(m);
};
RELATIONS["slope"] = {
  derive({ a, b, c, d }) {
    return { x: [a, a], y: [b, b], run: [c - a, c - a], slope: [(d - b) / (c - a), (d - b) / (c - a)] };
  },
  feasible({ x = [0, SLOPE.coordinate], y = [0, SLOPE.coordinate], run = SLOPE.run, slope = [-SLOPE.slope, SLOPE.slope] }) {
    for (let a = Math.max(x[0], 0); a <= Math.min(x[1], SLOPE.coordinate); a++)
      for (let b = Math.max(y[0], 0); b <= Math.min(y[1], SLOPE.coordinate); b++)
        for (let r = Math.max(run[0], SLOPE.run[0]); r <= Math.min(run[1], SLOPE.run[1]); r++)
          for (let m = Math.max(slope[0], -SLOPE.slope); m <= Math.min(slope[1], SLOPE.slope); m++) if (slopeSupports(a, b, a + r, b + m * r)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["x", "y", "run", "slope"])} give two points on the grid from 0 to 10, the second 2 to 5 to the right, with a whole slope from -5 to 5, not 0, unlike the coordinates and the run`;
  },
  // A visual and a fixed question both give the two points.
  unsolvable({ a, b, c, d }) {
    const missing = integers("a question on the slope of a line through two points", { a, b, c, d });
    if (missing) return missing;
    if (slopeSupports(a, b, c, d)) return undefined;
    return `a question on the slope of a line through two points needs points (a, b) and (c, d) on the grid from 0 to 10, with c 2 to 5 more than a, and a whole slope from -5 to 5, not 0, unlike a, b, c, d, and c - a, but the points are (${a}, ${b}) and (${c}, ${d})`;
  },
};

/**
 * specs/055: the intercept of the line through (a, b) and (c, d), where it crosses the y axis. Every coordinate from 0
 * to 10, the first point at least 1 right of the y axis and the second 2 to 5 to the right of it, a whole slope from -5
 * to 5, not 0, and a whole intercept from 1 to 10, so the help's grid holds both points and the crossing; and the
 * intercept is none of the coordinates, the run, the rise, or the slope, so no step before the last names the answer.
 */
const INTERCEPT = { coordinate: 10, run: [2, 5], slope: 5 };
const interceptSupports = (a, b, c, d) => {
  if (![a, b, c, d].every((n) => Number.isInteger(n) && n >= 0 && n <= INTERCEPT.coordinate) || a < 1) return false;
  const [run, rise] = [c - a, d - b];
  if (run < INTERCEPT.run[0] || run > INTERCEPT.run[1] || rise % run !== 0) return false;
  const m = rise / run;
  if (m === 0 || Math.abs(m) > INTERCEPT.slope) return false;
  const n = b - m * a;
  return n >= 1 && n <= INTERCEPT.coordinate && ![a, b, c, d, run, rise, m].includes(n);
};
RELATIONS["intercept"] = {
  derive({ a, b, c, d }) {
    const m = (d - b) / (c - a);
    return { x: [a, a], run: [c - a, c - a], slope: [m, m], intercept: [b - m * a, b - m * a] };
  },
  feasible({ x = [1, INTERCEPT.coordinate], run = INTERCEPT.run, slope = [-INTERCEPT.slope, INTERCEPT.slope], intercept = [1, INTERCEPT.coordinate] }) {
    for (let a = Math.max(x[0], 1); a <= Math.min(x[1], INTERCEPT.coordinate); a++)
      for (let r = Math.max(run[0], INTERCEPT.run[0]); r <= Math.min(run[1], INTERCEPT.run[1]); r++)
        for (let m = Math.max(slope[0], -INTERCEPT.slope); m <= Math.min(slope[1], INTERCEPT.slope); m++)
          for (let n = Math.max(intercept[0], 1); n <= Math.min(intercept[1], INTERCEPT.coordinate); n++)
            if (interceptSupports(a, n + m * a, a + r, n + m * (a + r))) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["x", "run", "slope", "intercept"])} give two points on the grid from 0 to 10, the first right of the y axis and the second 2 to 5 to the right of it, with a whole slope from -5 to 5, not 0, and a whole intercept from 1 to 10 unlike the coordinates, the run, the rise, and the slope`;
  },
  // A visual and a fixed question both give the two points.
  unsolvable({ a, b, c, d }) {
    const missing = integers("a question on where a line crosses the y axis", { a, b, c, d });
    if (missing) return missing;
    if (interceptSupports(a, b, c, d)) return undefined;
    return `a question on where a line crosses the y axis needs points (a, b) and (c, d) on the grid from 0 to 10, with a at least 1 and c 2 to 5 more than a, a whole slope from -5 to 5, not 0, and a whole intercept from 1 to 10, unlike a, b, c, d, c - a, d - b, and the slope, but the points are (${a}, ${b}) and (${c}, ${d})`;
  },
};

/**
 * specs/054: the range of four different whole numbers a, b, c, and d, each from -20 to 100, the largest less the
 * smallest, which is none of the four, so the help's number line never names it before its last step. The generator's
 * numbers are multiples of its step; a question two steps both give counts once, as for the mean.
 */
const RANGE = { min: -20, max: 100, step: 50, pool: 4500 };
const rangeSupports = (a, b, c, d) => {
  const numbers = [a, b, c, d];
  if (!numbers.every((n) => Number.isInteger(n) && n >= RANGE.min && n <= RANGE.max) || new Set(numbers).size !== 4) return false;
  return !numbers.includes(Math.max(...numbers) - Math.min(...numbers));
};
const rangePool = ({ step = [1, RANGE.step], first = [RANGE.min, RANGE.max], second = [RANGE.min, RANGE.max], third = [RANGE.min, RANGE.max], fourth = [RANGE.min, RANGE.max] }) => {
  const seen = new Set();
  const multiples = ([lo, hi], s) => {
    const out = [];
    for (let n = Math.ceil(Math.max(lo, RANGE.min) / s) * s; n <= Math.min(hi, RANGE.max); n += s) out.push(n);
    return out;
  };
  for (let s = Math.max(step[0], 1); s <= Math.min(step[1], RANGE.step); s++)
    for (const a of multiples(first, s))
      for (const b of multiples(second, s))
        for (const c of multiples(third, s))
          for (const d of multiples(fourth, s)) {
            if (rangeSupports(a, b, c, d)) seen.add(`${a} ${b} ${c} ${d}`);
            if (seen.size > RANGE.pool) return seen.size;
          }
  return seen.size;
};
RELATIONS["range"] = {
  derive({ a, b, c, d }) {
    return { step: [1, 1], first: [a, a], second: [b, b], third: [c, c], fourth: [d, d] };
  },
  feasible(box) {
    const size = rangePool(box);
    return size > 0 && size <= RANGE.pool;
  },
  infeasible(box) {
    const names = ["step", "first", "second", "third", "fourth"];
    if (rangePool(box) > RANGE.pool) return `${signedBounds(box, names)} give more than the ${RANGE.pool} questions on the range the service's seeds cover; narrow first, second, third, or fourth, or raise step`;
    return `no ${signedBounds(box, names)} give four different numbers that are multiples of step, from -20 to 100, whose range is none of them`;
  },
  // A visual and a fixed question both give the four numbers.
  unsolvable({ a, b, c, d }) {
    const missing = integers("a question on the range", { a, b, c, d });
    if (missing) return missing;
    if (rangeSupports(a, b, c, d)) return undefined;
    return `a question on the range needs four different whole numbers a, b, c, and d from -20 to 100 whose range, the largest less the smallest, is none of them, but they are ${a}, ${b}, ${c}, and ${d}`;
  },
};

/**
 * specs/058: a term of a sequence. The terms a, b, and c change by the same amount each time, and the question asks for term
 * number d; the answer is above 3, is none of the numbers shown before the last step, and is never the change times a number
 * of steps, so leaving out the first term is never right by chance.
 */
const SEQUENCE = { first: 200, change: [2, 10], position: [5, 20], given: 3, pool: 4500 };
const sequenceSupports = (a, b, c, d) => {
  if (![a, b, c, d].every(Number.isInteger) || a < 1 || a > SEQUENCE.first || b < 1 || c < 1 || c - b !== b - a) return false;
  const size = Math.abs(b - a);
  if (size < SEQUENCE.change[0] || size > SEQUENCE.change[1] || d < SEQUENCE.position[0] || d > SEQUENCE.position[1]) return false;
  const x = a + (d - 1) * (b - a);
  return x > SEQUENCE.given && ![d, d - 1, size, size * (d - 1), size * d].includes(x);
};
/** How many questions the bounds give, counted to one past the most a family may cover (PR 141 review). */
const sequencePool = ({ first = [1, SEQUENCE.first], change = [-SEQUENCE.change[1], SEQUENCE.change[1]], position = SEQUENCE.position }) => {
  let size = 0;
  for (let a = Math.max(first[0], 1); a <= Math.min(first[1], SEQUENCE.first); a++)
    for (let s = Math.max(change[0], -SEQUENCE.change[1]); s <= Math.min(change[1], SEQUENCE.change[1]); s++)
      for (let d = Math.max(position[0], SEQUENCE.position[0]); d <= Math.min(position[1], SEQUENCE.position[1]); d++)
        if (sequenceSupports(a, a + s, a + 2 * s, d) && ++size > SEQUENCE.pool) return size;
  return size;
};
RELATIONS["sequence"] = {
  derive({ a, b, d }) {
    return { first: [a, a], change: [b - a, b - a], position: [d, d] };
  },
  feasible(box) {
    const size = sequencePool(box);
    return size > 0 && size <= SEQUENCE.pool;
  },
  infeasible(box) {
    const names = ["first", "change", "position"];
    if (sequencePool(box) > SEQUENCE.pool) return `${signedBounds(box, names)} give more than the ${SEQUENCE.pool} questions on a sequence the service's seeds cover; narrow first, change, or position`;
    return `no ${signedBounds(box, names)} give a sequence that changes by 2 to 10 each time and a term from number 5 to 20 that is above 3 and unlike the numbers the working shows first`;
  },
  // A visual and a fixed question both give three terms and the number of the term asked for.
  unsolvable({ a, b, c, d }) {
    const missing = integers("a question on a sequence", { a, b, c, d });
    if (missing) return missing;
    if (sequenceSupports(a, b, c, d)) return undefined;
    return `a question on a sequence needs three terms a, b, and c that change by the same 2 to 10 each time, and d, the number of the term asked for, from 5 to 20, whose value is above 3 and unlike d, d - 1, the change, and the change times d - 1 or d, but they are ${a}, ${b}, ${c}, and ${d}`;
  },
};

/**
 * specs/056: the median of four different whole numbers a, b, c, and d, each from -20 to 100, midway between the two in
 * the middle when they stand in order. Those two add to an even number, so the median is whole, and it lies between
 * them, so it is none of the four and the help's number line never names it before its last step. It is not 0, which
 * the line names, and not the mean. The generator's numbers are multiples of its step; a question two steps both give
 * counts once, as for the mean.
 */
const MEDIAN = { min: -20, max: 100, step: 50, pool: 4500 };
const medianSupports = (a, b, c, d) => {
  const numbers = [a, b, c, d];
  if (!numbers.every((n) => Number.isInteger(n) && n >= MEDIAN.min && n <= MEDIAN.max) || new Set(numbers).size !== 4) return false;
  const [, low, high] = [...numbers].sort((p, q) => p - q);
  if ((low + high) % 2 !== 0) return false;
  const x = (low + high) / 2;
  return x !== 0 && 4 * x !== a + b + c + d;
};
const medianPool = ({ step = [1, MEDIAN.step], first = [MEDIAN.min, MEDIAN.max], second = [MEDIAN.min, MEDIAN.max], third = [MEDIAN.min, MEDIAN.max], fourth = [MEDIAN.min, MEDIAN.max] }) => {
  const seen = new Set();
  const multiples = ([lo, hi], s) => {
    const out = [];
    for (let n = Math.ceil(Math.max(lo, MEDIAN.min) / s) * s; n <= Math.min(hi, MEDIAN.max); n += s) out.push(n);
    return out;
  };
  for (let s = Math.max(step[0], 1); s <= Math.min(step[1], MEDIAN.step); s++)
    for (const a of multiples(first, s))
      for (const b of multiples(second, s))
        for (const c of multiples(third, s))
          for (const d of multiples(fourth, s)) {
            if (medianSupports(a, b, c, d)) seen.add(`${a} ${b} ${c} ${d}`);
            if (seen.size > MEDIAN.pool) return seen.size;
          }
  return seen.size;
};
RELATIONS["median"] = {
  derive({ a, b, c, d }) {
    return { step: [1, 1], first: [a, a], second: [b, b], third: [c, c], fourth: [d, d] };
  },
  feasible(box) {
    const size = medianPool(box);
    return size > 0 && size <= MEDIAN.pool;
  },
  infeasible(box) {
    const names = ["step", "first", "second", "third", "fourth"];
    if (medianPool(box) > MEDIAN.pool) return `${signedBounds(box, names)} give more than the ${MEDIAN.pool} questions on the median the service's seeds cover; narrow first, second, third, or fourth, or raise step`;
    return `no ${signedBounds(box, names)} give four different numbers that are multiples of step, from -20 to 100, whose median is whole, not 0, and not their mean`;
  },
  // A visual and a fixed question both give the four numbers.
  unsolvable({ a, b, c, d }) {
    const missing = integers("a question on the median", { a, b, c, d });
    if (missing) return missing;
    if (medianSupports(a, b, c, d)) return undefined;
    return `a question on the median needs four different whole numbers a, b, c, and d from -20 to 100 whose median, midway between the two in the middle, is whole, not 0, and not their mean, but they are ${a}, ${b}, ${c}, and ${d}`;
  },
};

/**
 * specs/040: a side from the perimeter. A rectangle with sides from 1 to 25 cm that differ; a is its perimeter and b
 * the side given.
 */
const PERIMETER_SIDE = { side: 25 };
const perimeterSideSupports = (a, b) => {
  const other = a / 2 - b;
  return b >= 1 && b <= PERIMETER_SIDE.side && a % 2 === 0 && other >= 1 && other <= PERIMETER_SIDE.side && other !== b;
};
RELATIONS["perimeter-side"] = {
  derive({ a, b }) {
    return { side: [b, b], other: [a / 2 - b, a / 2 - b] };
  },
  feasible({ side = [1, PERIMETER_SIDE.side], other = [1, PERIMETER_SIDE.side] }) {
    for (let w = Math.max(side[0], 1); w <= Math.min(side[1], PERIMETER_SIDE.side); w++)
      for (let h = Math.max(other[0], 1); h <= Math.min(other[1], PERIMETER_SIDE.side); h++) if (h !== w) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["side", "other"])} give a rectangle with two different sides from 1 to 25 cm`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on a side from the perimeter", { a, b });
    if (missing) return missing;
    if (perimeterSideSupports(a, b)) return undefined;
    return `a question on a side from the perimeter needs an even perimeter a and a side b from 1 to 25 that leave another side from 1 to 25, unlike b, but a is ${a} and b is ${b}`;
  },
};

/**
 * specs/041: a side from the area. A rectangle with whole sides from 1 to 12 cm that differ; a is its area and b the
 * side given.
 */
const AREA_SIDE = { side: 12 };
const areaSideSupports = (a, b) => {
  if (!(b >= 1 && b <= AREA_SIDE.side && a >= 1 && a % b === 0)) return false;
  const other = a / b;
  return other >= 1 && other <= AREA_SIDE.side && other !== b;
};
RELATIONS["area-side"] = {
  derive({ a, b }) {
    return { side: [b, b], other: [a / b, a / b] };
  },
  feasible({ side = [1, AREA_SIDE.side], other = [1, AREA_SIDE.side] }) {
    for (let w = Math.max(side[0], 1); w <= Math.min(side[1], AREA_SIDE.side); w++)
      for (let h = Math.max(other[0], 1); h <= Math.min(other[1], AREA_SIDE.side); h++) if (h !== w) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["side", "other"])} give a rectangle with two different sides from 1 to 12 cm`;
  },
  unsolvable({ a, b }) {
    const missing = integers("a question on a side from the area", { a, b });
    if (missing) return missing;
    if (areaSideSupports(a, b)) return undefined;
    return `a question on a side from the area needs an area a and a side b from 1 to 12 that leave another whole side from 1 to 12, unlike b, but a is ${a} and b is ${b}`;
  },
};

/**
 * specs/042: the height of a box from its volume. A box with whole sides from 1 to 10 cm; a is its volume and b by c its
 * bottom. The height is from 2 to 10 and differs from b, c, and b · c.
 */
const BOX_HEIGHT = { side: 10 };
const boxHeightSupports = (a, b, c) => {
  if (!(b >= 1 && b <= BOX_HEIGHT.side && c >= 1 && c <= BOX_HEIGHT.side && a >= 1)) return false;
  const layer = b * c;
  if (layer < 2 || a % layer !== 0) return false;
  const x = a / layer;
  return x >= 2 && x <= BOX_HEIGHT.side && x !== b && x !== c && x !== layer;
};
RELATIONS["box-height"] = {
  derive({ a, b, c }) {
    const x = a / (b * c);
    return { length: [b, b], width: [c, c], height: [x, x] };
  },
  feasible({ length = [1, BOX_HEIGHT.side], width = [1, BOX_HEIGHT.side], height = [1, BOX_HEIGHT.side] }) {
    for (let l = Math.max(length[0], 1); l <= Math.min(length[1], BOX_HEIGHT.side); l++)
      for (let w = Math.max(width[0], 1); w <= Math.min(width[1], l); w++)
        for (let h = Math.max(height[0], 1); h <= Math.min(height[1], BOX_HEIGHT.side); h++)
          if (boxHeightSupports(l * w * h, l, w)) return true;
    return false;
  },
  infeasible(box) {
    return `no ${signedBounds(box, ["length", "width", "height"])} give a box with a height from 2 to 10 cm, unlike its length, its width, and the cubes in its bottom layer`;
  },
  unsolvable({ a, b, c }) {
    const missing = integers("a question on a box's height", { a, b, c });
    if (missing) return missing;
    if (boxHeightSupports(a, b, c)) return undefined;
    return `a question on a box's height needs a volume a and a bottom b by c from 1 to 10 cm that leave a whole height from 2 to 10, unlike b, c, and b · c, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

/**
 * specs/043: the missing number from the mean. Three whole numbers from 1 to 100 have the mean a; b and c are two of them,
 * and the third, 3 · a − b − c, differs from a, b, c, and b + c. The generator's numbers are multiples of its step, and
 * the first given is never more than the second.
 */
const MEAN_MISSING = { max: 100, pool: 4500 };
const meanMissingSupports = (a, b, c) => {
  if (![a, b, c].every((n) => Number.isInteger(n) && n >= 1 && n <= MEAN_MISSING.max)) return false;
  const x = 3 * a - b - c;
  return x >= 1 && x <= MEAN_MISSING.max && x !== a && x !== b && x !== c && x !== b + c;
};
const meanMissingPool = ({ step = [1, 100], first = [1, MEAN_MISSING.max], second = [1, MEAN_MISSING.max], missing = [1, MEAN_MISSING.max] }) => {
  const seen = new Set();
  const multiples = ([lo, hi], s) => {
    const out = [];
    for (let n = Math.ceil(Math.max(lo, 1) / s) * s; n <= Math.min(hi, MEAN_MISSING.max); n += s) out.push(n);
    return out;
  };
  for (let s = Math.max(step[0], 1); s <= Math.min(step[1], 100); s++)
    for (const b of multiples(first, s))
      for (const c of multiples(second, s)) {
        if (b > c) continue;
        for (const x of multiples(missing, s)) {
          if ((b + c + x) % 3 !== 0) continue;
          const a = (b + c + x) / 3;
          if (meanMissingSupports(a, b, c)) seen.add(`${a} ${b} ${c}`);
          if (seen.size > MEAN_MISSING.pool) return seen.size;
        }
      }
  return seen.size;
};
RELATIONS["mean-missing"] = {
  derive({ a, b, c }) {
    const x = 3 * a - b - c;
    return { step: [1, 1], first: [b, b], second: [c, c], missing: [x, x] };
  },
  feasible(box) {
    const size = meanMissingPool(box);
    return size > 0 && size <= MEAN_MISSING.pool;
  },
  infeasible(box) {
    const names = ["step", "first", "second", "missing"];
    const size = meanMissingPool(box);
    if (size > MEAN_MISSING.pool) return `${signedBounds(box, names)} give more than the ${MEAN_MISSING.pool} questions on the missing number from the mean the service's seeds cover; narrow first, second, or missing, or raise step`;
    return `no ${signedBounds(box, names)} give two numbers and a third, multiples of step from 1 to 100, with a whole mean, the third unlike the mean, the two given, and their sum`;
  },
  // A visual and a fixed question both give the mean and the two numbers.
  unsolvable({ a, b, c }) {
    const missing = integers("a question on the missing number from the mean", { a, b, c });
    if (missing) return missing;
    if (meanMissingSupports(a, b, c)) return undefined;
    return `a question on the missing number from the mean needs a mean a and two numbers b and c from 1 to 100 that leave a third from 1 to 100, unlike a, b, c, and b + c, but a is ${a}, b is ${b}, and c is ${c}`;
  },
};

export const FORM_LIMITS = {
  "grid-perimeter": { width: [1, 10], height: [1, 10] },
  "grid-area": { width: [1, 10], height: [1, 10] },
  "side-perimeter": { width: [1, 20], height: [1, 20] },
  "side-area": { width: [1, 20], height: [1, 20] },
  "l-area": { width: [L_MIN, 10], height: [L_MIN, 10] },
  "l-perimeter": { width: [L_MIN, 10], height: [L_MIN, 10] },
  // specs/019: a square fits the grid, and the help writes each factor of a power.
  "square-number": { base: [1, 10], exponent: [2, 2] },
  power: { base: [2, 10], exponent: [2, 6] },
  "square-root": { root: [1, 10] },
  hypotenuse: { across: [TRIANGLE_MIN, TRIANGLE_MAX], up: [TRIANGLE_MIN, TRIANGLE_MAX] },
  leg: { across: [TRIANGLE_MIN, TRIANGLE_MAX], long: [TRIANGLE_MIN + 2, TRIANGLE_MAX] },
  // specs/020: equal groups fit a phone, and an array or a division fits a grid of 10 by 10.
  "groups-of": { groups: [2, 5], size: [1, 6] },
  times: { groups: [1, 10], size: [1, 10] },
  quotient: { divisor: [2, 10], quotient: [1, 10] },
  // specs/021: the list of products counts from 2 to a factor of at least −10, so it fits a phone.
  "signed-product": { first: [-SIGNED, SIGNED], second: [-SIGNED, SIGNED] },
  "signed-quotient": { divisor: [-SIGNED, SIGNED], quotient: [-SIGNED, SIGNED] },
  // specs/023: every line of the working fits a phone.
  "signed-equation": { factor: [-10, 10], addend: [-20, 20], unknown: [-10, 10] },
  // specs/024: a product from the times tables, and a first number of at most 50.
  "plus-times": { first: [1, 50], second: [1, 10], third: [2, 10] },
  "minus-times": { first: [1, 50], second: [1, 10], third: [2, 10] },
  "brackets-times": { first: [1, 50], second: [1, 10], third: [2, 10] },
  // specs/025: lists of factors of numbers up to 60, and of at most 12 multiples.
  "common-factor": { first: [2, 60], second: [2, 60] },
  "common-multiple": { first: [2, 12], second: [2, 12] },
  // specs/026: numbers up to 999, rounded to the nearest ten or hundred.
  round: { number: [11, 999], digits: [1, 2] },
  // specs/027: numbers up to 9999, and the digit in the place of tens, hundreds, or thousands.
  "place-value": { number: [10, 9999], digits: [1, 3] },
  // specs/028: two units 10, 100, or 1000 apart, and at most 1000 of the larger.
  "length-unit": { direction: [0, 1], large: [0, 6], small: [0, 6], amount: [1, 1000] },
  // specs/031: two units of mass, exponents 0, 2, 3, or 6, and from 2 to 1000 of the larger.
  "mass-unit": { direction: [0, 1], large: [0, 6], small: [0, 6], amount: [1, 1000] },
  // specs/030: two units of volume, exponents 0 to 3, and from 2 to 1000 of the larger.
  "volume-unit": { direction: [0, 1], large: [0, 3], small: [0, 3], amount: [1, 1000] },
  // specs/029: two units of time next to each other, and from 2 to 100 of the larger.
  "time-unit": { direction: [0, 1], large: [1, 3], amount: [2, 100] },
  // specs/032: whole degrees, from 30 to 300 for an angle given.
  "missing-angle": { kind: [0, 2], step: [1, 90], first: [30, 300], second: [0, 300] },
  mean: { step: [1, 100], first: [1, MEAN_MAX], second: [1, MEAN_MAX], third: [1, MEAN_MAX] },
  "cuboid-volume": { length: [1, CUBOID_MAX], width: [1, CUBOID_MAX], height: [1, CUBOID_MAX] },
  "cuboid-surface": { length: [1, CUBOID_MAX], width: [1, CUBOID_MAX], height: [1, CUBOID_MAX] },
  "triangle-area": { base: [2, TRIANGLE_BASE], height: [2, TRIANGLE_HEIGHT] },
  "parallelogram-area": { base: [2, PARALLELOGRAM_BASE], height: [2, PARALLELOGRAM_HEIGHT] },
  "trapezoid-area": { bottom: [3, TRAPEZOID_BOTTOM], top: [1, TRAPEZOID_BOTTOM - 1], height: [2, TRAPEZOID_HEIGHT] },
  substitution: { coefficient: [2, SUBSTITUTION.coefficient], constant: [1, SUBSTITUTION.constant], value: [2, SUBSTITUTION.value] },
  "unit-rate": { count: [2, RATE.count], price: [1, RATE.price], asked: [2, RATE.asked] },
  "ratio-share": { first: [1, RATIO.share], second: [1, RATIO.share], part: [1, RATIO.part] },
  discount: { price: [10, DISCOUNT.price], percent: [10, 90] },
  markup: { price: [10, MARKUP.price], percent: [10, 100] },
  distance: { speed: [DISTANCE.minSpeed, DISTANCE.speed], hours: [2, DISTANCE.hours] },
  slope: { x: [0, SLOPE.coordinate], y: [0, SLOPE.coordinate], run: SLOPE.run, slope: [-SLOPE.slope, SLOPE.slope] },
  intercept: { x: [1, INTERCEPT.coordinate], run: INTERCEPT.run, slope: [-INTERCEPT.slope, INTERCEPT.slope], intercept: [1, INTERCEPT.coordinate] },
  range: { step: [1, RANGE.step], first: [RANGE.min, RANGE.max], second: [RANGE.min, RANGE.max], third: [RANGE.min, RANGE.max], fourth: [RANGE.min, RANGE.max] },
  sequence: { first: [1, SEQUENCE.first], change: [-SEQUENCE.change[1], SEQUENCE.change[1]], position: SEQUENCE.position },
  median: { step: [1, MEDIAN.step], first: [MEDIAN.min, MEDIAN.max], second: [MEDIAN.min, MEDIAN.max], third: [MEDIAN.min, MEDIAN.max], fourth: [MEDIAN.min, MEDIAN.max] },
  "find-percent": { whole: [3, FIND_PERCENT.whole], part: [2, FIND_PERCENT.whole - 1] },
  "probability": { total: [2 * PROBABILITY.least, PROBABILITY.total], red: [PROBABILITY.least, PROBABILITY.total - PROBABILITY.least] },
  "percent-whole": { percent: [1, 99], part: [2, PERCENT_WHOLE.whole] },
  "cut-percent": { price: [20, CUT_PERCENT.price], now: [10, CUT_PERCENT.price - 10] },
  "rise-percent": { price: [20, RISE_PERCENT.price - 10], now: [30, RISE_PERCENT.price] },
  "perimeter-side": { side: [1, PERIMETER_SIDE.side], other: [1, PERIMETER_SIDE.side] },
  "area-side": { side: [1, AREA_SIDE.side], other: [1, AREA_SIDE.side] },
  "box-height": { length: [1, BOX_HEIGHT.side], width: [1, BOX_HEIGHT.side], height: [2, BOX_HEIGHT.side] },
  "mean-missing": { step: [1, 100], first: [1, MEAN_MISSING.max], second: [1, MEAN_MISSING.max], missing: [1, MEAN_MISSING.max] },
  // specs/022: every bar has 2 to 12 parts.
  "unlike-fraction-sum": { first: PARTS, second: PARTS },
  "fraction-product": { firstTop: FACTOR_TOPS, first: FACTOR_PARTS, secondTop: FACTOR_TOPS, second: FACTOR_PARTS },
  "decimal-sum": { first: DECIMAL_NUMBERS, second: DECIMAL_NUMBERS },
  "decimal-difference": { first: DECIMAL_NUMBERS, second: DECIMAL_NUMBERS },
  "decimal-product": { first: DECIMAL_FACTORS, second: DECIMAL_FACTORS },
  "decimal-quotient": { first: DECIMAL_DIVIDED, second: DECIMAL_DIVISORS },
  "decimal-shift": { first: DECIMAL_SHIFTED, zeros: [1, 2] },
  "place-quotient": { first: PLACE_DIVIDED, zeros: [1, 2] },
  "decimal-round": { number: DECIMAL_ROUNDED, kept: [0, 1] },
  "fraction-decimal": { bottom: [2, 50], top: [1, 149] },
  "decimal-fraction": { top: [1, 299], places: [1, 2] },
  "circle-area": CIRCLE_AREA,
  "circle-diameter": CIRCLE_DIAMETER,
  "cylinder-volume": CYLINDER_VOLUME,
  "travel-time": TRAVEL_TIME,
  "travel-speed": TRAVEL_SPEED,
  "map-scale": MAP_SCALE,
  "simple-interest": SIMPLE_INTEREST,
  "combinations": COMBINATIONS,
  "power-rule": POWER_RULE,
  "standard-form": STANDARD_FORM,
  "like-terms": LIKE_TERMS,
  "expand-brackets": EXPAND_BRACKETS,
  "factor-out": FACTOR_OUT,
  "growth-factor": GROWTH_FACTOR,
  "repeated-growth": REPEATED_GROWTH,
  "equation-pair": EQUATION_PAIR,
  "take-away": TAKE_AWAY,
  "two-digit-sum": TWO_DIGIT_SUM,
  "two-digit-difference": TWO_DIGIT_DIFFERENCE,
  "two-digit-product": TWO_DIGIT_PRODUCT,
  "division-remainder": DIVISION_REMAINDER,
  "two-digit-quotient": TWO_DIGIT_QUOTIENT,
  "similar-triangles": SIMILAR_TRIANGLES,
  "long-product": LONG_PRODUCT,
  "expected-count": EXPECTED_COUNT,
  "polygon-angles": POLYGON_ANGLES,
  "speed-unit": SPEED_UNIT,
  "line-zero": LINE_ZERO,
  "area-unit": AREA_UNIT,
  "pyramid-volume": PYRAMID_VOLUME,
  "circle-circumference": CIRCLE,
  "mixed-fraction": MIXED,
  "fraction-mixed": MIXED,
  "simplify-fraction": SIMPLIFY,
  "fraction-times": TIMES,
  "fraction-share": SHARE,
  "whole-by-fraction": FIT,
  "fraction-quotient": { first: FACTOR_PARTS, second: FACTOR_PARTS, cuts: QUOTIENT_CUTS },
  "unlike-fraction-difference": { first: PARTS, second: PARTS },
};

export const PILOT_RELATION = "sum-of-two-operands";


/** The relation that produces each question form a validator judges (specs/009); the registry schema lists the forms. */
export const FORM_RELATIONS = {
  addition: "sum-of-two-operands",
  "unknown-addend": "unknown-addend",
  "unknown-factor": "unknown-factor",
  "two-step": "two-step",
  "both-sides": "both-sides",
  "missing-part": "missing-part-to-ten",
  "integer-sum": "integer-sum",
  "integer-difference": "integer-difference",
  "fraction-part": "fraction-part",
  "fraction-point": "fraction-part",
  "equal-fraction": "equal-fraction",
  "fraction-sum": "fraction-sum",
  "fraction-difference": "fraction-difference",
  "fraction-of": "fraction-of",
  "hundred-grid": "hundred-grid",
  "fraction-percent": "fraction-percent",
  "percent-of": "percent-of",
  "grid-perimeter": "rectangle",
  "side-perimeter": "rectangle",
  "grid-area": "rectangle",
  "side-area": "rectangle",
  "l-area": "l-shape",
  "l-perimeter": "l-shape",
  "square-number": "power",
  power: "power",
  "square-root": "square-root",
  hypotenuse: "right-triangle",
  leg: "right-triangle-leg",
  "groups-of": "product",
  times: "product",
  quotient: "quotient",
  "signed-product": "signed-product",
  "signed-quotient": "signed-quotient",
  "signed-equation": "signed-equation",
  "plus-times": "plus-times",
  "minus-times": "minus-times",
  "brackets-times": "brackets-times",
  "common-factor": "common-factor",
  "common-multiple": "common-multiple",
  round: "round",
  "place-value": "place-value",
  "length-unit": "length-unit",
  "time-unit": "time-unit",
  "volume-unit": "volume-unit",
  "mass-unit": "mass-unit",
  "missing-angle": "missing-angle",
  mean: "mean",
  "cuboid-volume": "cuboid",
  "cuboid-surface": "cuboid-surface",
  "triangle-area": "triangle-area",
  "parallelogram-area": "parallelogram-area",
  "trapezoid-area": "trapezoid-area",
  substitution: "substitution",
  "unit-rate": "unit-rate",
  "ratio-share": "ratio-share",
  discount: "discount",
  markup: "markup",
  distance: "distance",
  slope: "slope",
  intercept: "intercept",
  range: "range",
  sequence: "sequence",
  median: "median",
  "find-percent": "find-percent",
  "probability": "probability",
  "percent-whole": "percent-whole",
  "cut-percent": "cut-percent",
  "rise-percent": "rise-percent",
  "perimeter-side": "perimeter-side",
  "area-side": "area-side",
  "box-height": "box-height",
  "mean-missing": "mean-missing",
  "unlike-fraction-sum": "unlike-fraction-sum",
  "fraction-product": "fraction-product",
  "fraction-quotient": "fraction-quotient",
  "decimal-sum": "decimal-sum",
  "decimal-difference": "decimal-difference",
  "decimal-product": "decimal-product",
  "decimal-quotient": "decimal-quotient",
  "decimal-shift": "decimal-shift",
  "place-quotient": "place-quotient",
  "decimal-round": "decimal-round",
  "fraction-decimal": "fraction-decimal",
  "decimal-fraction": "decimal-fraction",
  "circle-area": "circle-area",
  "circle-diameter": "circle-diameter",
  "cylinder-volume": "cylinder-volume",
  "travel-time": "travel-time",
  "travel-speed": "travel-speed",
  "map-scale": "map-scale",
  "simple-interest": "simple-interest",
  "combinations": "combinations",
  "power-rule": "power-rule",
  "standard-form": "standard-form",
  "like-terms": "like-terms",
  "expand-brackets": "expand-brackets",
  "factor-out": "factor-out",
  "growth-factor": "growth-factor",
  "repeated-growth": "repeated-growth",
  "equation-pair": "equation-pair",
  "take-away": "take-away",
  "two-digit-sum": "two-digit-sum",
  "two-digit-difference": "two-digit-difference",
  "two-digit-product": "two-digit-product",
  "division-remainder": "division-remainder",
  "two-digit-quotient": "two-digit-quotient",
  "similar-triangles": "similar-triangles",
  "long-product": "long-product",
  "expected-count": "expected-count",
  "polygon-angles": "polygon-angles",
  "speed-unit": "speed-unit",
  "line-zero": "line-zero",
  "area-unit": "area-unit",
  "pyramid-volume": "pyramid-volume",
  "circle-circumference": "circle-circumference",
  "mixed-fraction": "mixed-fraction",
  "fraction-mixed": "fraction-mixed",
  "simplify-fraction": "simplify-fraction",
  "fraction-times": "fraction-times",
  "fraction-share": "fraction-share",
  "whole-by-fraction": "whole-by-fraction",
  "unlike-fraction-difference": "unlike-fraction-difference",
};

const isInteger = (v) => Number.isInteger(v);

/** Domain box of a generated definition: parameter bounds mapped onto the generator's quantities. */
export function domainBox(generatorEntry, parameters) {
  const box = {};
  for (const [name, bounds] of Object.entries(parameters)) {
    const declared = generatorEntry.parameters[name];
    if (!declared) continue;
    box[declared.quantity] = [bounds.min, bounds.max];
  }
  return box;
}

/**
 * Point box of concrete values (a fixed task's prompt, or a visual directive's attributes).
 * Every integer value becomes a quantity of its own; when a and b are integers the pilot
 * relation adds operand and sum.
 */
export function pointBox(values, relation = PILOT_RELATION) {
  const box = {};
  for (const [key, value] of Object.entries(values)) {
    if (isInteger(value)) box[key] = [value, value];
  }
  if (isInteger(values.a) && isInteger(values.b) && RELATIONS[relation]) {
    Object.assign(box, RELATIONS[relation].derive(values));
  }
  return box;
}

export function feasible(relation, box, constraints = []) {
  const r = RELATIONS[relation];
  return r ? r.feasible(box, constraints) : true;
}

/** The message for a box the relation finds infeasible. */
export function infeasible(relation, box, constraints = []) {
  return RELATIONS[relation].infeasible(box, constraints);
}

/**
 * Checks that `inner` lies inside `supports` for every quantity `supports` declares.
 * Returns a list of violations: { quantity, supports: [min, max], actual?: [min, max] }.
 */
export function containment(supports, inner) {
  const violations = [];
  for (const [quantity, { min, max }] of Object.entries(supports)) {
    const actual = inner[quantity];
    if (!actual) violations.push({ quantity, supports: [min, max] });
    else if (actual[0] < min || actual[1] > max) violations.push({ quantity, supports: [min, max], actual });
  }
  return violations;
}
