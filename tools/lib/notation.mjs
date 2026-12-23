// The pilot notation grammar (specs/001 contracts/directives-and-notation.md), ported from the
// prototype. Supported: numbers (3, 2,5, 0.5), single-letter identifiers, Δ, and π (specs/076), f(x),
// + − - = × · * : ÷ % < > ≤ ≥ ≠ ≈ ? □ ( ) [ ] , →, powers x^2 x^{n-1} x² x³, subscripts a_1,
// fractions \frac{a}{b} and a/b, square roots \sqrt{a} (specs/019), primes, and \Delta \pi \cdot \approx \le \ge \neq \to \lim.
// Anything else is reported as unsupported; nothing is dropped silently.

const OPS = {
  "+": "+", "-": "−", "−": "−", "=": "=", "×": "×", "*": "·", "·": "·", "<": "<", ">": ">",
  "≤": "≤", "≥": "≥", "≠": "≠", "≈": "≈", "?": "?", "□": "□", "(": "(", ")": ")", "[": "[", "]": "]", ",": ",", "→": "→",
  // Norwegian writes 12 : 4 and English 12 ÷ 4 (specs/017 FR-009); normalize takes them for the same sign.
  ":": ":", "÷": "÷", "%": "%",
};
const COMMANDS = {
  Delta: { t: "mi", v: "Δ" }, pi: { t: "mi", v: "π" }, approx: { t: "mo", v: "≈" }, cdot: { t: "mo", v: "·" }, le: { t: "mo", v: "≤" }, ge: { t: "mo", v: "≥" },
  neq: { t: "mo", v: "≠" }, to: { t: "mo", v: "→" }, lim: { t: "mi", v: "lim" },
};
const SUPERS = { "²": "2", "³": "3" };

export function tokenize(src) {
  const toks = [];
  let i = 0;
  while (i < src.length) {
    const c = src[i];
    if (/\s/.test(c)) { i++; continue; }
    const num = /^(?:\d{1,3}(?: \d{3})+(?!\d)|\d+(?:[.,]\d+)?)/.exec(src.slice(i)); // 3 200 000 is one number (specs/086)
    if (num) { toks.push({ k: "num", v: num[0].replaceAll(" ", "\u00a0") }); i += num[0].length; continue; }
    if (c === "\\") {
      const m = /^\\([A-Za-z]+)/.exec(src.slice(i));
      const name = m?.[1];
      if (name === "frac") { toks.push({ k: "frac" }); i += 5; continue; }
      if (name === "sqrt") { toks.push({ k: "sqrt" }); i += 5; continue; }
      if (name && COMMANDS[name]) { toks.push({ k: "cmd", ...COMMANDS[name] }); i += name.length + 1; continue; }
      return { error: `\\${name ?? ""}` };
    }
    if (/[A-Za-zΔπ]/.test(c)) { toks.push({ k: "id", v: c }); i++; continue; }
    if (SUPERS[c]) { toks.push({ k: "^" }, { k: "num", v: SUPERS[c] }); i++; continue; }
    if (c === "'" || c === "′") { toks.push({ k: "prime" }); i++; continue; }
    if (c === "^" || c === "_" || c === "{" || c === "}" || c === "/") { toks.push({ k: c }); i++; continue; }
    if (OPS[c]) { toks.push({ k: "op", v: OPS[c] }); i++; continue; }
    return { error: c };
  }
  return { toks };
}

/** Parses to a small tree. Returns { ok: true, tree } or { ok: false, error } naming the unsupported text. */
export function parseNotation(src) {
  const tk = tokenize(src ?? "");
  if (tk.error) return { ok: false, error: tk.error };
  const toks = tk.toks;
  let p = 0;
  const fail = (msg) => { throw new Error(msg); };

  function atom() {
    const t = toks[p];
    if (!t) fail("unexpected end of expression");
    if (t.k === "num") { p++; return { t: "mn", v: t.v }; }
    if (t.k === "id") { p++; return { t: "mi", v: t.v }; }
    if (t.k === "cmd") { p++; return { t: t.t, v: t.v }; }
    if (t.k === "op") { p++; return { t: "mo", v: t.v }; }
    if (t.k === "{") { p++; const r = row("}"); if (toks[p]?.k !== "}") fail("}"); p++; return r; }
    if (t.k === "frac") {
      p++;
      if (toks[p]?.k !== "{") fail("\\frac");
      const n = atom();
      if (toks[p]?.k !== "{") fail("\\frac");
      const d = atom();
      return { t: "frac", n, d };
    }
    if (t.k === "sqrt") {
      p++;
      if (toks[p]?.k !== "{") fail("\\sqrt");
      return { t: "sqrt", e: atom() };
    }
    fail(t.k);
  }
  function item() {
    let b = atom();
    for (;;) {
      const t = toks[p];
      if (t?.k === "^") { p++; b = { t: "sup", b, e: atom() }; continue; }
      if (t?.k === "_") { p++; b = { t: "sub", b, e: atom() }; continue; }
      if (t?.k === "prime") { p++; b = { t: "prime", b }; continue; }
      break;
    }
    return b;
  }
  function row(stop) {
    const c = [];
    while (p < toks.length && toks[p].k !== stop) {
      if (toks[p].k === "/") {
        p++;
        const n = c.pop();
        if (!n || n.t === "mo") fail("/");
        c.push({ t: "frac", n, d: item() });
        continue;
      }
      c.push(item());
    }
    return { t: "row", c };
  }
  try {
    const tree = row(null);
    if (p !== toks.length) return { ok: false, error: toks[p].k };
    return { ok: true, tree };
  } catch (e) {
    return { ok: false, error: e.message };
  }
}

/** Canonical string for cross-language comparison: decimal point, canonical operators, no whitespace. */
export function normalize(src) {
  const r = parseNotation(src);
  if (!r.ok) return r;
  const grp = (n) => (n.t === "row" && n.c.length !== 1 ? `{${txt(n)}}` : txt(n));
  const txt = (n) => {
    switch (n.t) {
      case "row": return n.c.map(txt).join("");
      case "mn": return n.v.replace(",", ".").replaceAll("\u00a0", "");
      case "sup": return `${txt(n.b)}^${grp(n.e)}`;
      case "sub": return `${txt(n.b)}_${grp(n.e)}`;
      case "frac": return `\\frac{${txt(n.n)}}{${txt(n.d)}}`;
      case "sqrt": return `\\sqrt{${txt(n.e)}}`;
      case "prime": return `${txt(n.b)}′`;
      default: return n.v === ":" ? "÷" : n.v;
    }
  };
  return { ok: true, value: txt(r.tree) };
}
