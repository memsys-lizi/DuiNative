import {
  createConnection,
  DiagnosticSeverity,
  ProposedFeatures,
  TextDocuments,
  TextDocumentSyncKind,
  type Diagnostic,
  type InitializeResult,
} from "vscode-languageserver/node.js";
import { TextDocument } from "vscode-languageserver-textdocument";
import { compileDuiSource } from "./compiler.js";
import { DuiCompileError } from "./diagnostics.js";

export function startLanguageServer(): void {
  const connection = createConnection(ProposedFeatures.all);
  const documents = new TextDocuments(TextDocument);
  connection.onInitialize((): InitializeResult => ({
    capabilities: {
      textDocumentSync: TextDocumentSyncKind.Incremental,
    },
  }));
  const validate = (document: TextDocument): void => {
    const diagnostics: Diagnostic[] = [];
    try {
      compileDuiSource(document.getText(), uriToPath(document.uri));
    } catch (error) {
      if (error instanceof DuiCompileError) {
        for (const item of error.diagnostics) {
          diagnostics.push({
            severity: item.severity === "warning"
              ? DiagnosticSeverity.Warning
              : DiagnosticSeverity.Error,
            code: item.code,
            source: "duic",
            message: item.message,
            range: {
              start: {
                line: Math.max(0, (item.line ?? 1) - 1),
                character: Math.max(0, (item.column ?? 1) - 1),
              },
              end: {
                line: Math.max(0, (item.line ?? 1) - 1),
                character: Math.max(1, item.column ?? 1),
              },
            },
          });
        }
      } else {
        diagnostics.push({
          severity: DiagnosticSeverity.Error,
          source: "duic",
          message: error instanceof Error ? error.message : String(error),
          range: {
            start: { line: 0, character: 0 },
            end: { line: 0, character: 1 },
          },
        });
      }
    }
    void connection.sendDiagnostics({ uri: document.uri, diagnostics });
  };
  documents.onDidOpen((event) => validate(event.document));
  documents.onDidChangeContent((event) => validate(event.document));
  documents.onDidClose((event) => {
    void connection.sendDiagnostics({ uri: event.document.uri, diagnostics: [] });
  });
  documents.listen(connection);
  connection.listen();
}

function uriToPath(uri: string): string {
  try {
    return decodeURIComponent(new URL(uri).pathname).replace(/^\/([A-Za-z]:)/, "$1");
  } catch {
    return uri;
  }
}
