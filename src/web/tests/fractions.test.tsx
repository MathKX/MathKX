// specs/016: fractions. Practice with each form, its visual help, the lessons' explorers, the notice before a lesson, and
// the self-check. The service supplies every number and judges every answer; the app draws them.
import { cleanup, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { EqualFractionsExplorer, FractionExplorer } from "../src/components/math/FractionExplorers";
import { FractionText, fractionWords } from "../src/components/math/Fraction";
import { StepVisual } from "../src/components/math/StepVisual";
import { createFakeApi } from "./fakeApi";
import { fractionSkill } from "./fractionFake";

afterEach(() => {
  cleanup();
  window.localStorage.clear();
  window.history.replaceState(null, "", "/");
});

const BAR = "numbers.fractions.read-a-bar"; // 3/4
const POINT = "numbers.fractions.read-a-point"; // 2/5
const MORE = "numbers.equal-fractions.more-parts"; // 2/3 = ?/6
const ADD = "numbers.adding-fractions.add"; // 2/7 + 3/7

async function practise(definition: string) {
  const skill = fractionSkill(definition);
  render(<App api={createFakeApi({ skills: [skill] })} initialPath={`/practice/${skill.id}`} />);
  await screen.findByTestId("prompt");
  return userEvent.setup();
}

/** What the eye sees, and what a screen reader hears, of a text with fractions in it. */
const seen = (element: HTMLElement) => [...element.querySelectorAll(".mkx-visually-hidden")].reduce((text, hidden) => text.replace(hidden.textContent ?? "", ""), element.textContent ?? "");
const heard = (element: HTMLElement) => {
  const copy = element.cloneNode(true) as HTMLElement;
  copy.querySelectorAll('[aria-hidden="true"]').forEach((hidden) => hidden.remove());
  return copy.textContent ?? "";
};

async function answer(user: ReturnType<typeof userEvent.setup>, text: string) {
  const field = screen.getByTestId("answer");
  await user.clear(field);
  await user.type(field, text);
  await user.click(screen.getByTestId("check"));
  return screen.findByTestId("result");
}

const states = (container: HTMLElement) => within(container).getAllByTestId("fraction-part").map((part) => part.dataset.state);

describe("a fraction in a text", () => {
  it("is written with a slash and heard in words", () => {
    render(<p data-testid="text"><FractionText text="Riktig. 1/2 = 3/6, ikke 5/77 eller -3/4." lang="nb" /></p>);
    expect(seen(screen.getByTestId("text"))).toBe("Riktig. 1/2 = 3/6, ikke 5/77 eller −3/4.");
    expect(heard(screen.getByTestId("text"))).toBe("Riktig. 1 halv = 3 seksdeler, ikke 5 delt på 77 eller minus 3 firedeler.");
    cleanup();
    render(<p data-testid="text"><FractionText text="Ditt svar: 3 / 4, 3⁄4, –1 ⁄ 4, 7" lang="nb" /></p>);
    expect(seen(screen.getByTestId("text"))).toBe("Ditt svar: 3 / 4, 3⁄4, –1 ⁄ 4, 7");
    expect(heard(screen.getByTestId("text"))).toBe("Ditt svar: 3 firedeler, 3 firedeler, minus 1 firedel, 7");
    expect([fractionWords("en", 1, 4), fractionWords("en", 3, 4), fractionWords("en", "?", 6), fractionWords("en", 2, 2)]).toEqual(["1 quarter", "3 quarters", "how many sixths", "2 halves"]);
  });
});

describe("practice", () => {
  it("shows a bar, asks for its fraction, and says how to write one", async () => {
    const user = await practise(BAR);
    const prompt = screen.getByTestId("prompt");
    expect(states(prompt)).toEqual(["coloured", "coloured", "coloured", "plain"]);
    expect(heard(prompt)).toBe("En stripe er delt i 4 like store deler, og 3 av dem er farget. Hvor stor brøk av stripen er farget?");
    const field = screen.getByTestId("answer");
    expect(field.getAttribute("inputmode")).toBe("text");
    expect(document.getElementById(field.getAttribute("aria-describedby")?.split(" ")[0] ?? "")?.textContent).toContain("teller/nevner");

    expect((await answer(user, "4/3")).textContent).toContain("Tallene har byttet plass.");
    expect((await answer(user, "3")).textContent).toContain("3 er bare ett tall.");
    expect((await answer(user, "3/0")).textContent).toContain("Det kan ikke stå 0 under brøkstreken.");
    expect((await answer(user, "tre")).textContent).toContain("Vi kunne ikke lese «tre» som en brøk.");
    const right = await answer(user, "6 / 8");
    expect(right.dataset.status).toBe("correct");
    expect(heard(right)).toContain("6 åttedeler av stripen er farget.");
  });

  it("counts the parts in visual help and writes the fraction on the last step only", async () => {
    const user = await practise(BAR);
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    const marks = async (text: string) => {
      await user.click(within(panel).getByTestId("help-next"));
      await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).toContain(text));
      return within(panel).queryAllByTestId("fraction-mark").length;
    };
    expect(await marks("Tell alle delene.")).toBe(4);
    expect(await marks("Tell delene som er farget.")).toBe(3);
    expect(within(panel).queryByTestId("fraction-name")).toBeNull();
    expect(panel.textContent).not.toContain("3/4");
    expect(await marks("3 av 4 deler er farget, så brøken er")).toBe(0);
    expect(within(panel).getByTestId("fraction-name").querySelector("mfrac")?.textContent).toBe("34");
    expect(within(panel).getByTestId("fraction-bar").getAttribute("aria-label")).toBe("Stripe delt i 4 like store deler. Farget: 3. Brøken er 3 firedeler.");
  });

  it("shows a point on a line from 0 to 1 and hops to it", async () => {
    const user = await practise(POINT);
    expect(screen.getByTestId("fraction-line").dataset).toMatchObject({ parts: "5", point: "2" });
    expect(screen.queryByTestId("fraction-hop")).toBeNull();
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    for (const [hops, names] of [[5, 0], [2, 0], [2, 1]] as const) {
      await user.click(within(panel).getByTestId("help-next"));
      await waitFor(() => expect([within(panel).queryAllByTestId("fraction-hop").length, within(panel).queryAllByTestId("fraction-name").length]).toEqual([hops, names]));
    }
  });

  it("asks for the number above the line in an equal fraction and takes a whole number", async () => {
    const user = await practise(MORE);
    const prompt = screen.getByTestId("prompt");
    expect([...prompt.querySelectorAll("mfrac")].map((f) => [...f.children].map((c) => c.textContent).join("/"))).toEqual(["2/3", "?/6"]);
    expect(screen.getByTestId("prompt-spoken").textContent).toBe("2 tredeler er like mye som hvor mange seksdeler?");
    expect(screen.getByTestId("answer").getAttribute("inputmode")).toBe("numeric");
    expect((await answer(user, "2")).textContent).toContain("Nevneren er endret, så telleren må også endres.");
    expect(seen(await answer(user, "4"))).toContain("Riktig. 2/3 = 4/6.");
  });

  it("adds fractions, and marks the parts added by more than their colour", async () => {
    const user = await practise(ADD);
    expect(screen.getByTestId("prompt-spoken").textContent).toBe("2 sjudeler pluss 3 sjudeler. Hva blir det?");
    expect((await answer(user, "5/14")).textContent).toContain("Delene blir ikke mindre");
    expect(seen(await answer(user, "5"))).toContain("Uten nevner teller 5 hele, ikke deler. Hver del er 1/7 av en hel.");
    expect(seen(await answer(user, "5/7"))).toContain("Riktig. 2/7 + 3/7 = 5/7.");
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    await user.click(within(panel).getByTestId("help-next"));
    await user.click(await within(panel).findByTestId("help-next"));
    await waitFor(() => expect(states(panel)).toEqual(["coloured", "coloured", "added", "added", "added", "plain", "plain"]));
    expect(panel.querySelectorAll(".mkx-fraction__sign")).toHaveLength(3);
  });

  it("keeps the answer in My work as it was written", async () => {
    const user = await practise(BAR);
    await answer(user, "6/8");
    await user.click(screen.getByRole("link", { name: "Mitt arbeid" }));
    await user.click(await screen.findByTestId("progress-questions"));
    const item = await screen.findByTestId("record-item");
    expect(within(item).getByTestId("record-question").textContent).toBe("Stripe med 3 av 4 deler farget");
    expect(seen(item)).toContain("6/8");
    await user.click(within(item).getByTestId("record-question"));
    expect(seen(await screen.findByTestId("replay-submission"))).toContain("6/8 av stripen er farget.");
  });
});

