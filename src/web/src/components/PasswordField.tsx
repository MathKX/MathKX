// A password field, as the pages that set or ask for one show it (specs/007).
import { FormField } from "./FormField";

interface PasswordFieldProps {
  label: string;
  description?: string;
  value: string;
  onChange: (value: string) => void;
  autoComplete: "current-password" | "new-password";
  /** Why the service refused it. */
  error?: string | undefined;
  "data-testid": string;
}

export const PasswordField = (props: PasswordFieldProps) => <FormField type="password" {...props} />;

/** The codes that are about the new password itself, and so belong to its field. */
export const isPasswordRule = (code: string | null): code is "too-short" | "too-common" => code === "too-short" || code === "too-common";
