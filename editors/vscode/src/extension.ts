import { existsSync } from "node:fs";
import path from "node:path";
import * as vscode from "vscode";
import {
  LanguageClient,
  TransportKind,
  type LanguageClientOptions,
  type ServerOptions,
} from "vscode-languageclient/node.js";

let client: LanguageClient | undefined;

export async function activate(context: vscode.ExtensionContext): Promise<void> {
  const output = vscode.window.createOutputChannel("DuiNative");
  context.subscriptions.push(output);
  const cli = resolveCli(context);
  const node = vscode.workspace.getConfiguration("duinative").get<string>("nodePath", "node");
  const server: ServerOptions = {
    command: node,
    args: [cli, "lsp", "--stdio"],
    transport: TransportKind.stdio,
    options: {
      env: {
        ...definedEnvironment(),
        DUINATIVE_TYPES_DIR: path.join(context.extensionPath, "dist", "dui-types"),
      },
    },
  };
  const options: LanguageClientOptions = {
    documentSelector: [{ scheme: "file", language: "typescriptreact", pattern: "**/*.dui.tsx" }],
    outputChannel: output,
  };
  client = new LanguageClient("duinative", "DuiNative Language Server", server, options);
  await client.start();

  context.subscriptions.push(
    vscode.commands.registerCommand("duinative.check", () => runCli(node, cli, "check", output)),
    vscode.commands.registerCommand("duinative.build", () => runCli(node, cli, "build", output)),
    vscode.commands.registerCommand("duinative.preview", async () => {
      const editor = vscode.window.activeTextEditor;
      if (!editor?.document.fileName.endsWith(".dui.tsx")) {
        void vscode.window.showErrorMessage("请先打开一个 .dui.tsx 文件。");
        return;
      }
      await runCli(node, cli, "build", output);
      const name = path.basename(editor.document.fileName).replace(/\.dui\.tsx$/i, ".duib");
      const folder = vscode.workspace.getWorkspaceFolder(editor.document.uri);
      if (!folder) return;
      const binary = path.join(folder.uri.fsPath, "obj", "dui", name);
      const terminal = vscode.window.createTerminal("DuiNative Preview");
      terminal.sendText(`${quote(node)} ${quote(cli)} preview ${quote(binary)}`);
      terminal.show();
    }),
  );
}

export async function deactivate(): Promise<void> {
  if (client) await client.stop();
}

function resolveCli(context: vscode.ExtensionContext): string {
  const configured = vscode.workspace.getConfiguration("duinative").get<string>("compilerPath", "");
  if (configured && existsSync(configured)) return configured;
  const bundled = path.resolve(context.extensionPath, "dist/dui-cli.mjs");
  if (existsSync(bundled)) return bundled;
  const development = path.resolve(context.extensionPath, "../../tools/compiler/dist/src/cli.js");
  if (existsSync(development)) return development;
  return path.resolve(context.extensionPath, "node_modules/@duinative/compiler/dist/src/cli.js");
}

async function runCli(node: string, cli: string, command: string, output: vscode.OutputChannel): Promise<void> {
  const folder = vscode.workspace.workspaceFolders?.[0];
  if (!folder) return;
  output.show(true);
  const execution = new vscode.ProcessExecution(node, [cli, command], {
    cwd: folder.uri.fsPath,
    env: {
      ...definedEnvironment(),
      DUINATIVE_TYPES_DIR: path.join(path.dirname(cli), "dui-types"),
    },
  });
  const task = new vscode.Task(
    { type: "duinative", command },
    folder,
    `DuiNative ${command}`,
    "DuiNative",
    execution,
    "$tsc",
  );
  await vscode.tasks.executeTask(task);
}

function quote(value: string): string {
  return `"${value.replaceAll('"', '\\"')}"`;
}

function definedEnvironment(): Record<string, string> {
  return Object.fromEntries(
    Object.entries(process.env).filter((entry): entry is [string, string] => entry[1] !== undefined),
  );
}
