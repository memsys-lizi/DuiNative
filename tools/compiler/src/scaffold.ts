import { mkdir, readFile, writeFile } from "node:fs/promises";
import path from "node:path";
import { DUI_TOOL_VERSION } from "./version.js";

export async function createProject(directory: string): Promise<void> {
  const root = path.resolve(directory);
  await initializeProject(root, true);
  await writeNew(path.join(root, "UI", "Main.dui.tsx"), `import {
  AppShell,
  Button,
  Page,
  Section,
  Text,
  defineView,
} from "@duinative/native";

interface MainModel {
  readonly title: string;
}

interface MainCommands {
  readonly close: import("@duinative/native").DuiCommand<readonly []>;
}

export default defineView<MainModel, MainCommands>(({ model, command }) => (
  <AppShell>
    <Page title={model.title}>
      <Section title="DuiNative">
        <Text value="界面已经由 TSX 编译为原生 DUI 文件。" />
        <Button text="关闭" onClick={command.close} />
      </Section>
    </Page>
  </AppShell>
));
`);
}

export async function initializeProject(directory: string, normalizePackageManager = false): Promise<void> {
  const root = path.resolve(directory);
  await mkdir(path.join(root, "UI"), { recursive: true });
  await mkdir(path.join(root, "Assets"), { recursive: true });
  await mkdir(path.join(root, ".vscode"), { recursive: true });
  await writeNew(path.join(root, "dui.config.json"), JSON.stringify({
    rootDir: "UI",
    outDir: "obj/dui",
    packId: path.basename(root),
    version: DUI_TOOL_VERSION,
    assetsDir: "Assets",
  }, null, 2) + "\n");
  await writeNew(path.join(root, "tsconfig.json"), JSON.stringify({
    compilerOptions: {
      target: "ES2022",
      module: "ESNext",
      moduleResolution: "Bundler",
      strict: true,
      jsx: "react-jsx",
      jsxImportSource: "@duinative/native",
      noEmit: true,
      skipLibCheck: true,
    },
    include: ["UI/**/*.dui.tsx", "obj/dui/**/*.d.ts"],
  }, null, 2) + "\n");
  await writeNew(path.join(root, ".vscode", "settings.json"), JSON.stringify({
    "files.associations": { "*.dui.tsx": "typescriptreact" },
    "typescript.enablePromptUseWorkspaceTsdk": true,
  }, null, 2) + "\n");
  await writeNew(path.join(root, ".vscode", "extensions.json"), JSON.stringify({
    recommendations: ["memsys-lizi.duinative-vscode"],
  }, null, 2) + "\n");
  await mergePackageJson(root, normalizePackageManager);
  await mergeGitIgnore(root);
}

interface ModelManifest {
  readonly namespace?: string;
  readonly models: readonly {
    readonly name: string;
    readonly values: readonly { readonly name: string; readonly type: string; readonly nullable?: boolean }[];
    readonly commands: readonly {
      readonly name: string;
      readonly parameters: readonly { readonly name: string; readonly type: string }[];
    }[];
  }[];
}

export async function generateModelTypes(manifestPath: string, outputPath: string): Promise<void> {
  const manifest = JSON.parse(await import("node:fs/promises").then((fs) =>
    fs.readFile(manifestPath, "utf8")
  )) as ModelManifest;
  const lines = [
    'import type { DuiCommand } from "@duinative/native";',
    "",
  ];
  for (const model of manifest.models) {
    lines.push(`export interface ${model.name} {`);
    for (const value of model.values) {
      lines.push(`  readonly ${camel(value.name)}: ${mapType(value.type)}${value.nullable ? " | null" : ""};`);
    }
    lines.push("}", "", `export interface ${model.name}Commands {`);
    for (const command of model.commands) {
      const parameters = command.parameters.map((parameter) =>
        `${camel(parameter.name)}: ${mapType(parameter.type)}`
      ).join(", ");
      lines.push(`  readonly ${camel(command.name)}: DuiCommand<readonly [${parameters}]>;`);
    }
    lines.push("}", "");
  }
  await mkdir(path.dirname(outputPath), { recursive: true });
  await writeFile(outputPath, lines.join("\n"));
}

