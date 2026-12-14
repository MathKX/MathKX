import { screen } from "@testing-library/react";
import type userEvent from "@testing-library/user-event";
import type { createFakeApi } from "./fakeApi";

/** Signed in with guest work in the browser: the import fails, and the learner leaves the choice for later. */
export async function decideLater(api: ReturnType<typeof createFakeApi>, user: ReturnType<typeof userEvent.setup>) {
  api.fail.add("importGuest");
  await user.click(await screen.findByTestId("import-add"));
  await user.click(await screen.findByTestId("import-later"));
  api.fail.delete("importGuest");
}
