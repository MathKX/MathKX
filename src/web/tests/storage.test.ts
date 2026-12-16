import { afterEach, describe, expect, it, vi } from "vitest";
import { DEVICE_KEY, LANGUAGE_KEY, STORAGE_KEY, createStorage, initialLanguage, loadDevice, saveDevice, saveLanguage } from "../src/state/storage";

describe("storage", () => {
  afterEach(() => {
    window.localStorage.clear();
    vi.restoreAllMocks();
  });

  it("round-trips a value under the versioned key", () => {
    const storage = createStorage<{ n: number }>();
    expect(storage.save({ n: 1 })).toBe(true);
    expect(JSON.parse(window.localStorage.getItem(STORAGE_KEY) ?? "{}")).toEqual({ schema: 1, value: { n: 1 } });
    expect(storage.load()).toEqual({ value: { n: 1 }, kept: true, discarded: false });
  });

  it("falls back to memory and reports kept: false when localStorage throws", () => {
    vi.spyOn(Storage.prototype, "setItem").mockImplementation(() => {
      throw new Error("QuotaExceededError");
    });
    vi.spyOn(Storage.prototype, "getItem").mockImplementation(() => {
      throw new Error("SecurityError");
    });
    const storage = createStorage<{ n: number }>();
    expect(storage.save({ n: 2 })).toBe(false);
    expect(storage.load()).toEqual({ value: { n: 2 }, kept: false, discarded: false });
  });

  it("gives the newest value when the browser is full, unless another tab has changed what it holds", () => {
    const storage = createStorage<{ n: number }>();
    storage.save({ n: 1 });
    const full = vi.spyOn(Storage.prototype, "setItem").mockImplementation(() => {
      throw new Error("QuotaExceededError");
    });
    expect(storage.save({ n: 2 })).toBe(false);
    expect(storage.load()).toEqual({ value: { n: 2 }, kept: false, discarded: false });

    full.mockRestore();
    createStorage<{ n: number }>().save({ n: 3 }); // another tab
    expect(storage.load()).toEqual({ value: { n: 3 }, kept: true, discarded: false });

    storage.save({ n: 4 });
    expect(storage.load()).toEqual({ value: { n: 4 }, kept: true, discarded: false });
    storage.clear();
    expect(storage.load().value).toBeNull();
  });

  it("discards an unknown schema version with a flag", () => {
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify({ schema: 99, value: { n: 3 } }));
    const storage = createStorage<{ n: number }>();
    expect(storage.load()).toEqual({ value: null, kept: true, discarded: true });
    expect(window.localStorage.getItem(STORAGE_KEY)).toBeNull();
  });

  it("takes the guest record's language once, as the starting value of the language key (specs/007 R10)", () => {
    expect(window.localStorage.getItem(LANGUAGE_KEY)).toBeNull();
    expect(initialLanguage("en")).toBe("en");
    expect(window.localStorage.getItem(LANGUAGE_KEY)).toBe("en");

    // From then on the key decides, whatever the guest record says.
    expect(initialLanguage("nb")).toBe("en");
    saveLanguage("nb");
    expect(initialLanguage("en")).toBe("nb");
  });

  it("starts in Norwegian with neither a key nor a guest record, and writes nothing then", () => {
    expect(initialLanguage(undefined)).toBe("nb");
    expect(window.localStorage.getItem(LANGUAGE_KEY)).toBeNull();
  });

  it("ignores a language key it does not know", () => {
    window.localStorage.setItem(LANGUAGE_KEY, "fr");
    expect(initialLanguage("en")).toBe("en");
  });

  it("keeps the device setting, off when absent", () => {
    expect(loadDevice()).toEqual({ keepSignedIn: false });
    saveDevice({ keepSignedIn: true });
    expect(loadDevice()).toEqual({ keepSignedIn: true });
    window.localStorage.setItem(DEVICE_KEY, "not json");
    expect(loadDevice()).toEqual({ keepSignedIn: false });
  });

  it("holds nothing about a profile in either key", () => {
    saveLanguage("en");
    saveDevice({ keepSignedIn: true });
    expect(window.localStorage.getItem(LANGUAGE_KEY)).toBe("en");
    expect(JSON.parse(window.localStorage.getItem(DEVICE_KEY) ?? "null")).toEqual({ keepSignedIn: true });
  });

  it("falls back quietly when localStorage throws", () => {
    vi.spyOn(Storage.prototype, "getItem").mockImplementation(() => {
      throw new Error("SecurityError");
    });
    vi.spyOn(Storage.prototype, "setItem").mockImplementation(() => {
      throw new Error("SecurityError");
    });
    expect(initialLanguage("en")).toBe("en");
    expect(loadDevice()).toEqual({ keepSignedIn: false });
    expect(() => saveDevice({ keepSignedIn: true })).not.toThrow();
    expect(() => saveLanguage("en")).not.toThrow();
  });
});
