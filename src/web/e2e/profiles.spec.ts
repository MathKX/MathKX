// The end-to-end checks of specs/007 (T097), against the real service, its database, and the built app: the same work on
// a second device (SC-001, SC-003), everything by keyboard (SC-008), nothing left after signing out (SC-005), and the
// touch targets (FR-038). They need profiles on; see README.md.
import { readdir, readFile } from "node:fs/promises";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { expect, test, type Locator, type Page } from "@playwright/test";
import { tabToControl } from "./focus";

type Lang = "nb" | "en";
const LANGS: readonly Lang[] = ["nb", "en"];

const LESSON = "/lessons/number-bonds-to-ten";
const CHECK = "numbers.addition.check-within-20";
const PASSWORD = "blue horses run far";
const NEW_PASSWORD = "seven quiet lakes";

const TEXT = {
  nb: {
    create: "Opprett en profil",
    signIn: "Logg inn",
    record: "Mitt arbeid",
    lessons: "Leksjoner",
    titles: { settings: "Innstillinger – MathKX", replay: "Oppgave fra Mitt arbeid – MathKX" },
    steps: ["Steg 1 av 4 Velg et passord", "Steg 2 av 4 Ta vare på innloggingen din", "Steg 3 av 4 Vil du legge til en e-postadresse?", "Steg 4 av 4 Profilen er klar"],
    tooShort: "Passordet må ha minst 8 tegn.",
    mismatch: "De to passordene er ikke like.",
    savedFirst: "Lagre ID-en først, og kryss av her.",
    noMatch: "ID-en og passordet passer ikke sammen.",
    recover: "Glemt passordet eller ID-en",
    wrongCode: "ID-en og koden passer ikke sammen, eller så er koden brukt før.",
    recovered: "Passordet er byttet, og profilen er logget ut på alle enheter.",
    lessonViewed: "vist én gang",
    unfinished: "Ikke ferdig, på oppgave 2 av 4",
    position: "Oppgave 2 av 4",
  },
  en: {
    create: "Create a profile",
    signIn: "Sign in",
    record: "My work",
    lessons: "Lessons",
    titles: { settings: "Settings – MathKX", replay: "A question from My work – MathKX" },
    steps: ["Step 1 of 4 Choose a password", "Step 2 of 4 Keep your sign-in details", "Step 3 of 4 Do you want to add an email address?", "Step 4 of 4 Your profile is ready"],
    tooShort: "The password must have at least 8 characters.",
    mismatch: "The two passwords are not the same.",
    savedFirst: "Save the ID first, then check this box.",
    noMatch: "That ID and password don't match.",
    recover: "Forgotten password or ID",
    wrongCode: "That ID and code don't match, or the code has been used before.",
    recovered: "The password is changed, and the profile is signed out on every device.",
    lessonViewed: "viewed once",
    unfinished: "Unfinished, at question 2 of 4",
    position: "Question 2 of 4",
  },
} as const;

/**
 * The folder where the service writes its messages in Development (R8). These tests make profiles and ask for messages, so
 * at another service (MATHKX_E2E_URL) they run only when its folder is named too.
 */
const MAIL = process.env.MATHKX_E2E_MAIL ?? (process.env.MATHKX_E2E_URL ? undefined : fileURLToPath(new URL("../../backend/MathKX.Api/.dev-mail/", import.meta.url)));

test.beforeEach(async ({ request }) => {
  test.skip(!process.env.CI && !MAIL, "set MATHKX_E2E_MAIL to the .dev-mail folder of the service at MATHKX_E2E_URL");
  expect(MAIL, "MATHKX_E2E_MAIL").toBeTruthy();
  const session = (await (await request.get("/api/session")).json()) as { profiles: string };
  // On a contributor's machine these wait for a database. In CI there is one, so there they never pass by not running.
  test.skip(!process.env.CI && session.profiles !== "available", "profiles are off: set ConnectionStrings__Profiles");
  expect(session.profiles).toBe("available");
});

