// "I forgot my password or ID" (specs/007 contracts/app.md "Recovery"; US3 scenarios 1 to 3, 5, and 6; T069, T079).
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { App } from "../src/App";
import { LANGUAGE_KEY } from "../src/state/storage";
import { createFakeApi, EMAIL_CODE, RECOVERY_CODES } from "./fakeApi";

const ID = "MKX-7K3P9QXD";
const CODE = RECOVERY_CODES[0]!;
const NEW_PASSWORD = "orchardlantern";
const ADDRESS = "kari@example.no";

async function openRecover(api = createFakeApi({ profiles: "guest" })) {
  window.localStorage.setItem(LANGUAGE_KEY, "en");
  render(<App api={api} initialPath="/sign-in" />);
  const user = userEvent.setup();
  await user.click(await screen.findByRole("link", { name: "I forgot my password or ID" }));
  await screen.findByRole("heading", { level: 1, name: "Forgotten password or ID" });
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
      ["en", "I have none of these", "Then the profile cannot be recovered. It takes the ID and a recovery code, or a confirmed email address"],
      ["nb", "Jeg har ikke noe av dette", "Da kan ikke profilen hentes tilbake. Du trenger ID-en og en gjenopprettingskode, eller en bekreftet e-postadresse"],
    ] as const) {
      window.localStorage.setItem(LANGUAGE_KEY, language);
      const { unmount } = render(<App api={createFakeApi({ profiles: "guest" })} initialPath="/sign-in/recover" />);
      await userEvent.setup().click(await screen.findByText(summary));
      const page = screen.getByTestId("recover-page").textContent;
      expect(page).toContain(truth);
      expect(page).not.toMatch(/support|contact|kontakt|hjelp deg/i);
      await userEvent.setup().click(screen.getByTestId("recover-new"));
      await screen.findByTestId("setup-page");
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

const kept = () => JSON.stringify(window.localStorage) + JSON.stringify(window.sessionStorage) + window.location.href;

describe("a forgotten password, with a code by email", () => {
  async function openEmailWay() {
    const opened = await openRecover();
    await opened.user.click(screen.getByLabelText("My ID and a confirmed email address"));
    return opened;
  }
  async function typeCode(user: ReturnType<typeof userEvent.setup>, code = EMAIL_CODE) {
    await user.type(screen.getByLabelText("Code from the email"), code);
    await user.type(screen.getByLabelText("New password"), NEW_PASSWORD);
    await user.click(screen.getByRole("button", { name: "Change password" }));
  }

  it("is replaced with the ID and the code, and what the page says never tells whether the profile has an address", async () => {
    const { api, user } = await openEmailWay();
    expect(screen.queryByLabelText("New password")).toBeNull(); // not before there is a code to type
    await user.type(screen.getByLabelText("Your ID"), ID);

    await user.click(screen.getByRole("button", { name: "Send a code" }));

    const sent = await screen.findByTestId("recover-sent");
    expect(sent.textContent).toBe("If the profile has a confirmed email address, we have sent a code to it. It can take a few minutes. Look in the spam folder too.");
    expect(document.activeElement).toBe(sent);
    expect(api.calls).toContain(`sendResetCode ${ID} en`);

    await typeCode(user);

    expect(document.activeElement).toBe(await screen.findByTestId("recover-done"));
    expect(api.calls).toContain(`resetByEmail ${ID} en`);
    expect(kept()).not.toMatch(new RegExp(`${ID}|${EMAIL_CODE}|${NEW_PASSWORD}`));
  });

  it("sends another code, and reads the answer again", async () => {
    const { api, user } = await openEmailWay();
    await user.type(screen.getByLabelText("Your ID"), ID);
    await user.click(screen.getByRole("button", { name: "Send a code" }));
    await screen.findByTestId("recover-sent");

    await user.click(screen.getByRole("button", { name: "Send a new code" }));

    await waitFor(() => expect(api.calls.filter((call) => call.startsWith("sendResetCode"))).toHaveLength(2));
    await waitFor(() => expect(document.activeElement).toBe(screen.getByTestId("recover-sent")));
  });

  it("forgets the old code and what was wrong with it when a new one is sent, but not the ID and the password", async () => {
    const { api, user } = await openEmailWay();
    await user.type(screen.getByLabelText("Your ID"), ID);
    await user.click(screen.getByRole("button", { name: "Send a code" }));
    await screen.findByTestId("recover-sent");
    api.refuse.set("resetByEmail", [400, "code-expired"]);
    await typeCode(user, "111111");
    await screen.findByTestId("recover-error");

    await user.click(screen.getByRole("button", { name: "Send a new code" }));

    await waitFor(() => expect(document.activeElement).toBe(screen.getByTestId("recover-sent")));
    expect(screen.queryByTestId("recover-error")).toBeNull();
    expect((screen.getByLabelText("Code from the email") as HTMLInputElement).value).toBe("");
    expect((screen.getByLabelText("Your ID") as HTMLInputElement).value).toBe(ID);
    expect((screen.getByLabelText("New password") as HTMLInputElement).value).toBe(NEW_PASSWORD);
  });

  it("keeps the typed code when a new one could not be sent", async () => {
    const { api, user } = await openEmailWay();
    await user.type(screen.getByLabelText("Your ID"), ID);
    await user.click(screen.getByRole("button", { name: "Send a code" }));
    await user.type(await screen.findByLabelText("Code from the email"), EMAIL_CODE);
    api.fail.add("sendResetCode");

    await user.click(screen.getByRole("button", { name: "Send a new code" }));

    await screen.findByTestId("recover-error");
    expect((screen.getByLabelText("Code from the email") as HTMLInputElement).value).toBe(EMAIL_CODE);
  });

  it.each([
    ["recover-way-email", "recover-id", ID, "sendResetCode", "recover-send-code"],
    ["recover-way-forgotten", "recover-address", ADDRESS, "sendForgottenIds", "recover-send-ids"],
  ] as const)("says before the form that nothing was sent, so the next Tab is at its field (%s)", async (way, field, value, call, button) => {
    const { api, user } = await openRecover();
    await user.click(screen.getByTestId(way));
    await user.type(screen.getByTestId(field), value);
    api.fail.add(call);

    await user.click(screen.getByTestId(button));

    const error = await screen.findByTestId("recover-error");
    expect(document.activeElement?.contains(error)).toBe(true);
    expect(document.activeElement?.getAttribute("role")).toBe("alert");
    await user.tab();
    expect(document.activeElement).toBe(screen.getByTestId(field));
    await user.tab();
    expect(document.activeElement).toBe(screen.getByTestId(button));
  });

  it("takes a code that came earlier without sending another, which would stop it", async () => {
    const { api, user } = await openEmailWay();
    await user.type(screen.getByLabelText("Your ID"), ID);

    await user.click(screen.getByRole("button", { name: "I have a code already" }));

    expect(document.activeElement).toBe(screen.getByLabelText("Code from the email"));
    await typeCode(user);
    await screen.findByTestId("recover-done");
    expect(api.calls.filter((call) => call.startsWith("sendResetCode"))).toEqual([]);
  });

  it("asks for the ID before it sends, because the answer would be the same without one", async () => {
    const { api, user } = await openEmailWay();

    await user.click(screen.getByRole("button", { name: "Send a code" }));

    await waitFor(() => expect(screen.getByTestId("recover-id-alert").textContent).toBe("Write your ID first."));
    expect(document.activeElement).toBe(screen.getByLabelText("Your ID"));
    expect(api.calls.filter((call) => call.startsWith("sendResetCode"))).toEqual([]);
    expect(screen.queryByTestId("recover-sent")).toBeNull();
  });

  it("says what is wrong with a code, and changes nothing", async () => {
    const { api, user } = await openEmailWay();
    await user.click(screen.getByRole("button", { name: "I have a code already" }));
    for (const [code, text] of [
      ["no-match", "That ID and code don't match, or the code no longer works."],
      ["code-expired", "That code no longer works. Send a new one."],
      ["too-many-tries", "Too many tries. Wait a minute, then try again."],
    ] as const) {
      api.refuse.set("resetByEmail", [400, code]);
      await user.click(screen.getByRole("button", { name: "Change password" }));
      await waitFor(() => expect(screen.getByTestId("recover-error").textContent).toBe(text));
      expect(screen.queryByTestId("recover-done")).toBeNull();
    }
  });

  it("does not say that a code was sent when the service could not be reached", async () => {
    const { api, user } = await openEmailWay();
    api.fail.add("sendResetCode");
    await user.type(screen.getByLabelText("Your ID"), ID);

    await user.click(screen.getByRole("button", { name: "Send a code" }));

    expect((await screen.findByTestId("recover-error")).textContent).toBe("MathKX could not be reached. Try again.");
    expect(screen.queryByTestId("recover-sent")).toBeNull();
  });
});

describe("a forgotten ID", () => {
  async function openForgotten() {
    const opened = await openRecover();
    await opened.user.click(screen.getByLabelText("A confirmed email address, but not my ID"));
    return opened;
  }

  it("is sent to the address, and the ID and code in the message make a new password", async () => {
    const { api, user } = await openForgotten();
    await user.type(screen.getByLabelText("Email address"), ` ${ADDRESS} `);

    await user.click(screen.getByRole("button", { name: "Send me my ID" }));

    const sent = await screen.findByTestId("recover-sent");
    expect(sent.textContent).toContain("If this address is on a profile, we have sent it a message."); // whether or not it is (FR-015)
    expect(document.activeElement).toBe(sent);
    expect(api.calls).toContain(`sendForgottenIds ${ADDRESS} en`);

    await user.type(screen.getByLabelText("Your ID"), ID);
    await user.type(screen.getByLabelText("Code from the email"), EMAIL_CODE);
    await user.type(screen.getByLabelText("New password"), NEW_PASSWORD);
    await user.click(screen.getByRole("button", { name: "Change password" }));

    await screen.findByTestId("recover-done");
    expect(api.calls).toContain(`resetByEmail ${ID} en`);
    expect(kept()).not.toMatch(new RegExp(`${ID}|${EMAIL_CODE}|${ADDRESS}`));
  });

  it("is sent to every address the service takes, also one with a quoted part", async () => {
    const { api, user } = await openForgotten();
    await user.type(screen.getByLabelText("Email address"), '"kari@home"@example.no');

    await user.click(screen.getByRole("button", { name: "Send me my ID" }));

    await screen.findByTestId("recover-sent");
    expect(api.calls).toContain('sendForgottenIds "kari@home"@example.no en');
  });

  it("is not asked for with half an address", async () => {
    const { api, user } = await openForgotten();
    await user.type(screen.getByLabelText("Email address"), "kari@example");

    await user.click(screen.getByRole("button", { name: "Send me my ID" }));

    await waitFor(() => expect(screen.getByTestId("recover-address-alert").textContent).toBe("Write a whole email address, like name@example.com."));
    expect(document.activeElement).toBe(screen.getByLabelText("Email address"));
    expect(api.calls.filter((call) => call.startsWith("sendForgottenIds"))).toEqual([]);
  });
});

describe("another way to recover", () => {
  it("waits until the reset under way has its answer, so it is clear which password is in force", async () => {
    const { api, user } = await openRecover();
    api.hold("resetByCode");
    await send(user);
    const other = screen.getByLabelText("My ID and a confirmed email address") as HTMLInputElement;

    expect(other.disabled).toBe(true);
    await user.click(other);
    expect(screen.getByLabelText("Recovery code")).toBeTruthy();

    api.release("resetByCode");
    await screen.findByTestId("recover-done");
    expect(api.calls.filter((call) => call.startsWith("resetBy"))).toHaveLength(1);
  });

  it("can be chosen again after a refusal", async () => {
    const { api, user } = await openRecover();
    api.refuse.set("resetByCode", [400, "no-match"]);
    await send(user);
    await screen.findByTestId("recover-error");
    expect((screen.getByLabelText("My ID and a confirmed email address") as HTMLInputElement).disabled).toBe(false);
  });

  it("keeps the ID and password that were typed, but not what went wrong", async () => {
    const { api, user } = await openRecover();
    api.refuse.set("resetByCode", [400, "no-match"]);
    await send(user);
    await screen.findByTestId("recover-error");

    await user.click(screen.getByLabelText("My ID and a confirmed email address"));

    expect(screen.queryByTestId("recover-error")).toBeNull();
    expect((screen.getByLabelText("Your ID") as HTMLInputElement).value).toBe(ID);
    await user.click(screen.getByRole("button", { name: "I have a code already" }));
    expect((screen.getByLabelText("New password") as HTMLInputElement).value).toBe(NEW_PASSWORD);
  });
});

describe("where the service sends no email (research R8)", () => {
  it("offers the recovery code alone, and the plain truth without one", async () => {
    const { user } = await openRecover(createFakeApi({ profiles: "guest", noEmail: true }));
    expect(screen.queryAllByRole("radio")).toEqual([]);
    expect(screen.getByText("With your ID and a recovery code, you can make a new password.")).toBeTruthy();

    await user.click(screen.getByText("I don't have the ID or the code"));
    expect(screen.getByText(/It takes both the ID and a recovery code/)).toBeTruthy();
    expect(screen.getByTestId("recover-page").textContent).not.toMatch(/email/i);

    await send(user);
    await screen.findByTestId("recover-done");
  });
});
