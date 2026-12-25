// Whether the seeds the service tries reach every question of a family. This repeats the service's own arithmetic: SplitMix64 and a
// bounded draw (docs/architecture/proposals/seed-and-random-source.md), with the seeds 0, 1, 2, … that QuestionPool.DefaultLimit allows.

/** QuestionPool.DefaultLimit. */
export const SEEDS_TRIED = 65_536;

const MASK = (1n << 64n) - 1n;
let raws; // the first draw of each seed, worked out once

function firstDraws() {
  return (raws ??= BigUint64Array.from({ length: SEEDS_TRIED }, (_, seed) => {
    let z = (BigInt(seed) + 0x9e3779b97f4a7c15n) & MASK;
    z = ((z ^ (z >> 30n)) * 0xbf58476d1ce4e5b9n) & MASK;
    z = ((z ^ (z >> 27n)) * 0x94d049bb133111ebn) & MASK;
    return z ^ (z >> 31n);
  }));
}

const known = new Map();

/** Whether every one of `size` questions is some seed's. A family is drawn from by its number of questions alone. */
export function seedsCover(size) {
  if (size < 1 || size > SEEDS_TRIED) return false;
  if (!known.has(size)) {
    const n = BigInt(size);
    const accepted = (1n << 64n) - ((1n << 64n) % n); // the service draws again above this; here such a seed, about one in 10^15, is left out
    const missing = new Set(Array.from({ length: size }, (_, i) => i));
    for (const raw of firstDraws()) {
      if (raw < accepted) missing.delete(Number(raw % n));
      if (missing.size === 0) break;
    }
    known.set(size, missing.size === 0);
  }
  return known.get(size);
}