const account = (page: Page) => page.getByTestId("account-bar");
const step = (page: Page, n: 1 | 2 | 3 | 4) => page.getByTestId(`setup-step-${n}`);
/** The ID as setup shows it. */
const shownId = async (page: Page) => {
  const id = /MKX-\w{8}/.exec((await page.getByTestId("setup-id").textContent()) ?? "")?.[0];
  if (!id) throw new Error("no learner ID is shown");
  return id;
};
const shownCodes = async (page: Page) => (await page.getByTestId("recovery-code").allTextContents()).map((code) => code.trim());

async function openIn(page: Page, lang: Lang, path = "/") {
  await page.goto(path);
  await page.getByTestId(`lang-${lang}`).click();
}

/** Setup's first two steps, with the mouse: the learner is then signed in, at the step about an email address. */
async function createProfile(page: Page, lang: Lang) {
  await account(page).getByRole("link", { name: TEXT[lang].create }).click();
  await page.getByTestId("setup-password").fill(PASSWORD);
  await page.getByTestId("setup-password-again").fill(PASSWORD);
  const learnerId = await shownId(page);
  await page.getByTestId("setup-next").click();
  await expect(step(page, 2)).toBeVisible();
  expect(await shownId(page)).toBe(learnerId);
  const codes = await shownCodes(page);
  expect(codes).toHaveLength(10);
  await page.getByTestId("setup-saved").check();
  await page.getByTestId("setup-confirm").click();
  await expect(step(page, 3)).toBeVisible();
  return { learnerId, codes };
}

async function signIn(page: Page, lang: Lang, learnerId: string, password: string) {
  await account(page).getByRole("link", { name: TEXT[lang].signIn }).click();
  await page.getByTestId("sign-in-id").fill(learnerId);
  await page.getByTestId("sign-in-password").fill(password);
  await page.getByTestId("sign-in-submit").click();
  await expect(page.getByTestId("sign-out")).toBeVisible();
}

async function operands(page: Page) {
  const match = /(\d+)\D+(\d+)/.exec((await page.getByTestId("prompt-spoken").textContent()) ?? "");
  if (!match) throw new Error("no operands in the prompt");
  return { a: Number(match[1]), b: Number(match[2]) };
}

/** The code in the message to this address. */
async function codeSentTo(address: string): Promise<string> {
  let code: string | undefined;
  await expect
    .poll(
      async () => {
        const names = (await readdir(MAIL!).catch((): string[] => [])).sort().reverse();
        for (const name of names) {
          const message = await readFile(join(MAIL!, name), "utf8");
          if (message.startsWith(`To: ${address}\n`)) return (code = /: (\d{6})\s/.exec(message)?.[1]);
        }
        return undefined;
      },
      { message: "a message with a code" },
    )
    .toBeDefined();
  return code!;
}

const uniqueAddress = () => `learner.${Date.now().toString(36)}.${Math.random().toString(36).slice(2)}@example.test`;

async function addEmail(page: Page, address: string) {
  await page.getByTestId("email-address").fill(address);
  await page.getByTestId("email-send").click();
  await page.getByTestId("email-code").fill(await codeSentTo(address));
  await page.getByTestId("email-verify").click();
}

