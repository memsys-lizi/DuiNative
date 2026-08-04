export type DuiColor = string | Readonly<{ r: number; g: number; b: number; a?: number }>;
export type DuiLength = number | `${number}%` | "auto";
export type DuiDisplay = "flex" | "none";
export type DuiDirection = "row" | "column";
export type DuiAlign = "start" | "center" | "end" | "stretch";

export interface DuiCommand<TArgs extends readonly unknown[] = readonly unknown[]> {
  readonly pending: boolean;
  readonly canExecute: boolean;
  readonly progress?: number;
  readonly error?: Readonly<{ message: string }> | null;
  (...args: TArgs): void;
  with(...args: TArgs): DuiCommand<readonly []>;
  cancel?(): void;
}

export interface DuiLocalValue<T> {
  readonly value: T;
  readonly set: DuiCommand<readonly [value: T]>;
}

export interface DuiLocalStore {
  boolean(key: string, initial: boolean): DuiLocalValue<boolean>;
  string(key: string, initial: string): DuiLocalValue<string>;
  number(key: string, initial: number): DuiLocalValue<number>;
}

export interface DuiViewContext<TModel, TCommands = Record<string, DuiCommand>> {
  readonly model: Readonly<TModel>;
  readonly command: Readonly<TCommands>;
  readonly local: DuiLocalStore;
}

export interface DuiComponentContext<TProps> {
  readonly props: Readonly<TProps>;
}

export type DuiElement = Readonly<{ readonly __duiElement: unique symbol }>;
export type DuiChild = DuiElement | string | number | boolean | null | undefined;
export type DuiComponent<TProps = Record<string, unknown>> = (props: TProps) => DuiElement;

export interface DuiViewDefinition<TModel, TCommands> {
  readonly __model?: TModel;
  readonly __commands?: TCommands;
}

export function defineView<TModel, TCommands = Record<string, DuiCommand>>(
  factory: (context: DuiViewContext<TModel, TCommands>) => DuiElement,
): DuiViewDefinition<TModel, TCommands> {
  return marker(factory) as DuiViewDefinition<TModel, TCommands>;
}

export function defineComponent<TProps>(
  factory: (context: DuiComponentContext<TProps>) => DuiElement,
): DuiComponent<TProps> {
  return marker(factory) as DuiComponent<TProps>;
}

export function css(strings: TemplateStringsArray, ...values: readonly never[]): string {
  void values;
  return strings.join("");
}

interface CommonProps {
  id?: string;
  class?: string;
  key?: string | number;
  center?: boolean;
  visible?: boolean;
  display?: DuiDisplay;
  disabled?: boolean;
  width?: DuiLength;
  height?: DuiLength;
  children?: DuiChild | readonly DuiChild[];
}

interface TextProps extends CommonProps {
  value?: string | number;
  text?: string | number;
  color?: DuiColor;
}

interface ContainerProps extends CommonProps {
  direction?: DuiDirection;
  gap?: number;
  align?: DuiAlign;
}

interface ValueProps<T> extends CommonProps {
  label?: string;
  value: T;
  onChange?: DuiCommand<readonly [value: T]>;
}

interface ToggleProps extends CommonProps {
  label?: string;
  value?: boolean;
  checked?: boolean;
  onChange?: DuiCommand<readonly [value: boolean]>;
}

interface ButtonProps extends CommonProps {
  text: string;
  onClick?: DuiCommand<readonly []>;
  loading?: boolean;
  cancelWhenPending?: boolean;
}

interface SectionProps extends ContainerProps {
  title?: string;
  collapsible?: boolean;
  open?: boolean;
  onOpenChange?: DuiCommand<readonly [open: boolean]>;
}

type SelectProps =
  | (ValueProps<string> & {
      options?: readonly Readonly<{ label: string; value: string }>[];
    })
  | (ValueProps<number> & {
      options?: readonly Readonly<{ label: string; value: number }>[];
    });

interface SliderProps extends ValueProps<number> {
  min?: number;
  max?: number;
  step?: number;
}

interface NumberInputProps extends ValueProps<number> {
  min?: number;
  max?: number;
  step?: number;
}

interface InputProps extends ValueProps<string> {
  placeholder?: string;
  error?: string | null;
}
export const Section = component<SectionProps>("Section");
export const Row = component<ContainerProps>("Row");
export const Column = component<ContainerProps>("Column");
export const Text = component<TextProps>("Text");
export const Button = component<ButtonProps>("Button");
export const Toggle = component<ToggleProps>("Toggle");
export const Slider = component<SliderProps>("Slider");
export const NumberInput = component<NumberInputProps>("NumberInput");
export const TextInput = component<InputProps>("TextInput");
export const Select = component<SelectProps>("Select");

export const If = component<CommonProps & { when: boolean }>("If");
export function For<T>(
  props: Omit<CommonProps, "children"> & {
    each: readonly T[];
    key: keyof T & string;
    children: (item: T) => DuiElement;
  },
): DuiElement {
  return marker(props) as DuiElement;
}
export const Switch = component<CommonProps & { value: unknown }>("Switch");
export const Case = component<CommonProps & { value?: unknown; default?: boolean }>("Case");

export const format = Object.freeze({
  number: (value: number, digits = 0): string => value.toFixed(digits),
  percent: (value: number): string => `${Math.round(value * 100)}%`,
  duration: (value: number): string => String(value),
});

export const math = Object.freeze({
  clamp: (value: number, min: number, max: number): number => Math.min(max, Math.max(min, value)),
});

export const i18n = Object.freeze({
  text: (key: string): string => key,
});

export const asset = Object.freeze({
  image: (path: string): string => path,
  font: (path: string): string => path,
});

function component<TProps>(name: string): DuiComponent<TProps> {
  return Object.assign(
    (_props: TProps) => marker(name) as DuiElement,
    { displayName: name },
  );
}

function marker(value: unknown): unknown {
  return Object.freeze({ __duiCompilerMarker: value });
}
