import { execFileSync, execSync } from "node:child_process";
import { mkdtempSync, mkdirSync, readFileSync, readdirSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import path from "node:path";

const root = path.resolve(import.meta.dirname, "..");
const temporary = mkdtempSync(path.join(tmpdir(), "duinative-portable-"));
const packs = path.join(temporary, "packages");
const project = path.join(temporary, "ExampleMod");

try {
  mkdirSync(packs, { recursive: true });
  run("pnpm", ["pack", "--pack-destination", packs], path.join(root, "packages", "types"));
  run("pnpm", ["pack", "--pack-destination", packs], path.join(root, "tools", "compiler"));

  run(process.execPath, [path.join(root, "tools", "compiler", "dist", "src", "cli.js"), "create", project], root);
  const manifestPath = path.join(project, "package.json");
  const manifest = JSON.parse(readFileSync(manifestPath, "utf8"));
  const nativePack = findPack("duinative-native-");
  const compilerPack = findPack("duinative-compiler-");
  manifest.devDependencies["@duinative/native"] = localFileReference(nativePack);
  manifest.devDependencies["@duinative/compiler"] = localFileReference(compilerPack);
  writeFileSync(manifestPath, JSON.stringify(manifest, null, 2) + "\n");

  // This deliberately runs outside the repository, so a hidden workspace path
  // cannot make it pass.
  run("pnpm", ["install"], project);
  run("pnpm", ["exec", "tsc6", "-p", "tsconfig.json", "--noEmit"], project);
  run("pnpm", ["exec", "dui", "doctor"], project);
  process.stdout.write("Portable DuiNative project test passed.\n");
} finally {
  rmSync(temporary, { recursive: true, force: true });
}

function findPack(prefix) {
  const name = readdirSync(packs).find((file) => file.startsWith(prefix) && file.endsWith(".tgz"));
  if (!name) throw new Error(`Package ${prefix}*.tgz was not created.`);
  return path.join(packs, name);
}

function localFileReference(file) {
  return `file:${file.replaceAll("\\", "/")}`;
}

function run(command, args, cwd) {
  if (process.platform === "win32" && (command === "pnpm" || command === "npm")) {
    const line = [command, ...args.map(quoteWindowsArgument)].join(" ");
    execSync(line, { cwd, stdio: "inherit", shell: process.env.ComSpec ?? "cmd.exe" });
    return;
  }
  execFileSync(command, args, { cwd, stdio: "inherit" });
}

function quoteWindowsArgument(value) {
  return `"${String(value).replaceAll('"', '""')}"`;
}
