import type { DuiElement } from "./index.js";

export const Fragment = Symbol.for("DuiNative.Fragment");

export function jsx(): DuiElement {
  return Object.freeze({ __duiElement: Symbol.for("DuiNative.Element") }) as unknown as DuiElement;
}

export const jsxs = jsx;
export const jsxDEV = jsx;

export namespace JSX {
  export type Element = DuiElement;
  export interface ElementChildrenAttribute {
    children: unknown;
  }
  export interface IntrinsicAttributes {
    key?: string | number;
  }
  export interface IntrinsicElements {
    [name: string]: Record<string, unknown>;
  }
}
