// What the tests of a topic do on its practice page: open it, answer, and go through the help (specs/077).
import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { expect } from "vitest";
import type { CheckDto } from "../src/api/types";
import { App } from "../src/App";
import { createFakeApi } from "./fakeApi";
import { topicSkill, type TopicFake } from "./topicFake";

export type User = ReturnType<typeof userEvent.setup>;

export async function practise(topic: TopicFake, family: string, lang?: "en") {
  if (lang) window.localStorage.setItem("mathkx.language.v1", lang);
  render(<App api={createFakeApi({ skills: [topicSkill(topic, family)] })} initialPath={`/practice/${topic.skill}`} />);
  await screen.findByTestId("prompt");
  return userEvent.setup();
}

export async function answer(user: User, text: string) {
  const field = screen.getByTestId("answer");
  await user.clear(field);
  await user.type(field, text);
  await user.click(screen.getByTestId("check"));
  return screen.findByTestId("result");
}

/** Every step of the help, each read by `read`; `all` is everything the panel says. */
export async function helpSteps<T>(user: User, count: number, read: (panel: HTMLElement) => T) {
  await user.click(screen.getByTestId("toggle-help"));
  const panel = await screen.findByTestId("help-panel");
  const steps: (T & { all: string })[] = [];
  let previous: string | null = null;
  for (let i = 0; i < count; i++) {
    await user.click(within(panel).getByTestId("help-next"));
    await waitFor(() => expect(within(panel).getByTestId("help-step-text").textContent).not.toBe(previous));
    previous = within(panel).getByTestId("help-step-text").textContent;
    steps.push({ ...read(panel), all: panel.textContent ?? "" });
  }
  return steps;
}

/** The working under a figure, line by line. */
export const working = (panel: HTMLElement) => [...panel.querySelectorAll(".mkx-cuboid__working")].map((line) => line.textContent);

/** Answers the topic's one-question self-check, and gives its summary. */
export async function takeCheck(topic: TopicFake, family: string, given: string) {
  const skill = topicSkill(topic, family);
  const check: CheckDto = { id: `${topic.skill}.check`, version: 1, skill: skill.id, title: skill.name, scope: skill.name, questions: [{ definition: `${topic.skill}.${family}`, version: 1, seed: "1" }] };
  render(<App api={createFakeApi({ skills: [skill], checks: [check] })} initialPath={`/checks/${check.id}`} />);
  const user = userEvent.setup();
  await user.click(await screen.findByTestId("check-start"));
  await screen.findByTestId("independent-question");
  await user.type(screen.getByTestId("answer"), given);
  await user.click(screen.getByTestId("check-save"));
  return screen.findByTestId("check-summary");
}
