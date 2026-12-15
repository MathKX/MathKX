// The field for a six-digit code from an email (specs/007 R3), in settings and in recovery. The system can offer the code
// it finds in a message.
import { translate, type Lang } from "../i18n";
import { FormField } from "./FormField";

interface EmailCodeFieldProps {
  lang: Lang;
  value: string;
  onChange: (value: string) => void;
  autoFocus?: boolean;
  error?: string | undefined;
  "data-testid": string;
}

export const EmailCodeField = ({ lang, ...props }: EmailCodeFieldProps) => (
  <FormField label={translate(lang, "emailCode.label")} description={translate(lang, "emailCode.hint")} autoComplete="one-time-code" inputMode="numeric" {...props} />
);
