// The privacy notice and the link to it (specs/007 FR-034, US6 scenario 4; T095). The link from setup's first step is
// tested in setup.test.tsx.
import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { App } from "../src/App";
import { en } from "../src/i18n/en";
import { LANGUAGE_KEY } from "../src/state/storage";
import { createFakeApi, type FakeOptions } from "./fakeApi";

async function open(path: string, profiles: FakeOptions["profiles"] = "guest", language = "en", noEmail = false) {
  window.localStorage.setItem(LANGUAGE_KEY, language);
  render(<App api={createFakeApi({ profiles, noEmail })} initialPath={path} />);
  return userEvent.setup();
}

/** The six points of the specification, by the section that says it. */
const POINTS: Record<string, [section: string, says: RegExp][]> = {
  en: [
    ["stored", /Your ID\..*Your password.*Your email address, if.*Your work:.*Your sign-ins/s],
    ["notStored", /name, your age, or your school.*what kind of device/s],
    ["guest", /which question it is, what you wrote, and a random number.*does not store it/s],
    ["where", /in Norway.*within the EU\/EEA/s],
    ["kept", /24 hours.*7 days.*15 minutes.*30 minutes.*30 days.*90 days.*7 days.*7 more days.*3 years.*30 days before.*logs are deleted after 30 days/s],
    ["yours", /download your work or delete your profile/],
    ["network", /does not make you invisible online/],
  ],
  nb: [
    ["stored", /ID-en din\..*Passordet.*E-postadressen din, hvis.*Arbeidet ditt:.*Innloggingene dine/s],
    ["notStored", /navn, alder eller skole.*hva slags enhet/s],
    ["guest", /hvilken oppgave det er, det du skrev, og et tilfeldig nummer.*lagrer det ikke/s],
    ["where", /i Norge.*innenfor EU\/EØS/s],
    ["kept", /24 timer.*7 dager.*15 minutter.*30 minutter.*30 dager.*90 dager.*7 dager.*7 dager til.*3 år.*30 dager før.*logger blir slettet etter 30 dager/s],
    ["yours", /laste ned arbeidet ditt eller slette profilen/],
    ["network", /ikke usynlig på nettet/],
  ],
};

describe("the privacy notice", () => {
  it.each(["en", "nb"])("says what the specification asks for, in %s", async (language) => {
    await open("/privacy", "guest", language);
    await screen.findByTestId("privacy-page");
    for (const [section, says] of POINTS[language]!) expect(screen.getByTestId(`privacy-${section}`).textContent).toMatch(says);
  });

  it("shows every text it has, those for a service without email only there", async () => {
    await open("/privacy");
    const page = await screen.findByTestId("privacy-page");
    for (const [key, text] of Object.entries(en.privacy)) if (!key.endsWith("NoEmail")) expect(page.textContent, key).toContain(text);
    expect(page.textContent).not.toContain(en.privacy.keptLogsNoEmail);
  });

  it.each([
    ["en", /email|15 minutes/i, /logs are deleted after 30 days/, /3 years, your profile is deleted/],
    ["nb", /e-post|15 minutter/i, /logger blir slettet etter 30 dager/, /3 år, blir profilen slettet/],
  ])("says nothing about email where the service sends none, in %s", async (language, email, logs, inactive) => {
    await open("/privacy", "guest", language, true);
    const page = await screen.findByTestId("privacy-page");
    expect(page.textContent).not.toMatch(email);
    expect(page.textContent).toMatch(logs);
    expect(page.textContent).toMatch(inactive);
  });

  it("is reached from the footer, for a guest and for a signed-in learner, with the focus at its heading", async () => {
    for (const profiles of ["guest", { learnerId: "MKX-7K3P9QXD" }] as const) {
      const user = await open("/", profiles);
      await user.click(within(await screen.findByTestId("footer")).getByRole("link", { name: "Privacy" }));

      expect(document.activeElement).toBe(await screen.findByRole("heading", { level: 1, name: "Privacy" }));
      expect(window.location.pathname).toBe("/privacy");
      expect(screen.queryByRole("link", { name: "Settings" }) !== null).toBe(profiles !== "guest");
      document.body.innerHTML = "";
    }
  });

  it("does not show the ID of the signed-in learner, as its address can be shared", async () => {
    await open("/privacy", { learnerId: "MKX-7K3P9QXD" });
    await screen.findByTestId("privacy-page");
    expect(document.body.innerHTML).not.toContain("MKX-7K3P9QXD");
  });

  it("comes with profiles: without them, there is no link, and its address shows the lessons", async () => {
    await open("/privacy", "unavailable");
    await screen.findByTestId("lesson-list");
    expect(screen.queryByTestId("privacy-page")).toBeNull();
    expect(screen.queryByTestId("footer")).toBeNull();
  });
});
