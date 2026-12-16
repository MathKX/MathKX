// Versioned browser storage with an in-memory fallback. `kept` tells the UI whether the record survives a reload.

export const STORAGE_KEY = "mathkx.guest.v1";
export const SCHEMA_VERSION = 1;

export interface Stored<T> {
  schema: number;
  value: T;
}

export interface Storage<T> {
  load(): { value: T | null; kept: boolean; discarded: boolean };
  save(value: T): boolean;
  clear(): void;
}

export function createStorage<T>(key = STORAGE_KEY, schema = SCHEMA_VERSION): Storage<T> {
  let memory: T | null = null;
  let unsavedOver: string | null | undefined; // what the browser held when `memory` could not be saved over it
  const area = (): globalThis.Storage | null => {
    try {
      return typeof window !== "undefined" ? window.localStorage : null;
    } catch {
      return null;
    }
  };
  return {
    load() {
      const store = area();
      if (!store) return { value: memory, kept: false, discarded: false };
      try {
        const raw = store.getItem(key);
        // The browser is full: what it holds is older, unless another tab has changed it since.
        if (unsavedOver !== undefined && raw === unsavedOver) return { value: memory, kept: false, discarded: false };
        if (!raw) return { value: null, kept: true, discarded: false };
        const parsed = JSON.parse(raw) as Partial<Stored<T>>;
        if (parsed.schema !== schema || parsed.value === undefined) {
          store.removeItem(key);
          return { value: null, kept: true, discarded: true };
        }
        return { value: parsed.value, kept: true, discarded: false };
      } catch {
        return { value: memory, kept: false, discarded: false };
      }
    },
    save(value) {
      memory = value;
      const store = area();
      if (!store) return false;
      try {
        store.setItem(key, JSON.stringify({ schema, value } satisfies Stored<T>));
        unsavedOver = undefined;
        return true;
      } catch {
        try {
          unsavedOver = store.getItem(key);
        } catch {
          // nothing can be read either, and `load` then gives what is in memory
        }
        return false;
      }
    },
    clear() {
      memory = null;
      unsavedOver = undefined;
      try {
        area()?.removeItem(key);
      } catch {
        // storage unavailable: nothing to clear
      }
    },
  };
}

// Per browser, never about a profile (specs/007 R10, SC-005): the language, and the last "Keep me signed in" choice.
export const LANGUAGE_KEY = "mathkx.language.v1";
export const DEVICE_KEY = "mathkx.device.v1";

export interface DeviceSettings {
  keepSignedIn: boolean;
}

type Language = "nb" | "en";
const isLanguage = (value: unknown): value is Language => value === "nb" || value === "en";

function read(key: string): string | null {
  try {
    return typeof window !== "undefined" ? window.localStorage.getItem(key) : null;
  } catch {
    return null;
  }
}

function write(key: string, value: string): void {
  try {
    window.localStorage.setItem(key, value);
  } catch {
    // storage unavailable: the setting lasts for this visit only
  }
}

/**
 * The language to start in: the language key's, or else, once, the guest record's, which then becomes the key's.
 * Norwegian when there is neither.
 */
export function initialLanguage(guestLanguage: Language | undefined): Language {
  const stored = read(LANGUAGE_KEY);
  if (isLanguage(stored)) return stored;
  if (isLanguage(guestLanguage)) {
    write(LANGUAGE_KEY, guestLanguage);
    return guestLanguage;
  }
  return "nb";
}

export function saveLanguage(language: Language): void {
  write(LANGUAGE_KEY, language);
}

export function loadDevice(): DeviceSettings {
  try {
    const parsed = JSON.parse(read(DEVICE_KEY) ?? "null") as Partial<DeviceSettings> | null;
    return { keepSignedIn: parsed?.keepSignedIn === true };
  } catch {
    return { keepSignedIn: false };
  }
}

export function saveDevice(settings: DeviceSettings): void {
  write(DEVICE_KEY, JSON.stringify({ keepSignedIn: settings.keepSignedIn } satisfies DeviceSettings));
}