test.describe("a profile on two devices", () => {
  /** "My work" in full, with every question shown: what a learner, or a screen reader, finds there. */
  async function workOf(page: Page, lang: Lang) {
    await page.getByRole("link", { name: TEXT[lang].record, exact: true }).first().click();
    await expect(page.getByTestId("skill-group").first()).toBeVisible();
    for (const summary of await page.getByTestId("progress-questions").all()) await summary.click();
    const record = page.getByTestId("record-page");
    await expect(record.getByTestId("record-item")).toHaveCount(2);
    for (const item of await record.getByTestId("record-item").all()) await expect(item).toBeVisible();
    await expect(record.getByTestId("record-item").nth(1)).toHaveAttribute("data-outcome", "correctWithVisualHelp");
    await expect(record.getByTestId("lesson-viewed").first()).toContainText(TEXT[lang].lessonViewed);
    await expect(record.getByTestId("check-run-text")).toHaveText(TEXT[lang].unfinished);
    // The links to a skill's checks load on their own, so one device could have them in the snapshot and the other not.
    const checks = (await (await page.request.get("/api/checks")).json()) as { skill: string }[];
    for (const group of await record.getByTestId("skill-group").all()) {
      const skill = await group.getAttribute("data-skill");
      await expect(group.getByTestId(/^check-entry-/)).toHaveCount(checks.filter((check) => check.skill === skill).length);
    }
    return record.ariaSnapshot();
  }

  /** The service has the screen as it is here: a page opened before that shows what was saved before it (US2, scenario 5). */
  const expectSaved = (page: Page, screen: { draft?: string; helpStep?: number }) =>
    expect.poll(async () => (await (await page.request.get("/api/profile/record")).json()) as object).toMatchObject(screen);

  /** The question in progress, with its draft and its help open at the second step, then the unfinished check. */
  async function expectToGoOn(page: Page, lang: Lang, question: { a: number; b: number }) {
    await page.getByTestId("record-continue").click();
    await expect(page.getByTestId("answer")).toHaveValue("17");
    expect(await operands(page)).toEqual(question);
    await expect(page.getByTestId("toggle-help")).toHaveAttribute("aria-expanded", "true");
    await expect(page.getByTestId("help-panel")).toContainText(/(Steg|Step) 2 /);
    await page.getByRole("link", { name: TEXT[lang].record, exact: true }).first().click();
    await page.getByTestId("check-run-continue").click();
    await expect(page.getByTestId("check-position")).toHaveText(TEXT[lang].position);
  }

  for (const lang of LANGS) {
    test(`1. without email, the work is there after a reload and on a second device (${lang})`, async ({ page, browser }) => {
      await openIn(page, lang);

      // Nothing personal is asked for: only a password, what is ticked, and an address that can be passed over.
      const asked = () => page.locator("main input:visible").evaluateAll((inputs) => [...new Set(inputs.map((input) => (input as HTMLInputElement).type))].sort());
      await account(page).getByRole("link", { name: TEXT[lang].create }).click();
      await expect(page.getByTestId("setup-password")).toBeVisible();
      expect(await asked()).toEqual(["checkbox", "password"]);
      const { learnerId } = await createProfile(page, lang);
      await page.getByTestId("email-without").click();
      await expect(step(page, 4)).toHaveText(TEXT[lang].steps[3]);

      // A lesson viewed, and a question answered with help.
      await page.goto(LESSON);
      await expect(page.getByTestId("lesson-content")).toBeVisible();
      await page.getByTestId("practice-numbers.addition.within-10").click();
      await expect(page.getByTestId("prompt")).toBeVisible();
      const first = await operands(page);
      await page.getByTestId("toggle-help").click();
      await expect(page.getByTestId("help-panel")).toBeVisible();
      await page.getByTestId("answer").fill(String(first.a + first.b));
      await page.getByTestId("check").click();
      await expect(page.getByTestId("result")).toHaveAttribute("data-status", "correct");

      // A check left at its second question.
      await page.goto(`/checks/${CHECK}`);
      await page.getByTestId("check-start").click();
      await page.getByTestId("answer").fill("10");
      await page.getByTestId("check-save").click();
      await expect(page.getByTestId("check-position")).toHaveText(TEXT[lang].position);

      // The next question, with its help open at the second step and a draft, and the learner leaves at once.
      await page.goto("/practice/numbers.addition-within-20");
      await expect(page.getByTestId("result")).toBeVisible();
      await page.getByTestId("another").click();
      await expect(page.getByTestId("result")).toHaveCount(0);
      await expect(page.getByTestId("prompt")).toBeVisible();
      const second = await operands(page);
      await page.getByTestId("toggle-help").click();
      await page.getByTestId("help-next").click();
      await expect(page.getByTestId("help-panel")).toContainText(/(Steg|Step) 1 /);
      await page.getByTestId("help-next").click();
      await expect(page.getByTestId("help-panel")).toContainText(/(Steg|Step) 2 /);
      // Saved a second after the last key, so only leaving saves it here, with the help's own save perhaps still on its way.
      await page.getByTestId("answer").fill("17");
      const address = page.url();
      await page.goto("about:blank");
      await expectSaved(page, { helpStep: 1, draft: "17" });
      await page.goto(address);
      await expect(page.getByTestId("answer")).toHaveValue("17");
      const here = await workOf(page, lang);
      await expectToGoOn(page, lang, second);

      const other = await browser.newContext();
      const device = await other.newPage();
      await openIn(device, lang);
      await signIn(device, lang, learnerId.toLowerCase().replace("-", " "), PASSWORD);
      expect(await workOf(device, lang)).toBe(here);
      await expectToGoOn(device, lang, second);
      await other.close();
    });
  }
});

