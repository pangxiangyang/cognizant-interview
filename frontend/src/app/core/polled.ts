import { DestroyRef, Signal, inject, signal } from '@angular/core';
import { errorMessage } from './error-message';

export interface Polled<T> {
  readonly value: Signal<T | undefined>;
  readonly error: Signal<string | null>;
  refresh(): Promise<void>;
  /** Shows a newer value straight away, for example the one an action just returned. */
  set(value: T): void;
}

/**
 * Loads something now and again every few seconds while the tab is visible, because the other side
 * of a claim can change it at any time. Must be called while a component is being created.
 */
export function polled<T>(load: () => Promise<T>, everyMs = 5000): Polled<T> {
  const value = signal<T | undefined>(undefined);
  const error = signal<string | null>(null);
  let newest = 0;

  const refresh = async () => {
    const request = ++newest;
    try {
      const result = await load();
      // A slow, older answer must not overwrite a newer one
      if (request !== newest) return;
      value.set(result);
      error.set(null);
    } catch (e) {
      if (request === newest) error.set(errorMessage(e));
    }
  };

  const timer = setInterval(() => {
    if (!document.hidden) void refresh();
  }, everyMs);
  inject(DestroyRef).onDestroy(() => {
    clearInterval(timer);
    newest++;
  });
  void refresh();

  return {
    value: value.asReadonly(),
    error: error.asReadonly(),
    refresh,
    set: (next) => {
      newest++;
      value.set(next);
      error.set(null);
    },
  };
}