describe("the lessons' figures", () => {
  it("colours parts of a chosen number, and finds the same number on the line", async () => {
    render(<FractionExplorer parts={4} lang="nb" api={createFakeApi()} />);
    const user = userEvent.setup();
    const explorer = await screen.findByTestId("fraction-explorer");
    const sentence = () => seen(screen.getByTestId("fraction-sentence"));
    expect(sentence()).toBe("1 av 4 deler er farget. Det er 1/4.");
    await user.click(screen.getByTestId("fraction-more"));
    expect(screen.getByTestId("fraction-line").dataset).toMatchObject({ parts: "4", point: "2" });
    await user.click(screen.getByTestId("fraction-more"));
    await user.click(screen.getByTestId("fraction-parts-2"));
    expect(explorer.dataset.fraction).toBe("2/2");
    expect(sentence()).toBe("2 av 2 deler er farget. Det er 2/2, og det er det samme som 1.");
    expect(screen.getByTestId("fraction-more")).toHaveProperty("disabled", true);
    await user.click(screen.getByTestId("fraction-fewer"));
    await user.click(screen.getByTestId("fraction-fewer"));
    expect(sentence()).toContain("det samme som 0.");
    expect(screen.getByTestId("fraction-fewer")).toHaveProperty("disabled", true);
  });

  it("cuts every part into more pieces while as much stays coloured", async () => {
    render(<EqualFractionsExplorer a={1} b={2} lang="en" api={createFakeApi()} />);
    const user = userEvent.setup();
    await screen.findByTestId("equal-fractions-explorer");
    expect(seen(screen.getByTestId("fraction-sentence"))).toBe("The bar shows 1/2. Cut each part into more pieces.");
    await user.click(screen.getByTestId("equal-more"));
    await user.click(screen.getByTestId("equal-more"));
    expect(seen(screen.getByTestId("fraction-sentence"))).toBe("Each part is cut into 3 equal pieces. As much is coloured, so 1/2 = 3/6.");
    expect(screen.getAllByTestId("fraction-bar").map((bar) => bar.dataset.parts)).toEqual(["2", "6"]);
    for (let i = 0; i < 3; i++) await user.click(screen.getByTestId("equal-more"));
    expect(screen.getByTestId("equal-more")).toHaveProperty("disabled", true);
  });

  it("offers to try again when a figure cannot be loaded", async () => {
    const api = createFakeApi();
    api.fail.add("getFractionExplorer");
    render(<FractionExplorer parts={4} lang="nb" api={api} />);
    await screen.findByTestId("visual-failed");
    api.fail.clear();
    await userEvent.setup().click(screen.getByRole("button"));
    expect(await screen.findByTestId("fraction-explorer")).toBeTruthy();
  });

  it("steps through a fraction made of fewer parts, and through a difference", async () => {
    const api = createFakeApi();
    const user = userEvent.setup();
    const { unmount } = render(<StepVisual type="equal-fraction" a={6} b={8} c={4} lang="nb" api={api} />);
    await screen.findByTestId("step-visual-equal-fraction");
    await user.click(screen.getByTestId("step-visual-next"));
    const [, joined] = screen.getAllByTestId("fraction-bar");
    expect(joined?.dataset.parts).toBe("4");
    expect(joined?.getAttribute("aria-label")).toBe("Under er den samme stripen, der delene er slått sammen, 2 om gangen.");
    await user.click(screen.getByTestId("step-visual-next"));
    expect(seen(screen.getByTestId("step-visual-text"))).toContain("6 : 2 = 3, så 6/8 = 3/4.");
    unmount();

    render(<StepVisual type="fraction-difference" a={5} b={2} c={8} lang="nb" api={api} />);
    await user.click(await screen.findByTestId("step-visual-next"));
    expect(states(document.body).slice(0, 6)).toEqual(["coloured", "coloured", "coloured", "removed", "removed", "plain"]);
    expect(api.calls).toContain("getVisualSteps fraction-difference 5 2 8");
  });
});