function camel(value: string): string {
  return value.length === 0 ? value : value[0]!.toLowerCase() + value.slice(1);
}

function mapType(value: string): string {
  const plain = value.replace(/^System\./, "");
  if (["Boolean", "bool"].includes(plain)) return "boolean";
  if (["Byte", "Int16", "Int32", "Int64", "Single", "Double", "Decimal", "int", "float", "double"].includes(plain)) {
    return "number";
  }
  if (["String", "string", "Guid"].includes(plain)) return "string";
  if (plain.endsWith("[]")) return `readonly ${mapType(plain.slice(0, -2))}[]`;
  return plain;
}

async function mergePackageJson(root: string, normalizePackageManager: boolean): Promise<void> {
  const file = path.join(root, "package.json");
  let value: Record<string, unknown> = {};
  try {
    value = JSON.parse(await readFile(file, "utf8")) as Record<string, unknown>;
  } catch (error) {
    if (!isMissing(error)) throw error;
  }
  const scripts = asRecord(value.scripts);
  scripts["dui:check"] ??= "dui check";
  scripts["dui:build"] ??= "dui build";
  scripts["dui:dev"] ??= "dui dev";
  const dependencies = asRecord(value.devDependencies);
  dependencies["@duinative/compiler"] ??= DUI_TOOL_VERSION;
  dependencies["@duinative/native"] ??= DUI_TOOL_VERSION;
  dependencies.typescript ??= "npm:@typescript/typescript6@6.0.2";
  value.name ??= path.basename(root).toLowerCase().replace(/[^a-z0-9._-]+/g, "-");
  value.private ??= true;
  const devEngines = asUnknownRecord(value.devEngines);
  const developmentPackageManager = asUnknownRecord(devEngines.packageManager);
  if (normalizePackageManager) {
    value.packageManager = "pnpm@11.20.0";
    if (Object.keys(developmentPackageManager).length !== 0) {
      developmentPackageManager.name = "pnpm";
      developmentPackageManager.version = "11.20.0";
      devEngines.packageManager = developmentPackageManager;
      value.devEngines = devEngines;
    }
  } else if (value.packageManager === undefined && Object.keys(developmentPackageManager).length === 0) {
    value.packageManager = "pnpm@11.20.0";
  }
  value.scripts = scripts;
  value.devDependencies = dependencies;
  await writeFile(file, JSON.stringify(value, null, 2) + "\n");
}

async function mergeGitIgnore(root: string): Promise<void> {
  const file = path.join(root, ".gitignore");
  let lines: string[] = [];
  try { lines = (await readFile(file, "utf8")).split(/\r?\n/); }
  catch (error) { if (!isMissing(error)) throw error; }
  for (const entry of ["node_modules/", "obj/", ".dui-cache/", "*.duib", "*.duipack"]) {
    if (!lines.includes(entry)) lines.push(entry);
  }
  await writeFile(file, lines.filter((line, index, all) => line.length > 0 || index < all.length - 1).join("\n") + "\n");
}

async function writeNew(file: string, content: string): Promise<void> {
  try { await writeFile(file, content, { flag: "wx" }); }
  catch (error) { if (!isAlreadyExists(error)) throw error; }
}

function asRecord(value: unknown): Record<string, string> {
  return value && typeof value === "object" && !Array.isArray(value)
    ? value as Record<string, string>
    : {};
}

function asUnknownRecord(value: unknown): Record<string, unknown> {
  return value && typeof value === "object" && !Array.isArray(value)
    ? value as Record<string, unknown>
    : {};
}

function isMissing(error: unknown): boolean {
  return error instanceof Error && "code" in error && error.code === "ENOENT";
}

function isAlreadyExists(error: unknown): boolean {
  return error instanceof Error && "code" in error && error.code === "EEXIST";
}
