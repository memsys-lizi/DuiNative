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
export type DuiPlotSource = Readonly<{ readonly __duiPlotSource: unique symbol }>;
export type DuiMultiPlotSource = Readonly<{ readonly __duiMultiPlotSource: unique symbol }>;
export type DuiLogSource = Readonly<{ readonly __duiLogSource: unique symbol }>;
export type DuiTreeSource = Readonly<{ readonly __duiTreeSource: unique symbol }>;
export type DuiKeySource = Readonly<{ readonly __duiKeySource: unique symbol }>;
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

interface ShellProps extends ContainerProps {
  backdrop?: Readonly<{
    blur?: number;
    saturation?: number;
    tint?: DuiColor;
    quality?: "off" | "low" | "medium" | "high";
  }>;
}

interface PageProps extends ContainerProps {
  title: string;
  subtitle?: string;
}

interface SectionProps extends ContainerProps {
  title?: string;
  collapsible?: boolean;
  open?: boolean;
  onOpenChange?: DuiCommand<readonly [open: boolean]>;
}

interface SidebarProps extends ContainerProps {
  title?: string;
  active?: string;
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

interface RangeSliderProps extends ValueProps<readonly [number, number]> {
  min?: number;
  max?: number;
  step?: number;
}

interface MultiSelectProps extends ValueProps<readonly string[]> {
  options: readonly Readonly<{ label: string; value: string }>[];
  placeholder?: string;
}

interface ProgressProps extends ValueProps<number> {
  min?: number;
  max?: number;
}

interface DialogProps extends ContainerProps {
  title?: string;
  open: boolean;
  closeOnBackdrop?: boolean;
  onClose?: DuiCommand<readonly []>;
}

interface ToastProps extends CommonProps {
  title?: string;
  text: string;
  kind?: "info" | "success" | "warning" | "error";
  onDismiss?: DuiCommand<readonly []>;
}

export interface DuiMenuItem {
  id: string;
  label: string;
  shortcut?: string;
  disabled?: boolean;
  checked?: boolean;
  separatorBefore?: boolean;
}

interface MenuButtonProps extends CommonProps {
  text: string;
  items: readonly Readonly<DuiMenuItem>[];
  onSelect?: DuiCommand<readonly [id: string]>;
}

interface ContextMenuProps extends ContainerProps {
  items: readonly Readonly<DuiMenuItem>[];
  onSelect?: DuiCommand<readonly [id: string]>;
}

interface EmptyStateProps extends CommonProps {
  title: string;
  text?: string;
  actionText?: string;
  onAction?: DuiCommand<readonly []>;
}

interface PlotProps extends CommonProps {
  source: DuiPlotSource | DuiMultiPlotSource;
  label?: string;
}

interface LogViewerProps extends CommonProps {
  source: DuiLogSource;
  rowHeight?: number;
  follow?: boolean;
  filter?: string;
  levels?: readonly ("trace" | "information" | "warning" | "error")[];
  showCopy?: boolean;
}

type TableProps<T> = Omit<CommonProps, "children"> & {
  source: readonly T[];
  rowKey: keyof T & string;
  columns: readonly Readonly<{
    key: keyof T & string;
    label: string;
    width?: number;
    sortable?: boolean;
    resizable?: boolean;
    editable?: "text" | "number";
  }>[];
  rowHeight?: number;
  selectedKey?: string | number;
  onSelectionChange?: DuiCommand<readonly [key: string | number]>;
  sortKey?: keyof T & string;
  sortDirection?: "ascending" | "descending";
  onSort?: DuiCommand<readonly [key: keyof T & string, direction: "ascending" | "descending"]>;
  onCellChange?: DuiCommand<readonly [rowKey: string | number, column: keyof T & string, value: string | number]>;
  onColumnResize?: DuiCommand<readonly [column: keyof T & string, width: number]>;
};

interface TreeProps extends CommonProps {
  source: DuiTreeSource;
  rowHeight?: number;
  onToggle?: DuiCommand<readonly [id: number, expanded: boolean]>;
}

interface KeyViewerProps extends CommonProps {
  source: DuiKeySource;
  columns?: number;
  cellHeight?: number;
}

interface KeyCaptureProps extends ValueProps<string> {
  placeholder?: string;
}

interface TooltipProps extends CommonProps {
  text: string;
}

interface FilePickerProps extends ValueProps<string> {
  buttonText?: string;
  dialogTitle?: string;
}

interface InputProps extends ValueProps<string> {
  placeholder?: string;
  error?: string | null;
}

type VirtualListProps<T> = Omit<CommonProps, "children"> & {
  source: readonly T[];
  key: keyof T & string;
  estimatedRowHeight: number;
  children: (item: T) => DuiElement;
};

export const AppShell = component<ShellProps>("AppShell");
export const Backdrop = component<ShellProps>("Backdrop");
export const Sidebar = component<SidebarProps>("Sidebar");
export const Header = component<ContainerProps>("Header");
export const SearchBar = component<InputProps>("SearchBar");
export const Page = component<PageProps>("Page");
export const NavigationGroup = component<SectionProps>("NavigationGroup");
export const Breadcrumb = component<TextProps>("Breadcrumb");
export const StatusBar = component<ContainerProps>("StatusBar");
export const Section = component<SectionProps>("Section");
export const Form = component<ContainerProps>("Form");
export const FormRow = component<ContainerProps>("FormRow");
export const Row = component<ContainerProps>("Row");
export const Column = component<ContainerProps>("Column");
export const Text = component<TextProps>("Text");
export const Button = component<ButtonProps>("Button");
export const Toggle = component<ToggleProps>("Toggle");
export const Slider = component<SliderProps>("Slider");
export const RangeSlider = component<RangeSliderProps>("RangeSlider");
export const NumberInput = component<NumberInputProps>("NumberInput");
export const TextInput = component<InputProps>("TextInput");
export const Select = component<SelectProps>("Select");
export const MultiSelect = component<MultiSelectProps>("MultiSelect");
export const ColorPicker = component<ValueProps<string>>("ColorPicker");
export const KeyCapture = component<KeyCaptureProps>("KeyCapture");
export const FilePicker = component<FilePickerProps>("FilePicker");
export const Tooltip = component<TooltipProps>("Tooltip");
export const Toast = component<ToastProps>("Toast");
export const Dialog = component<DialogProps>("Dialog");
export const MenuButton = component<MenuButtonProps>("MenuButton");
export const ContextMenu = component<ContextMenuProps>("ContextMenu");
export const Progress = component<ProgressProps>("Progress");
export const Spinner = component<CommonProps>("Spinner");
export const EmptyState = component<EmptyStateProps>("EmptyState");
export const ErrorText = component<TextProps>("ErrorText");
export function Table<T>(props: TableProps<T>): DuiElement {
  return marker(props) as DuiElement;
}
export const Tree = component<TreeProps>("Tree");
export const Inspector = component<ContainerProps>("Inspector");
export const LogViewer = component<LogViewerProps>("LogViewer");
export const Plot = component<PlotProps>("Plot");
export const KeyViewer = component<KeyViewerProps>("KeyViewer");
export function VirtualList<T>(props: VirtualListProps<T>): DuiElement {
  return marker(props) as DuiElement;
}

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
