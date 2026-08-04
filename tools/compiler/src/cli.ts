#!/usr/bin/env node
import { copyFile, mkdir, readFile, rename, unlink } from "node:fs/promises";
import path from "node:path";
import { buildProject, loadConfig } from "./project.js";
import { createDuiPack } from "./pack.js";
import { readDuib } from "./binary.js";
import { formatDiagnostic, DuiCompileError } from "./diagnostics.js";
import { startLanguageServer } from "./lsp.js";
import { startPreview } from "./preview.js";
import { createProject, generateModelTypes, initializeProject } from "./scaffold.js";

const [command = "help", ...args] = process.argv.slice(2);
const cwd = process.cwd();

try {
  switch (command) {
    case "create": {
      await createProject(args[0] ?? ".");
      process.stdout.write(`Created DuiNative project at ${path.resolve(args[0] ?? ".")}\n`);
      break;
    }
    case "init": {
      await initializeProject(args[0] ?? ".");
      process.stdout.write(`Initialized DuiNative development files at ${path.resolve(args[0] ?? ".")}\n`);
      break;
    }
    case "doctor": {
      await runDoctor(cwd);
      break;
    }
    case "check": {
      await buildProject(cwd, false);
      process.stdout.write("DuiNative check succeeded.\n");
      break;
    }
    case "build": {
      const outputs = await buildProject(cwd, true);
      for (const output of outputs) process.stdout.write(`${output}\n`);
      break;
    }
    case "pack": {
      const config = await loadConfig(cwd);
      const outputs = await buildProject(cwd, true);
      const output = path.resolve(args[0] ?? path.join("artifacts", `${config.packId}.duipack`));
      await createDuiPack(config.packId, config.version, outputs, config.assetsDir, output);
      process.stdout.write(`${output}\n`);
      break;
    }
    case "dev": {
      const copyIndex = args.indexOf("--copy-to");
      await runDev(cwd, copyIndex >= 0 ? requiredArg(args[copyIndex + 1], "dui dev --copy-to <directory>") : undefined);
      break;
    }
    case "inspect": {
      const file = requiredArg(args[0], "dui inspect <file.duib>");
      const document = readDuib(new Uint8Array(await readFile(file)));
      process.stdout.write(JSON.stringify(document, null, 2) + "\n");
      break;
    }
    case "preview": {
      await startPreview(requiredArg(args[0], "dui preview <file.duib>"), Number(args[1] ?? 41731));
      break;
    }
    case "generate-model": {
      const input = requiredArg(args[0], "dui generate-model <manifest.json> [output.d.ts]");
      await generateModelTypes(input, args[1] ?? "obj/dui/models.d.ts");
      break;
    }
    case "lsp": {
      startLanguageServer();
      break;
    }
    case "help":
    case "--help":
    case "-h": {
      printHelp();
      break;
    }
    default:
      throw new Error(`Unknown command: ${command}`);
  }
} catch (error) {
  if (error instanceof DuiCompileError) {
    for (const diagnostic of error.diagnostics) {
      process.stderr.write(formatDiagnostic(diagnostic) + "\n");
    }
  } else {
    process.stderr.write((error instanceof Error ? error.stack ?? error.message : String(error)) + "\n");
  }
  process.exitCode = 1;
}

async function runDev(project: string, copyTo?: string): Promise<void> {
  const config = await loadConfig(project);
  let building = false;
  let requested = true;
  const compile = async (): Promise<void> => {
    if (building) {
      requested = true;
      return;
    }
    building = true;
    do {
      requested = false;
      try {
        const outputs = await buildProject(project, true);
        if (copyTo) {
          const target = path.resolve(copyTo);
          await mkdir(target, { recursive: true });
          for (const output of outputs) {
            const relative = path.relative(config.outDir, output);
            if (relative.startsWith("..") || path.isAbsolute(relative)) {
              throw new Error(`DUI0003: 编译输出不在 outDir 中：${output}`);
            }
            await atomicCopy(output, path.join(target, relative));
          }
        }
        process.stdout.write(`[${new Date().toLocaleTimeString()}] built ${outputs.length} view(s)\n`);
      } catch (error) {
        process.stderr.write((error instanceof Error ? error.message : String(error)) + "\n");
      }
    } while (requested);
    building = false;
  };
  await compile();
  const { watch } = await import("node:fs");
  watch(project, { recursive: true }, (_event, file) => {
    if (file?.endsWith(".dui.tsx") || file?.endsWith(".dui.css") || file?.endsWith("dui.config.json")) {
      void compile();
    }
  });
  process.stdout.write("Watching DuiNative sources. Press Ctrl+C to stop.\n");
}

async function atomicCopy(source: string, destination: string): Promise<void> {
  await mkdir(path.dirname(destination), { recursive: true });
  const temporary = `${destination}.${process.pid}.tmp`;
  try {
    await copyFile(source, temporary);
    await rename(temporary, destination);
  } catch (error) {
    try { await unlink(temporary); } catch { /* The temporary file may not exist. */ }
    throw error;
  }
}

async function runDoctor(project: string): Promise<void> {
  const messages: string[] = [];
  const node = process.versions.node;
  messages.push(`OK  Node.js ${node}`);
  if (Number(node.split(".")[0]) < 24) throw new Error("DUI0002: 需要 Node.js 24 或更高版本。");
  await loadConfig(project);
  messages.push("OK  找到 dui.config.json，或可使用默认配置");
  const tsconfig = path.join(project, "tsconfig.json");
  await readFile(tsconfig, "utf8");
  messages.push("OK  找到 tsconfig.json");
  const typeEntry = path.join(project, "node_modules", "@duinative", "native", "dist", "index.d.ts");
  await readFile(typeEntry, "utf8");
  messages.push("OK  VS Code 可读取 @duinative/native 类型");
  await buildProject(project, false);
  messages.push("OK  所有 .dui.tsx 通过 TypeScript 与 DUI 规则检查");
  process.stdout.write(messages.join("\n") + "\nDuiNative 开发环境正常。\n");
}

function requiredArg(value: string | undefined, usage: string): string {
  if (!value) throw new Error(`Usage: ${usage}`);
  return value;
}

function printHelp(): void {
  process.stdout.write(`DuiNative CLI

  dui create [directory]
  dui init [directory]
  dui doctor
  dui generate-model <manifest.json> [output.d.ts]
  dui check
  dui build
  dui pack [output.duipack]
  dui dev [--copy-to <game-mod-ui-directory>]
  dui preview <file.duib> [port]
  dui inspect <file.duib>
  dui lsp --stdio
`);
}
