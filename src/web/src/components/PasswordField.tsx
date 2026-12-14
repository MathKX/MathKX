// A password field, as the pages that set or ask for one show it (specs/007).
import { useEffect, useRef } from "react";
import { Textfield } from "@digdir/designsystemet-react";

interface PasswordFieldProps {
  label: string;
  description?: string;
  value: string;
  onChange: (value: string) => void;
  autoComplete: "current-password" | "new-password";
  /** Why the service refused it. It is announced, and the focus goes to the field. */
  error?: string | undefined;
  "data-testid": string;
}

export function PasswordField({ label, description, value, onChange, autoComplete, error, "data-testid": testId }: PasswordFieldProps) {
  const field = useRef<HTMLInputElement>(null);
  const refused = error !== undefined;
  useEffect(() => {
    if (refused) field.current?.focus();
  }, [refused]);
  return (
    <div>
      <Textfield
        ref={field}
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
      {/* After Enter the focus is in the field already, so moving it there would say nothing. */}
      <div role="alert" className="mkx-visually-hidden" data-testid={`${testId}-alert`}>
        {error}
      </div>
    </div>
  );
}

/** The codes that are about the new password itself, and so belong to its field. */
export const isPasswordRule = (code: string | null): code is "too-short" | "too-common" => code === "too-short" || code === "too-common";
