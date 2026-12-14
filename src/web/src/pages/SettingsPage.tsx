// A signed-in learner's settings (specs/007 contracts/app.md "Settings"). The page is where "My work" sends a learner who
// wants to take their work with them or remove it; its contents come with slice 7.
import { Paragraph } from "@digdir/designsystemet-react";
import { PageHeading } from "../components/PageHeading";
import { translate } from "../i18n";
import { Link } from "../router";
import { useStore } from "../state/store";

export function SettingsPage() {
  const { state } = useStore();
  const lang = state.language;
  return (
    <section className="mkx-prose" data-testid="settings-page">
      <PageHeading>{translate(lang, "settings.title")}</PageHeading>
      <Paragraph>{translate(lang, "settings.later")}</Paragraph>
      <Paragraph>
        <Link to="/record" className="mkx-inline-target">
          {translate(lang, "nav.record")}
        </Link>
      </Paragraph>
    </section>
  );
}
