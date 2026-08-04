import { cpSync, existsSync, mkdirSync, realpathSync, rmSync } from "node:fs";
import { createRequire } from "node:module";
import path from "node:path";

const root = path.resolve(import.meta.dirname, "..");
const compilerPackage = path.join(root, "node_modules/typescript/package.json");
if (!existsSync(compilerPackage)) {
  process.stderr.write("TypeScript 6 is not installed; skipped VS Code language service preparation.\n");
  process.exit(0);
}

const requireFromCompiler = createRequire(realpathSync(compilerPackage));
const languageServicePackage = requireFromCompiler.resolve("@typescript/old/package.json");
const source = path.join(path.dirname(languageServicePackage), "lib");
const targetRoot = path.join(root, ".typescript-vscode");
const target = path.join(targetRoot, "lib");

// This directory is generated solely from the exact pnpm lock and is ignored
// by Git. Replacing it avoids a mixture of files after TypeScript upgrades.
rmSync(targetRoot, { recursive: true, force: true });
mkdirSync(targetRoot, { recursive: true });
cpSync(source, target, { recursive: true });
process.stdout.write(`Prepared the VS Code TypeScript service at ${target}\n`);
