// specs/094: adding two-digit numbers. Both numbers are drawn as tens, a rod each, and ones, a square each. The help adds the tens,
// then the ones, and on its last step the two together, one line for each. The service supplies every sum; this only draws them.
// The figure is described in words.
import { translate, type Lang } from "../../i18n";

export interface TwoDigitSumState {
  /** What the tens come to, and then the ones. */
  tens?: number;
  ones?: number;
  /** Only on the step that names the answer. */
  x?: number;
}

const UNIT = 6;
const ROD = 10;
const HEIGHT = ROD * UNIT;
const SPLIT = 8 * ROD + 14;

const spokenBlocks = (lang: Lang, n: number) => {
  const [tens, ones] = [Math.floor(n / ROD), n % ROD];
  return translate(lang, tens === 1 && ones === 1 ? "a11y.blocksOneEach" : tens === 1 ? "a11y.blocksOneTen" : ones === 1 ? "a11y.blocksOneOne" : "a11y.blocks", { a: n, m: tens, n: ones });
};

/** A number as rods and squares, with the part being added now in a stronger colour. */
function Blocks({ n, top, strong }: { n: number; top: number; strong: "tens" | "ones" | undefined }) {
  const part = (which: "tens" | "ones") => `mkx-blocks__part${strong === which ? " mkx-blocks__part--strong" : ""}`;
  return (
    <g data-testid="blocks">
      <text className="mkx-distance__km" x={0} y={top + HEIGHT / 2 + 5}>
        {n}
      </text>
      {Array.from({ length: Math.floor(n / ROD) }, (_, i) => (
        <g key={i} data-testid="blocks-ten">
          <rect className={part("tens")} x={34 + i * ROD} y={top} width={UNIT} height={HEIGHT} />
          {Array.from({ length: ROD - 1 }, (_, j) => (
            <line key={j} className="mkx-blocks__mark" x1={34 + i * ROD} y1={top + (j + 1) * UNIT} x2={34 + i * ROD + UNIT} y2={top + (j + 1) * UNIT} />
          ))}
        </g>
      ))}
      {Array.from({ length: n % ROD }, (_, i) => (
        <rect key={i} className={part("ones")} x={34 + SPLIT + (i % 5) * (UNIT + 4)} y={top + HEIGHT - UNIT - Math.floor(i / 5) * (UNIT + 4)} width={UNIT} height={UNIT} data-testid="blocks-one" />
      ))}
    </g>
  );
}

/** One step of the working; before the first step, the two numbers. */
export function TwoDigitSumStep({ a, b, state, lang }: { a: number; b: number; state: TwoDigitSumState | undefined; lang: Lang }) {
  const { tens, ones, x } = state ?? {};
  const strong = x !== undefined || tens === undefined ? undefined : ones === undefined ? "tens" : "ones";
  const lines = [
    ...(tens === undefined ? [] : [`${a - (a % ROD)} + ${b - (b % ROD)} = ${tens}`]),
    ...(ones === undefined ? [] : [`${a % ROD} + ${b % ROD} = ${ones}`]),
    ...(x === undefined ? [] : [`${tens} + ${ones} = ${x}`]),
  ];
  return (
    <div className="mkx-distance-step" data-testid="two-digit-sum-step">
      <svg className="mkx-shape mkx-blocks" viewBox={`0 0 180 ${2 * HEIGHT + 14}`} role="img" aria-label={`${spokenBlocks(lang, a)} ${spokenBlocks(lang, b)}`} data-testid="two-digit-sum-figure">
        <Blocks n={a} top={1} strong={strong} />
        <Blocks n={b} top={HEIGHT + 12} strong={strong} />
      </svg>
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines">
          {lines.map((line, i) => (
            <li key={line} className={`mkx-cuboid__working${i === 2 ? " mkx-cuboid__total" : ""}`}>
              {line}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
