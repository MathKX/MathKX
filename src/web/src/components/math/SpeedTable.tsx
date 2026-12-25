// specs/103: a speed in another unit. A table of how far something gets in one second and in one hour: the row given, the metres in an
// hour, and the row asked for, unknown until the help has found it; and under it the working so far. The service supplies every number.
// It is a real table, so a screen reader reads its rows and columns as they stand.
import { localDecimal, translate, type Lang } from "../../i18n";
import { divisionSign } from "./MultiplicationFigures";

export interface SpeedState {
  /** The seconds of an hour. */
  seconds?: number;
  /** The metres in an hour, with a space between the thousands: "18 000". */
  metres?: string;
  /** Only on the step that names the answer: a decimal, "7.2". */
  x?: string;
}

/** One step of the working; before the first step, the question's own number. */
export function SpeedStep({ a, b, state, lang }: { a: number; b: number; state: SpeedState | undefined; lang: Lang }) {
  const { seconds, metres, x } = state ?? {};
  const [second, hour] = [translate(lang, "a11y.speedSecond"), translate(lang, "a11y.speedHour")];
  const found = x === undefined ? "?" : localDecimal(lang, x);
  const middle = { key: "metres", time: hour, far: `${metres ?? "?"} m` };
  const rows =
    b === 2
      ? [{ key: "given", time: hour, far: `${a} km` }, middle, { key: "asked", time: second, far: `${found} m` }]
      : [{ key: "given", time: second, far: `${a} m` }, middle, { key: "asked", time: hour, far: `${found} km` }];
  const sign = `\u00a0${divisionSign(lang)}\u00a0`;
  const anHour = seconds === undefined ? [] : [["60 · 60", `${seconds}`]];
  const inMetres = metres === undefined ? [] : [[`${a} · ${b === 2 ? 1000 : seconds}`, metres]];
  const last = x === undefined ? [] : [[`${metres}${sign}${b === 2 ? seconds : 1000}`, found]];
  const lines = [...(b === 2 ? [...inMetres, ...anHour] : [...anHour, ...inMetres]), ...last];
  return (
    <div className="mkx-rate-step" data-testid="speed-unit-step">
      <table className="mkx-rate mkx-rate--narrow" data-testid="speed-table">
        <caption className="mkx-visually-hidden">{translate(lang, "a11y.speedCaption")}</caption>
        <thead>
          <tr>
            <th scope="col">{translate(lang, "a11y.speedTime")}</th>
            <th scope="col">{translate(lang, "a11y.speedFar")}</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={row.key} data-testid={`speed-row-${row.key}`} className={row.key === "metres" && metres !== undefined ? "mkx-rate__one" : undefined}>
              <td>{row.time}</td>
              <td>{row.far}</td>
            </tr>
          ))}
        </tbody>
      </table>
      {lines.length === 0 ? null : (
        <ul className="mkx-cuboid__lines">
          {lines.map(([question, result]) => (
            <li key={question} className="mkx-cuboid__working">
              {/* On a narrow screen the working breaks before the equals sign, and nowhere else. */}
              <span className="mkx-cuboid__total">{question}</span> <span className="mkx-cuboid__total">{`= ${result}`}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