describe("the self-check", () => {
  it("writes the questions, the answers given, and the correct answers", async () => {
    const skill = fractionSkill(BAR);
    const check: CheckDto = {
      id: "numbers.fractions.check",
      version: 1,
      skill: skill.id,
      title: { nb: "Brøk", en: "Fractions" },
      scope: { nb: "Brøk.", en: "Fractions." },
      questions: [{ definition: BAR, version: 1, seed: "1" }, { definition: ADD, version: 1, seed: "1" }],
    };
    render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
    const user = userEvent.setup();
    await user.click(await screen.findByTestId("check-start"));
    await screen.findByTestId("independent-question");
    expect(screen.getByTestId("answer").getAttribute("inputmode")).toBe("text");
    await user.type(screen.getByTestId("answer"), "3/4");
    await user.click(screen.getByTestId("check-save"));
    await waitFor(() => expect(screen.getByTestId("prompt").dataset.form).toBe("fraction-sum"));
    await user.type(screen.getByTestId("answer"), "5/14");
    await user.click(screen.getByTestId("check-save"));
    await screen.findByTestId("check-summary");
    expect(screen.getAllByTestId("check-expression").map(seen)).toEqual(["Stripe med 3 av 4 deler farget", "2/7 + 3/7"]);
    await waitFor(() => expect(screen.getAllByTestId("check-correct-answer").map(seen)).toEqual(["Riktig svar: 3/4", "Riktig svar: 5/7"]));
    expect(screen.getAllByTestId("check-your-answer").map(heard)).toEqual(["Ditt svar: 3 firedeler", "Ditt svar: 5 delt på 14"]);
  });
});