test.describe("by keyboard only", () => {
  for (const lang of LANGS) {
    test(`2. create a profile, sign out, recover it with a code, and sign in (${lang})`, async ({ page }) => {
      const t = TEXT[lang];
      const press = async (control: Locator, key = "Enter") => {
        await tabToControl(page, control);
        await page.keyboard.press(key);
      };
      const type = async (testId: string, text: string) => {
        await tabToControl(page, page.getByTestId(testId));
        await page.keyboard.press("ControlOrMeta+A");
        await page.keyboard.type(text);
      };
      /** The field has the focus, says what is wrong, and an alert says it too. */
      const expectRefused = async (testId: string, error: string) => {
        await expect(page.getByTestId(testId)).toBeFocused();
        await expect(page.getByTestId(testId)).toHaveAttribute("aria-invalid", "true");
        await expect(page.getByRole("alert").filter({ hasText: error }).first()).toBeAttached();
      };
      const heading = page.getByRole("heading", { level: 1 });

      await page.goto("/");
      await press(page.getByTestId(`lang-${lang}`));

      // Step 1, with a password that is too short, and then one that is typed differently the second time.
      await press(account(page).getByRole("link", { name: t.create }));
      await expect(step(page, 1)).toBeFocused();
      await expect(step(page, 1)).toHaveText(t.steps[0]);
      await type("setup-password", "short");
      await type("setup-password-again", "short");
      await press(page.getByTestId("setup-next"));
      await expectRefused("setup-password", t.tooShort);
      await type("setup-password", PASSWORD);
      await press(page.getByTestId("setup-next"));
      await expectRefused("setup-password-again", t.mismatch);
      await type("setup-password-again", PASSWORD);
      const learnerId = await shownId(page);
      await press(page.getByTestId("setup-next"));

      // Step 2, first without saying that the ID is saved.
      await expect(step(page, 2)).toBeFocused();
      await expect(step(page, 2)).toHaveText(t.steps[1]);
      const [code] = await shownCodes(page);
      await press(page.getByTestId("setup-confirm"));
      await expectRefused("setup-saved", t.savedFirst);
      await page.keyboard.press("Space");
      await expect(page.getByTestId("setup-saved")).toBeChecked();
      await press(page.getByTestId("setup-confirm"));

      // Steps 3 and 4.
      await expect(step(page, 3)).toBeFocused();
      await expect(step(page, 3)).toHaveText(t.steps[2]);
      await press(page.getByTestId("email-without"));
      await expect(step(page, 4)).toBeFocused();
      await expect(step(page, 4)).toHaveText(t.steps[3]);

      await press(page.getByTestId("sign-out"));
      await expect(account(page).getByRole("link", { name: t.signIn })).toBeVisible();
      await expect(heading).toBeFocused();

      // A wrong password, then "I forgot my password or ID".
      await press(account(page).getByRole("link", { name: t.signIn }));
      await expect(heading).toBeFocused();
      await expect(heading).toHaveText(t.signIn);
      await type("sign-in-id", learnerId);
      await type("sign-in-password", NEW_PASSWORD);
      await press(page.getByTestId("sign-in-submit"));
      await expect(page.getByRole("alert").filter({ hasText: t.noMatch })).toBeFocused();
      await press(page.getByTestId("sign-in-forgot"));
      await expect(heading).toBeFocused();
      await expect(heading).toHaveText(t.recover);

      // A code that is not the profile's, then one that is.
      await type("recover-id", learnerId);
      await type("recover-code", "AAAAA-AAAAA");
      await type("recover-password", NEW_PASSWORD);
      await press(page.getByTestId("recover-submit"));
      await expect(page.getByRole("alert").filter({ hasText: t.wrongCode })).toBeFocused();
      await type("recover-code", code!);
      await press(page.getByTestId("recover-submit"));
      await expect(page.getByTestId("recover-done")).toBeFocused();
      await expect(page.getByTestId("recover-done")).toHaveText(t.recovered);

      await press(page.getByTestId("recover-sign-in"));
      await expect(heading).toBeFocused();
      await type("sign-in-id", learnerId);
      await type("sign-in-password", NEW_PASSWORD);
      await press(page.getByTestId("sign-in-submit"));
      await expect(page.getByTestId("sign-out")).toBeVisible();
      await expect(heading).toBeFocused();

      // What stands in place of a page has the focus, again when trying did not help, and then the page has it.
      const RECORD = "**/api/profile/record";
      await page.route(RECORD, (route) => route.abort());
      await page.reload();
      await expect(page.getByTestId("record-failed")).toBeFocused();
      const refused = page.waitForEvent("requestfailed", (request) => request.url().endsWith("/api/profile/record"));
      await press(page.getByTestId("record-failed-retry"));
      await refused;
      await expect(page.getByTestId("record-failed")).toBeFocused();
      await page.unroute(RECORD);
      await press(page.getByTestId("record-failed-retry"));
      await expect(heading).toBeFocused();
      await expect(heading).toHaveText(t.lessons);

      const SESSION = /\/api\/session/;
      await page.route(SESSION, (route) => route.abort());
      await press(page.getByTestId("sign-out"));
      await expect(page.getByTestId("sign-out-failed")).toBeFocused();
      await page.unroute(SESSION);
      await press(page.getByTestId("sign-out-retry"));
      await expect(account(page).getByRole("link", { name: t.signIn })).toBeVisible();
      await expect(heading).toBeFocused();
    });
  }
});

