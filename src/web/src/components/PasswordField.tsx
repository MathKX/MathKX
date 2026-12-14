// A password field, as the pages that set or ask for one show it (specs/007).
import type { Ref } from "react";
import { Textfield } from "@digdir/designsystemet-react";

interface PasswordFieldProps {
  label: string;
  description?: string;
  value: string;
  onChange: (value: string) => void;
  autoComplete: "current-password" | "new-password";
  error?: string | undefined;
  inputRef?: Ref<HTMLInputElement>;
  "data-testid": string;
}

export function PasswordField({ label, description, value, onChange, autoComplete, error, inputRef, "data-testid": testId }: PasswordFieldProps) {
  return (
    <Textfield
      ref={inputRef}
      label={label}
      description={description}
      type="password"
      value={value}
      onChange={(e) => onChange(e.currentTarget.value)}
      autoComplete={autoComplete}
      error={error}
      data-size="md"
      data-testid={testId}
    />
  );
}

/** The codes that are about the new password itself, and so belong to its field. */
export const isPasswordRule = (code: string | null): code is "too-short" | "too-common" => code === "too-short" || code === "too-common";
