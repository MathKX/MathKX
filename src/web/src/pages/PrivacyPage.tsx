// The privacy notice (specs/007 FR-034, US6 scenario 4; contracts/app.md "The privacy notice"; DL-007): what is stored and
// what is not, what leaves a guest's browser, where the data is, how long each item is kept, how to download and delete,
// and that a profile without a name is not network anonymity. The periods are the service's own (research R9): a change to
// one of them is a change here too. Where the service sends no email (research R8), it says nothing about addresses.
import { Heading, Paragraph } from "@digdir/designsystemet-react";
import { PageHeading } from "../components/PageHeading";
import { translate } from "../i18n";
import { Link } from "../router";
import { useStore } from "../state/store";

interface Section {
  key: string;
  /** Paragraphs, then the points of a list. */
  text?: readonly string[];
  points?: readonly string[];
}

const SECTIONS: readonly Section[] = [
  { key: "stored", text: ["storedWhat"], points: ["storedId", "storedPassword", "storedEmail", "storedWork", "storedSessions"] },
  { key: "notStored", text: ["notStoredWhat"] },
  { key: "guest", text: ["guestWork", "guestSent"] },
  { key: "browser", text: ["browserWhat"] },
  { key: "where", text: ["whereNorway", "whereEmail"] },
  { key: "kept", points: ["keptSetup", "keptEmail", "keptCodes", "keptSessions", "keptDeleted", "keptInactive", "keptLogs"] },
  { key: "yours", text: ["yoursWhat"] },
  { key: "network", text: ["networkWhat", "networkAddress"] },
];

/** What is said otherwise where there is no email, or not at all. */
const WITHOUT_EMAIL: Readonly<Record<string, string | null>> = { storedEmail: null, whereEmail: null, keptEmail: null, keptCodes: null, keptInactive: "keptInactiveNoEmail", keptLogs: "keptLogsNoEmail" };

export function PrivacyPage() {
  const { state } = useStore();
  const lang = state.language;
  const said = (keys: readonly string[]) => (state.emailOffered ? keys : keys.flatMap((key) => (key in WITHOUT_EMAIL ? (WITHOUT_EMAIL[key] ?? []) : key)));
  return (
    <article className="mkx-prose mkx-privacy" data-testid="privacy-page">
      <PageHeading>{translate(lang, "privacy.title")}</PageHeading>
      <Paragraph>{translate(lang, "privacy.intro")}</Paragraph>
      {SECTIONS.map(({ key, text = [], points = [] }) => (
        <section key={key} aria-labelledby={`privacy-${key}`} data-testid={`privacy-${key}`}>
          <Heading level={2} data-size="sm" id={`privacy-${key}`}>
            {translate(lang, `privacy.${key}`)}
          </Heading>
          {said(text).map((paragraph) => (
            <Paragraph key={paragraph}>{translate(lang, `privacy.${paragraph}`)}</Paragraph>
          ))}
          {points.length > 0 ? (
            <ul className="mkx-points">
              {said(points).map((point) => (
                <li key={point}>{translate(lang, `privacy.${point}`)}</li>
              ))}
            </ul>
          ) : null}
          {key === "yours" && state.mode === "profile" ? (
            <Paragraph>
              <Link to="/settings" className="mkx-inline-target">
                {translate(lang, "settings.title")}
              </Link>
            </Paragraph>
          ) : null}
        </section>
      ))}
    </article>
  );
}
