import type ts from "typescript";

export type DuiDiagnosticSeverity = "error" | "warning" | "info";

export interface DuiDiagnostic {
  readonly code: string;
  readonly severity: DuiDiagnosticSeverity;
  readonly message: string;
  readonly file?: string;
  readonly line?: number;
  readonly column?: number;
}

export class DiagnosticBag {
  readonly #items: DuiDiagnostic[] = [];

  public add(diagnostic: DuiDiagnostic): void {
    this.#items.push(diagnostic);
  }

  public error(code: string, message: string, node?: ts.Node): void {
    const source = node?.getSourceFile();
    const position = node && source
      ? source.getLineAndCharacterOfPosition(node.getStart(source))
      : undefined;
    this.add({
      code,
      severity: "error",
      message,
      ...(source ? { file: source.fileName } : {}),
      ...(position ? { line: position.line + 1, column: position.character + 1 } : {}),
    });
  }

  public fromTypeScript(diagnostic: ts.Diagnostic): void {
    const source = diagnostic.file;
    const position = source && diagnostic.start !== undefined
      ? source.getLineAndCharacterOfPosition(diagnostic.start)
      : undefined;
    const flatten = (message: string | ts.DiagnosticMessageChain): string =>
      typeof message === "string"
        ? message
        : [message.messageText, ...(message.next ?? []).map(flatten)].join(" ");
    this.add({
      code: `TS${diagnostic.code}`,
      severity: diagnostic.category === 0 ? "warning" : "error",
      message: flatten(diagnostic.messageText),
      ...(source ? { file: source.fileName } : {}),
      ...(position ? { line: position.line + 1, column: position.character + 1 } : {}),
    });
  }

  public get items(): readonly DuiDiagnostic[] {
    return this.#items;
  }

  public get hasErrors(): boolean {
    return this.#items.some((item) => item.severity === "error");
  }
}

export class DuiCompileError extends Error {
  public constructor(public readonly diagnostics: readonly DuiDiagnostic[]) {
    super(diagnostics.map(formatDiagnostic).join("\n"));
    this.name = "DuiCompileError";
  }
}

export function formatDiagnostic(diagnostic: DuiDiagnostic): string {
  const place = diagnostic.file
    ? `${diagnostic.file}(${diagnostic.line ?? 1},${diagnostic.column ?? 1}): `
    : "";
  return `${place}${diagnostic.severity} ${diagnostic.code}: ${diagnostic.message}`;
}