test.describe("signing out", () => {
  /**
   * Where any of these can still be read, in the page or in what the browser keeps for the site. The app has no database or
   * cache there, so one that turns up is named as well: what it holds is not looked at here.
   */
  const leftIn = (page: Page, secrets: readonly string[]) =>
    page.evaluate(async (values) => {
      const places: Record<string, string> = {
        dom: document.documentElement.outerHTML,
        fields: [...document.querySelectorAll("input, textarea")].map((field) => (field as HTMLInputElement).value).join("\n"),
        address: window.location.href + JSON.stringify(window.history.state),
        title: document.title + window.name,
        localStorage: JSON.stringify({ ...window.localStorage }),
        sessionStorage: JSON.stringify({ ...window.sessionStorage }),
        cookies: document.cookie,
      };
      const stores = [...(await indexedDB.databases()).map(({ name }) => `database ${name}`), ...(await caches.keys()).map((name) => `cache ${name}`)];
      const found = Object.entries(places).flatMap(([place, text]) => values.filter((value) => text.toUpperCase().includes(value.toUpperCase())).map((value) => `${value} in ${place}`));
      return [...found, ...stores];
    }, secrets);

  for (const lang of LANGS) {
    test(`3. nothing about the profile is left in either tab (${lang})`, async ({ page, context }) => {
      await openIn(page, lang);
      const { learnerId, codes } = await createProfile(page, lang);
      const email = uniqueAddress();
      await addEmail(page, email);
      await expect(page.getByTestId("setup-email")).toContainText(email);

      // One tab shows a question of the learner's, whose address has its delivery ID.
      const other = await context.newPage();
      await other.goto("/practice/numbers.addition-within-20");
      const { a, b } = await operands(other);
      await other.getByTestId("answer").fill(String(a + b));
      await other.getByTestId("check").click();
      await expect(other.getByTestId("result")).toBeVisible();
      await other.getByRole("link", { name: TEXT[lang].record, exact: true }).first().click();
      await other.getByTestId("progress-questions").click();
      await other.getByTestId("record-question").click();
      await expect(other).toHaveURL(/\/record\/[^/]+$/);
      const deliveryId = decodeURIComponent(new URL(other.url()).pathname.split("/").pop()!);
      await expect(other.getByTestId("account-learner")).toContainText(learnerId);

      // The other shows settings, with the address and new recovery codes.
      await page.goto("/settings");
      await expect(page.getByTestId("email-verified")).toContainText(email);
      await page.getByTestId("codes-password").fill(PASSWORD);
      await page.getByTestId("codes-submit").click();
      await expect(page.getByTestId("recovery-code")).toHaveCount(10);
      const newCodes = await shownCodes(page);

      const secrets = [learnerId, learnerId.replace("MKX-", ""), email, deliveryId, ...codes, ...newCodes];
      const shown = await leftIn(page, secrets); // so the check below can find them
      for (const value of [learnerId, email, newCodes[0]]) expect(shown).toContain(`${value} in dom`);
      expect(await leftIn(other, secrets)).toEqual(expect.arrayContaining([`${learnerId} in dom`, `${deliveryId} in address`]));
      // Each title names its page and nothing of the learner's, even while signed in: the browser's history keeps titles.
      await expect(page).toHaveTitle(TEXT[lang].titles.settings);
      await expect(other).toHaveTitle(TEXT[lang].titles.replay);
      for (const tab of [page, other]) expect((await leftIn(tab, secrets)).filter((found) => found.endsWith(" in title"))).toEqual([]);

      await other.getByTestId("sign-out").click();
      for (const tab of [other, page]) {
        await expect(account(tab).getByRole("link", { name: TEXT[lang].signIn })).toBeVisible();
        await expect(tab.getByTestId("sign-out")).toHaveCount(0);
        expect(await leftIn(tab, secrets)).toEqual([]);
      }
      const cookies = (await context.cookies()).map(({ name, value }) => `${name}=${value}`).join("\n");
      for (const secret of secrets) expect(cookies).not.toContain(secret);

      // Nor does the browser still have the session.
      await page.goto("/record");
      await expect(page.getByTestId("record-empty")).toBeVisible();
      expect(await leftIn(page, secrets)).toEqual([]);
    });
  }
});

