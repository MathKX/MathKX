// A text field that says at once why the service refused what was typed (specs/007): the error is announced, and the focus
// goes to the field.
import { useEffect, useRef, type HTMLInputAutoCompleteAttribute } from "react";
import { Textfield } from "@digdir/designsystemet-react";

interface FormFieldProps {
  label: string;
  description?: string | undefined;
  type?: "text" | "password" | "email";
  value: string;
  onChange: (value: string) => void;
  autoComplete: HTMLInputAutoCompleteAttribute;
  autoCapitalize?: "characters" | "none";
  inputMode?: "numeric";
  /** The field takes the focus when it appears, because the learner asked for it with a button that is now gone. */
  autoFocus?: boolean;
  error?: string | undefined;
  "data-testid": string;
}

export function FormField({ onChange, error, "data-testid": testId, ...input }: FormFieldProps) {
  const field = useRef<HTMLInputElement>(null);
  const refused = error !== undefined;
  useEffect(() => {
    if (refused) field.current?.focus();
  }, [refused]);
  return (
    <div>
      <Textfield {...input} ref={field} onChange={(e) => onChange(e.currentTarget.value)} spellCheck={false} error={error} data-size="md" data-testid={testId} />
      {/* After Enter the focus is in the field already, so moving it there would say nothing. */}
      <div role="alert" className="mkx-visually-hidden" data-testid={`${testId}-alert`}>
        {error}
      </div>
    </div>
  );
}
