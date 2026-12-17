// specs/012: ax + c = dx + b. The lesson's both-sides explorer, and practice of 4x + 1 = 2x + 9 with every move on the
// balance as visual help. The service supplies every state and judges every answer; the app draws what it is given.
import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { App } from "../src/App";
import { BothSidesExplorer } from "../src/components/math/BothSidesExplorer";
import { QuestionPrompt, writtenQuestion } from "../src/components/math/MathExpr";
import { BONDS_SKILL, BOTH_SIDES_SKILL, EQUATIONS_SKILL, SKILL, TWO_STEP_SKILL, createFakeApi } from "./fakeApi";

const figure = () => screen.getByTestId("both-sides-explorer");
const button = (id: string) => screen.getByTestId(id) as HTMLButtonElement;
const equation = () => screen.getByTestId("both-sides-equation").textContent?.replace(/\s+/g, "");
const sentence = () => screen.getByTestId("both-sides-sentence").textContent;
const live = () => screen.getByTestId("both-sides-live").textContent;
const boxes = (pan: "left" | "right") => screen.getByTestId(`balance-pan-${pan}`).querySelectorAll(".mkx-balance__unknown:not(.mkx-balance__unknown--aside)").length;

afterEach(() => window.localStorage.clear());

describe("the both-sides explorer", () => {
  it("asks the service for 3x + 2 = x + 8 and starts with boxes on both pans", async () => {
    const api = createFakeApi();
    render(<BothSidesExplorer a={3} c={2} d={1} b={8} lang="en" api={api} />);
    await screen.findByTestId("balance-scale");
    expect(api.calls).toContain("getBothSidesExplorer 3 2 1 8");
    expect(equation()).toBe("3x+2=x+8");
    expect([boxes("left"), boxes("right")]).toEqual([3, 1]);
    expect(screen.getByTestId("balance-pan-left").getAttribute("data-boxes")).toBe("3");
    expect(screen.getByTestId("balance-pan-right").getAttribute("data-boxes")).toBe("1");
    expect(sentence()).toBe(
      "Boxes stand on both pans, and loose weights beside the boxes on the left. Take them off both pans, a box or a weight at a time, so the boxes stand alone on the left.",
    );
    // Sharing waits until the boxes stand alone on the left.
    expect(button("both-sides-deal").disabled).toBe(true);
    expect(button("both-sides-keep").disabled).toBe(true);
    expect(button("both-sides-take-box").disabled).toBe(false);
    expect(button("both-sides-take-weight").disabled).toBe(false);
  });

  it("takes boxes and weights off in either order, then shares, then keeps one box and one group to find x", async () => {
    render(<BothSidesExplorer a={3} c={2} d={1} b={8} lang="en" api={createFakeApi()} />);
    const user = userEvent.setup();
    await screen.findByTestId("balance-scale");

    // A weight first: 3x + 1 = x + 7.
    await user.click(button("both-sides-take-weight"));
    expect(equation()).toBe("3x+1=x+7");
    expect(live()).toBe(
      "Left pan: 3 boxes of x and 1 weights. Right pan: one box of x and 7 weights. The scale is level. Boxes stand on both pans, and loose weights beside the boxes on the left. Take them off both pans, a box or a weight at a time, so the boxes stand alone on the left.",
    );

    // Then the box: 2x + 1 = 7, with the box taken off drawn as an outline on both pans.
    await user.click(button("both-sides-take-box"));
    expect(equation()).toBe("2x+1=7");
    expect(button("both-sides-take-box").disabled).toBe(true);
    expect([boxes("left"), boxes("right")]).toEqual([2, 0]);
    expect(screen.getByTestId("balance-pan-left").querySelectorAll(".mkx-balance__unknown--aside")).toHaveLength(1);
    expect(screen.getByTestId("balance-pan-right").querySelectorAll(".mkx-balance__unknown--aside")).toHaveLength(1);
    expect(live()).toContain("1 loose weights are still beside the boxes.");

    await user.click(button("both-sides-take-weight"));
    expect(equation()).toBe("2x=6");
    expect(button("both-sides-take-weight").disabled).toBe(true);
    expect(button("both-sides-deal").disabled).toBe(false);
    expect(live()).toContain("The boxes stand alone: 2x = 6. Now share the 6 weights into 2 equal groups.");

    for (let i = 0; i < 3; i++) await user.click(button("both-sides-deal"));
    expect(figure().dataset.loose).toBe("0");
    expect(live()).toContain("Every weight is shared. Now keep one box and one group.");

    await user.click(button("both-sides-keep"));
    expect(figure().dataset.solved).toBe("true");
    expect(equation()).toBe("x=3");
    expect(sentence()).toBe("One box balances one group, so x = 3. Check: 3 × 3 + 2 = 11, and 1 × 3 + 8 = 11.");

    await user.click(button("both-sides-undo"));
    expect(figure().dataset.solved).toBe("false");
    await user.click(button("both-sides-reset"));
    expect(equation()).toBe("3x+2=x+8");
    expect(button("both-sides-undo").disabled).toBe(true);
  });

  it("writes two boxes on the right as 2x and takes them off one at a time", async () => {
    render(<BothSidesExplorer a={4} c={1} d={2} b={9} lang="en" api={createFakeApi()} />);
    const user = userEvent.setup();
    await screen.findByTestId("balance-scale");
    expect(equation()).toBe("4x+1=2x+9");
    await user.click(button("both-sides-take-box"));
    expect(equation()).toBe("3x+1=x+9");
    await user.click(button("both-sides-take-box"));
    expect(equation()).toBe("2x+1=9");
    expect(figure().dataset.rightBoxes).toBe("0");
  });

  it("labels its controls as one group with 44-pixel targets, in Norwegian too", async () => {
    render(<BothSidesExplorer a={3} c={2} d={1} b={8} lang="nb" api={createFakeApi()} />);
    const group = await screen.findByRole("group", { name: "Løs med bokser i begge skålene" });
    const buttons = within(group).getAllByRole("button");
    expect(buttons.map((b) => b.textContent)).toEqual(["Ta én boks av begge skålene", "Ta ett lodd av begge skålene", "Gi hver gruppe ett lodd", "Behold én boks og én gruppe", "Angre", "Start på nytt"]);
    expect(buttons.every((b) => b.classList.contains("mkx-target"))).toBe(true);
  });

  it("offers a retry when the service fails", async () => {
    const api = createFakeApi();
    api.fail.add("getBothSidesExplorer");
    render(<BothSidesExplorer a={3} c={2} d={1} b={8} lang="en" api={api} />);
    await screen.findByTestId("visual-failed");
    api.fail.delete("getBothSidesExplorer");
    await userEvent.setup().click(within(screen.getByTestId("visual-failed")).getByRole("button"));
    expect(await screen.findByTestId("balance-scale")).toBeTruthy();
  });
});

