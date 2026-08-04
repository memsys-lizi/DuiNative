export const DUIB_FORMAT_VERSION = 1;
export const DUI_RUNTIME_API_VERSION = 1;
export const DUI_COMPONENT_API_VERSION = 1;

export interface SourceLocation {
  readonly file: string;
  readonly line: number;
  readonly column: number;
}

export type DuiConstant =
  | string
  | number
  | boolean
  | null
  | readonly DuiConstant[]
  | Readonly<{ [key: string]: DuiConstant }>;

export type DuiInstruction =
  | Readonly<{ op: "constant"; value: DuiConstant }>
  | Readonly<{ op: "read"; path: string }>
  | Readonly<{ op: "unary"; operator: "!" | "-" | "+" }>
  | Readonly<{ op: "binary"; operator: string }>
  | Readonly<{ op: "conditional" }>
  | Readonly<{ op: "call"; name: string; argumentCount: number }>;

export interface ConstantProperty {
  readonly kind: "constant";
  readonly value: DuiConstant;
}

export interface BindingProperty {
  readonly kind: "binding";
  readonly expression: string;
  readonly dependencies: readonly string[];
  readonly program: readonly DuiInstruction[];
}

export interface CommandProperty {
  readonly kind: "command";
  readonly expression: string;
  readonly dependencies: readonly string[];
  readonly program: readonly DuiInstruction[];
}

export type DuiPropertyValue = ConstantProperty | BindingProperty | CommandProperty;

export interface DuiProperty {
  readonly name: string;
  readonly value: DuiPropertyValue;
  readonly source: SourceLocation;
}

export interface DuiNode {
  readonly id: number;
  readonly type: string;
  readonly parentId: number;
  readonly children: readonly number[];
  readonly properties: readonly DuiProperty[];
  readonly source: SourceLocation;
  readonly templateScope?: string;
}

export interface DuiLocalState {
  readonly name: string;
  readonly key: string;
  readonly valueType: "boolean" | "string" | "number";
  readonly initialValue: boolean | string | number;
  readonly source: SourceLocation;
}

export interface DuiStyleRule {
  readonly selector: string;
  readonly declarations: Readonly<Record<string, string>>;
  readonly sourceLine: number;
}

export interface DuiDocument {
  readonly formatVersion: number;
  readonly runtimeApiVersion: number;
  readonly componentApiVersion: number;
  readonly sourceFile: string;
  readonly viewName: string;
  readonly nodes: readonly DuiNode[];
  readonly roots: readonly number[];
  readonly localStates: readonly DuiLocalState[];
  readonly styles: readonly DuiStyleRule[];
  readonly sourceHash: string;
}

export interface DuiPackManifest {
  readonly formatVersion: 1;
  readonly id: string;
  readonly version: string;
  readonly runtimeApiVersion: number;
  readonly componentApiVersion: number;
  readonly views: readonly string[];
  readonly resources: readonly string[];
  readonly createdUtc: string;
}
