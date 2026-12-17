// Where the keyboard goes when a notice above the page is closed, since its button is gone (specs/007 FR-038): to the page's
// own heading, which is next. Not every page's heading can have the focus otherwise.
export function focusPage() {
  const heading = document.querySelector<HTMLElement>("#main h1");
  if (!heading) return;
  if (!heading.hasAttribute("tabindex")) heading.tabIndex = -1;
  heading.focus();
}