test.describe("touch targets", () => {
  /** Every control on the page that is smaller than 44 by 44 pixels. A box to tick or choose has its label as well. */
  const tooSmall = (page: Page) =>
    page.evaluate(() =>
      [...document.querySelectorAll<HTMLElement>("a[href], button, summary, input, select, textarea")].flatMap((control) => {
        if (control.matches(".mkx-skip") || !control.checkVisibility()) return []; // the skip link shows only when it has the focus
        const boxes = [control, ...((control as HTMLInputElement).labels ?? [])].filter((box) => box === control || control.matches("[type=checkbox], [type=radio]")).map((box) => box.getBoundingClientRect());
        const width = Math.max(...boxes.map((box) => box.right)) - Math.min(...boxes.map((box) => box.left));
        const height = Math.max(...boxes.map((box) => box.bottom)) - Math.min(...boxes.map((box) => box.top));
        const round = (n: number) => Math.round(n * 100) / 100;
        return round(width) >= 44 && round(height) >= 44 ? [] : [`${control.dataset.testid ?? control.textContent?.trim() ?? control.tagName}: ${round(width)} x ${round(height)}`];
      }),
    );

  /** In both languages on the same page, since either can have the shorter text. It ends in Norwegian. */
  const expectTargets = async (page: Page, where: string, shown: string) => {
    await expect(page.getByTestId(shown)).toBeVisible();
    for (const lang of ["en", "nb"] as const) {
      await page.getByTestId(`lang-${lang}`).click();
      await expect(page.locator("html")).toHaveAttribute("lang", lang);
      await expect(page.getByTestId(shown)).toBeVisible();
      expect(await tooSmall(page), `${where} (${lang})`).toEqual([]);
    }
  };

  test("4. every control on the profile's screens is at least 44 by 44", async ({ page }) => {
    const lang = "nb";

    await openIn(page, lang, "/privacy");
    await expectTargets(page, "the privacy notice", "account-bar");
    await account(page).getByRole("link", { name: TEXT[lang].create }).click();
    await expectTargets(page, "setup, step 1", "setup-next");
    const { learnerId } = await createProfile(page, lang);
    await expectTargets(page, "setup, step 3", "email-without");
    const email = uniqueAddress();
    await page.getByTestId("email-address").fill(email);
    await page.getByTestId("email-send").click();
    await expectTargets(page, "a code to type", "email-cancel");
    await page.getByTestId("email-code").fill(await codeSentTo(email));
    await page.getByTestId("email-verify").click();
    await expectTargets(page, "setup, step 4", "setup-practise");

    await page.goto("/settings");
    await expectTargets(page, "settings", "email-remove");
    await page.getByTestId("email-change").click();
    await expectTargets(page, "a new address", "email-edit-cancel");
    await page.getByTestId("email-edit-cancel").click();
    await page.getByTestId("email-remove").click();
    await page.getByTestId("delete-open").click();
    await page.getByTestId("codes-password").fill(PASSWORD);
    await page.getByTestId("codes-submit").click();
    await expect(page.getByTestId("email-remove-panel")).toBeVisible();
    await expect(page.getByTestId("delete-panel")).toBeVisible();
    await expectTargets(page, "what settings asks before it changes something", "recovery-codes-done");

    // As a guest again, with work to take into the profile.
    await page.getByTestId("sign-out").click();
    await account(page).getByRole("link", { name: TEXT[lang].signIn }).click();
    await expectTargets(page, "sign-in", "sign-in-forgot");
    await page.getByTestId("sign-in-forgot").click();
    await page.getByTestId("recover-neither").click();
    await expectTargets(page, "recovery with a code", "recover-new");
    await page.getByTestId("recover-way-email").check();
    await page.getByTestId("recover-have-code").click();
    await expectTargets(page, "recovery by email", "recover-email-code");
    await page.getByTestId("recover-way-forgotten").check();
    await expectTargets(page, "a forgotten ID", "recover-send-ids");
    await page.goto(LESSON);
    await expect(page.getByTestId("lesson-content")).toBeVisible();
    await signIn(page, lang, learnerId, PASSWORD);
    await expectTargets(page, "guest work to add", "import-discard");
  });

  test("5. setup's second step too", async ({ page }) => {
    await page.goto("/profile/new");
    await page.getByTestId("setup-password").fill(PASSWORD);
    await page.getByTestId("setup-password-again").fill(PASSWORD);
    await page.getByTestId("setup-next").click();
    await expect(step(page, 2)).toBeFocused(); // also when the app was opened at this address, where no link was followed
    await expectTargets(page, "setup, step 2", "setup-confirm");
  });
});