describe("the prompt of ax + c = dx + b", () => {
  it("writes and reads one box on the right as x, and more as dx", () => {
    const { unmount } = render(<QuestionPrompt form="both-sides" a={3} b={8} c={2} d={1} lang="en" />);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent?.replace(/\s+/g, "")).toBe("3x+2=x+8");
    expect(screen.getByTestId("prompt-spoken").textContent).toBe("3 times x plus 2 equals x plus 8. What is x?");
    unmount();
    render(<QuestionPrompt form="both-sides" a={4} b={9} c={1} d={2} lang="nb" />);
    expect(screen.getByTestId("prompt").querySelector("math")?.textContent?.replace(/\s+/g, "")).toBe("4x+1=2x+9");
    expect(screen.getByTestId("prompt-spoken").textContent).toBe("4 ganger x pluss 1 er lik 2 ganger x pluss 9. Hva er x?");
    expect(writtenQuestion("en", "both-sides", 3, 8, 2, 1)).toBe("3x + 2 = x + 8");
    expect(writtenQuestion("en", "both-sides", 4, 9, 1, 2)).toBe("4x + 1 = 2x + 9");
  });
});

describe("practice of ax + c = dx + b", () => {
  async function renderBothSides() {
    window.localStorage.clear();
    const api = createFakeApi({ skills: [SKILL, BONDS_SKILL, EQUATIONS_SKILL, TWO_STEP_SKILL, BOTH_SIDES_SKILL] });
    render(<App api={api} initialPath="/practice/algebra.both-sides-equations" />);
    await waitFor(() => expect(screen.getByTestId("prompt").dataset.form).toBe("both-sides"));
    return { api, user: userEvent.setup() };
  }

  const answer = async (user: ReturnType<typeof userEvent.setup>, text: string) => {
    const field = screen.getByTestId("answer");
    await user.clear(field);
    await user.type(field, text);
    await user.click(screen.getByTestId("check"));
    return screen.findByTestId("result");
  };

  it("asks 4x + 1 = 2x + 9, reads it aloud, and names the likely mistake", async () => {
    const { user } = await renderBothSides();
    const prompt = screen.getByTestId("prompt");
    expect(prompt.querySelector("math")?.textContent?.replace(/\s+/g, "")).toBe("4x+1=2x+9");
    expect(within(prompt).getByTestId("prompt-spoken").textContent).toBe("4 ganger x pluss 1 er lik 2 ganger x pluss 9. Hva er x?");
    expect((await answer(user, "8")).textContent).toContain("8 er 9 − 1: Det var riktig å ta bort boksene og loddene.");
    expect((await answer(user, "2")).textContent).toContain("Husk boksene til høyre.");
    expect((await answer(user, "5")).textContent).toContain("Det ser ut som du la til 1.");
    expect((await answer(user, "3")).textContent).toContain("Nesten. Sjekk: Hva er 4 × 3 + 1 og 2 × 3 + 9? De skal være like.");
    await answer(user, "4");
    await waitFor(() => expect(screen.getByTestId("result").getAttribute("data-status")).toBe("correct"));
    expect(screen.getByTestId("result").textContent).toContain("Riktig. x = 4: 4 × 4 + 1 og 2 × 4 + 9 gir samme tall.");
  });

  it("steps through every move in visual help, showing x only on the last step", async () => {
    const { user } = await renderBothSides();
    await user.click(screen.getByTestId("toggle-help"));
    const panel = await screen.findByTestId("help-panel");
    await within(panel).findByTestId("both-sides-step");
    // Before the first step the scale already shows the authored pans: 4 boxes on the left and 2 on the right (PR 66 review).
    expect(within(panel).getByTestId("balance-pan-left").getAttribute("data-boxes")).toBe("4");
    expect(within(panel).getByTestId("balance-pan-right").getAttribute("data-boxes")).toBe("2");

    await user.click(within(panel).getByTestId("help-next"));
    expect((await within(panel).findByTestId("help-step-text")).textContent).toContain(
      "Vekta er i balanse: 4 bokser med x og 1 lodd i venstre skål, 2 bokser med x og 9 lodd i høyre.",
    );
    expect(within(panel).getByTestId("balance-pan-right").getAttribute("data-boxes")).toBe("2");
    await user.click(within(panel).getByTestId("help-next"));
    await waitFor(() => expect(within(panel).getByTestId("balance-pan-right").getAttribute("data-boxes")).toBe("0"));
    expect(within(panel).getByTestId("help-step-text").textContent).toContain("boksene står bare i venstre skål: 2x + 1 = 9.");
    await user.click(within(panel).getByTestId("help-next"));
    await waitFor(() => expect(within(panel).getByTestId("balance-pan-left").getAttribute("data-left")).toBe("0"));
    expect(within(panel).getByTestId("help-step-text").textContent).toContain("boksene står alene: 2x = 8.");
    await user.click(within(panel).getByTestId("help-next"));
    await waitFor(() => expect(within(panel).getByTestId("balance-pan-right").getAttribute("data-each")).toBe("1"));
    expect(panel.textContent).not.toMatch(/x = 4/);

    await user.click(within(panel).getByTestId("help-next"));
    await within(panel).findByTestId("help-revealed");
    expect(within(panel).getByTestId("help-step-text").textContent).toContain("så x = 4. Sjekk: 4 × 4 + 1 = 17, og 2 × 4 + 9 = 17.");
  });

  it("records d with the question, and tells questions that differ only in d apart in My work", async () => {
    const { user } = await renderBothSides();
    await answer(user, "4");
    await waitFor(() => expect(screen.getByTestId("result").getAttribute("data-status")).toBe("correct"));
    const stored = JSON.stringify(Object.values(window.localStorage));
    expect(stored).toContain('\\"d\\":2');
    await user.click(screen.getByRole("link", { name: "Mitt arbeid" }));
    expect((await screen.findAllByTestId("record-question"))[0]?.textContent).toBe("4x + 1 = 2x + 9");
  });
});
