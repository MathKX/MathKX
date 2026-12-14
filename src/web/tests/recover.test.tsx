// "I forgot my password" (specs/007 contracts/app.md "Recovery"; US3 scenarios 1, 5, and 6; T069).
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { App } from "../src/App";
import { LANGUAGE_KEY } from "../src/state/storage";
import { createFakeApi, RECOVERY_CODES } from "./fakeApi";

const ID = "MKX-7K3P9QXD";
const CODE = RECOVERY_CODES[0]!;
const NEW_PASSWORD = "orchardlantern";

async function openRecover(api = createFakeApi({ profiles: "guest" })) {
  window.localStorage.setItem(LANGUAGE_KEY, "en");
  render(<App api={api} initialPath="/sign-in" />);
  const user = userEvent.setup();
  await user.click(await screen.findByRole("link", { name: "I forgot my password" }));
  await screen.findByRole("heading", { level: 1, name: "Forgotten password" });
  return { api, user };
}

async function send(user: ReturnType<typeof userEvent.setup>, password = NEW_PASSWORD) {
  for (const [label, text] of [
    ["Your ID", ID],
    ["Recovery code", CODE],
    ["New password", password],
  ] as const) {
    await user.clear(screen.getByLabelText(label));
    await user.type(screen.getByLabelText(label), text);
  }
  await user.click(screen.getByRole("button", { name: "Change password" }));
}

describe("a forgotten password", () => {
  it("is replaced with the ID and a recovery code, and the learner then signs in with the new one", async () => {
    const { api, user } = await openRecover();
    expect(window.location.pathname).toBe("/sign-in/recover");

    await send(user);

    const done = await screen.findByTestId("recover-done");
    expect(done.textContent).toBe("The password is changed, and the profile is signed out on every device.");
    expect(document.activeElement).toBe(done);
    expect(api.calls).toContain(`resetByCode ${ID} en`);
    expect(screen.queryByText("Signed in")).toBeNull(); // the reset signs nobody in (FR-016)
    expect(window.location.href).not.toContain(CODE);
    for (const storage of [window.localStorage, window.sessionStorage]) expect(JSON.stringify(storage)).not.toMatch(new RegExp(`${ID}|${CODE}|${NEW_PASSWORD}`));

    await user.click(screen.getByRole("link", { name: "Sign in with your new password" }));
    await screen.findByRole("heading", { level: 1, name: "Sign in" });
  });

  it("says the same for a wrong ID, a wrong code, and a used one, and keeps what was typed across a language switch", async () => {
    const { api, user } = await openRecover();
    api.refuse.set("resetByCode", [400, "no-match"]);

    await send(user);
    expect((await screen.findByTestId("recover-error")).textContent).toBe("That ID and code don't match, or the code has been used before.");

    await user.click(screen.getByTestId("lang-nb"));
    expect(screen.getByTestId("recover-error").textContent).toBe("ID-en og koden passer ikke sammen, eller så er koden brukt før.");
    expect((screen.getByLabelText("Din ID") as HTMLInputElement).value).toBe(ID);
    expect((screen.getByLabelText("Gjenopprettingskode") as HTMLInputElement).value).toBe(CODE);
    expect((screen.getByLabelText("Nytt passord") as HTMLInputElement).value).toBe(NEW_PASSWORD);
  });

  it("shows a refused password at its field, with the focus there", async () => {
    const { api, user } = await openRecover();
    api.refuse.set("resetByCode", [400, "too-common"]);

    await send(user, "password1");

    const field = screen.getByLabelText("New password");
    await waitFor(() => expect(document.activeElement).toBe(field));
    expect(field.getAttribute("aria-invalid")).toBe("true");
    expect(field.closest(".ds-field")!.textContent).toContain("That password is too common. Choose another one.");
    expect(screen.getByTestId("recover-password-alert").textContent).toBe("That password is too common. Choose another one.");
    expect(screen.queryByTestId("recover-error")).toBeNull();
  });

  it("says when there have been too many tries", async () => {
    const { api, user } = await openRecover();
    api.refuse.set("resetByCode", [429, "too-many-tries"]);

    await send(user);

    expect((await screen.findByTestId("recover-error")).textContent).toBe("Too many tries. Wait a minute, then try again.");
  });

  it("does not say that nothing changed when there was no answer", async () => {
    const { api, user } = await openRecover();
    api.fail.add("resetByCode");

    await send(user);

    expect((await screen.findByTestId("recover-error")).textContent).toBe("There was no answer, so the password may have been changed. Try signing in with the new one.");
  });

  it("tells a learner who has neither the plain truth, and never that anyone can help", async () => {
    for (const [language, summary, truth] of [
      ["en", "I don't have the ID or a code", "Then the profile cannot be recovered."],
      ["nb", "Jeg mangler ID-en eller en kode", "Da kan ikke profilen hentes tilbake."],
    ] as const) {
      window.localStorage.setItem(LANGUAGE_KEY, language);
      const { unmount } = render(<App api={createFakeApi({ profiles: "guest" })} initialPath="/sign-in/recover" />);
      await userEvent.setup().click(await screen.findByText(summary));
      const page = screen.getByTestId("recover-page").textContent;
      expect(page).toContain(truth);
      expect(page).not.toMatch(/support|contact|kontakt|hjelp deg/i);
      unmount();
    }
  });

  it("is a guest's page only", async () => {
    for (const profiles of ["unavailable", { learnerId: ID }] as const) {
      const { unmount } = render(<App api={createFakeApi({ profiles })} initialPath="/sign-in/recover" />);
      await screen.findByTestId("lesson-list");
      expect(screen.queryByTestId("recover-page")).toBeNull();
      unmount();
    }
  });

  it("is open to a learner the service signed out, who comes back to where they were", async () => {
    window.localStorage.setItem(LANGUAGE_KEY, "en");
    const api = createFakeApi({ profiles: { learnerId: ID } });
    render(<App api={api} initialPath="/settings" />);
    const user = userEvent.setup();
    await screen.findByTestId("devices-count");
    api.expire();
    await user.type(screen.getByTestId("codes-password"), "forgotten");
    await user.click(screen.getByTestId("codes-submit"));
    await user.click(await screen.findByTestId("session-ended-sign-in"));
    await user.click(await screen.findByTestId("sign-in-forgot"));

    await send(user);
    await user.click(await screen.findByTestId("recover-sign-in"));
    await user.type(await screen.findByTestId("sign-in-id"), ID);
    await user.type(screen.getByTestId("sign-in-password"), NEW_PASSWORD);
    await user.click(screen.getByTestId("sign-in-submit"));

    await screen.findByTestId("settings-page");
    expect(window.location.pathname).toBe("/settings");
  });
});
