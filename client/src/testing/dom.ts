import { ComponentFixture } from '@angular/core/testing';

/** Small DOM helpers for component specs ("act" half of Act-Wait-Assert). */
export function query<T extends Element = HTMLElement>(fixture: ComponentFixture<unknown>, selector: string): T {
  const element = (fixture.nativeElement as HTMLElement).querySelector<T>(selector);
  if (!element) throw new Error(`No element matches ${selector}`);
  return element;
}

export function queryAll(fixture: ComponentFixture<unknown>, selector: string): HTMLElement[] {
  return Array.from((fixture.nativeElement as HTMLElement).querySelectorAll<HTMLElement>(selector));
}

export function type(fixture: ComponentFixture<unknown>, selector: string, value: string): void {
  const input = query<HTMLInputElement | HTMLTextAreaElement>(fixture, selector);
  input.value = value;
  input.dispatchEvent(new Event('input'));
  input.dispatchEvent(new Event('blur'));
}

export function select(fixture: ComponentFixture<unknown>, selector: string, value: string): void {
  const element = query<HTMLSelectElement>(fixture, selector);
  element.value = value;
  // Browsers fire both when the user picks an option.
  element.dispatchEvent(new Event('input'));
  element.dispatchEvent(new Event('change'));
}

export function click(fixture: ComponentFixture<unknown>, selector: string): void {
  query(fixture, selector).click();
}

export function submit(fixture: ComponentFixture<unknown>, selector = 'form'): void {
  query<HTMLFormElement>(fixture, selector).dispatchEvent(new Event('submit', { cancelable: true }));
}

export function text(fixture: ComponentFixture<unknown>): string {
  return (fixture.nativeElement as HTMLElement).textContent ?? '';
}
