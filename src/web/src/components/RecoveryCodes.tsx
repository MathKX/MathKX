// A new set of recovery codes, shown once (specs/007 FR-004, FR-013; contracts/app.md "Settings"). The codes are the
// page's own state: they are never in the store, the browser's storage, or an address. The downloaded file leaves the ID
// out, because the ID and one code together are enough to take the profile over.
import { useEffect, useRef } from "react";
import { Alert, Button, Heading, Paragraph } from "@digdir/designsystemet-react";
import { translate, type Lang } from "../i18n";
import { saveTextFile } from "../saveTextFile";

export const RECOVERY_CODES_FILE = "mathkx-recovery-codes.txt";

export function recoveryCodesText(lang: Lang, codes: readonly string[]): string {
  return [translate(lang, "recoveryCodes.fileTitle"), "", ...codes, "", translate(lang, "recoveryCodes.use"), translate(lang, "recoveryCodes.warning"), ""].join("\n");
}

export function RecoveryCodes({ codes, lang, onDone }: { codes: readonly string[]; lang: Lang; onDone: () => void }) {
  const panel = useRef<HTMLDivElement>(null);
  useEffect(() => panel.current?.focus(), []);
  return (
    <div ref={panel} role="group" tabIndex={-1} aria-labelledby="recovery-codes-title" className="mkx-panel mkx-codes" data-testid="recovery-codes">
      <Heading level={3} data-size="xs" id="recovery-codes-title">
        {translate(lang, "recoveryCodes.title")}
      </Heading>
      <Paragraph>{translate(lang, "recoveryCodes.once")}</Paragraph>
      <ul className="mkx-codes__list">
        {codes.map((code) => (
          <li key={code} data-testid="recovery-code">
            {code}
          </li>
        ))}
      </ul>
      <Paragraph>{translate(lang, "recoveryCodes.use")}</Paragraph>
      <Alert data-color="warning" data-size="sm">
        {translate(lang, "recoveryCodes.warning")}
      </Alert>
      <div className="mkx-controls">
        <Button type="button" variant="primary" data-size="md" className="mkx-target" onClick={() => saveTextFile(RECOVERY_CODES_FILE, recoveryCodesText(lang, codes))} data-testid="recovery-codes-download">
          {translate(lang, "recoveryCodes.download")}
        </Button>
        <Button type="button" variant="secondary" data-size="md" className="mkx-target" onClick={onDone} data-testid="recovery-codes-done">
          {translate(lang, "recoveryCodes.saved")}
        </Button>
      </div>
    </div>
  );
}
