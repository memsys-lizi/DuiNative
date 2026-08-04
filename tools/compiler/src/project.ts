import { mkdir, readdir, readFile, rename, stat, writeFile } from "node:fs/promises";
import { createHash } from "node:crypto";
import path from "node:path";
import { compileDuiFile } from "./compiler.js";
import { writeDuib } from "./binary.js";
import { DUI_TOOL_VERSION } from "./version.js";

export interface DuiConfig {
  readonly rootDir: string;
  readonly outDir: string;
  readonly packId: string;
  readonly version: string;
  readonly assetsDir: string;
}

export async function loadConfig(cwd: string): Promise<DuiConfig> {
  const configPath = path.join(cwd, "dui.config.json");
  let user: Partial<DuiConfig> = {};
  try {
    user = JSON.parse(await readFile(configPath, "utf8")) as Partial<DuiConfig>;
  } catch (error) {
    if (!isMissing(error)) throw error;
  }
  return {
    rootDir: path.resolve(cwd, user.rootDir ?? "UI"),
    outDir: path.resolve(cwd, user.outDir ?? "obj/dui"),
    packId: user.packId ?? path.basename(cwd),
    version: user.version ?? DUI_TOOL_VERSION,
    assetsDir: path.resolve(cwd, user.assetsDir ?? "Assets"),
  };
}

export async function findDuiFiles(root: string): Promise<readonly string[]> {
  const result: string[] = [];
  const walk = async (directory: string): Promise<void> => {
    let entries;
    try {
      entries = await readdir(directory, { withFileTypes: true });
    } catch (error) {
      if (isMissing(error)) return;
      throw error;
    }
    for (const entry of entries) {
      const full = path.join(directory, entry.name);
      if (entry.isDirectory()) await walk(full);
      else if (entry.isFile() && entry.name.endsWith(".dui.tsx")) result.push(full);
    }
  };
  await walk(root);
  return result.sort();
}

export async function buildProject(
  cwd: string,
  writeOutputs: boolean,
): Promise<readonly string[]> {
  const config = await loadConfig(cwd);
  const files = await findDuiFiles(config.rootDir);
  if (files.length === 0) throw new Error(`DUI0001: 在 ${config.rootDir} 中没有找到 *.dui.tsx`);
  const outputs: string[] = [];
  const cachePath = path.join(cwd, ".dui-cache", "build.json");
  const oldCache = writeOutputs ? await readCache(cachePath) : emptyCache();
  const nextCache: BuildCache = { formatVersion: 1, compilerVersion: DUI_TOOL_VERSION, files: {} };
  if (writeOutputs) await mkdir(config.outDir, { recursive: true });
  for (const file of files) {
    const relative = path.relative(config.rootDir, file).replace(/\.dui\.tsx$/i, ".duib");
    const output = path.join(config.outDir, relative);
    const styleFile = file.replace(/\.dui\.tsx$/i, ".dui.css");
    const source = await readFile(file, "utf8");
    const externalStyleText = await readOptional(styleFile);
    const hash = createHash("sha256").update(source).update("\0").update(externalStyleText).digest("hex");
    const cacheKey = path.relative(cwd, file).replaceAll("\\", "/");
    nextCache.files[cacheKey] = { hash, output: path.relative(cwd, output).replaceAll("\\", "/") };
    if (writeOutputs && oldCache.compilerVersion === nextCache.compilerVersion &&
      oldCache.files[cacheKey]?.hash === hash && await exists(output)) {
      outputs.push(output);
      continue;
    }
    const result = await compileDuiFile(file, { projectRoot: cwd, externalStyleText });
    if (writeOutputs) {
      await mkdir(path.dirname(output), { recursive: true });
      await atomicWrite(output, writeDuib(result.document));
      outputs.push(output);
    }
  }
  if (writeOutputs) {
    await mkdir(path.dirname(cachePath), { recursive: true });
    await atomicWrite(cachePath, JSON.stringify(nextCache, null, 2));
  }
  return outputs;
}

export async function newestModification(paths: readonly string[]): Promise<number> {
  let newest = 0;
  for (const value of paths) {
    const info = await stat(value);
    newest = Math.max(newest, info.mtimeMs);
  }
  return newest;
}

function isMissing(error: unknown): boolean {
  return error instanceof Error && "code" in error && error.code === "ENOENT";
}

interface BuildCache {
  formatVersion: 1;
  compilerVersion: string;
  files: Record<string, { hash: string; output: string }>;
}

function emptyCache(): BuildCache {
  return { formatVersion: 1, compilerVersion: "", files: {} };
}

async function readCache(file: string): Promise<BuildCache> {
  try {
    const parsed = JSON.parse(await readFile(file, "utf8")) as BuildCache;
    return parsed.formatVersion === 1 ? parsed : emptyCache();
  } catch {
    return emptyCache();
  }
}

async function readOptional(file: string): Promise<string> {
  try { return await readFile(file, "utf8"); } catch (error) { if (isMissing(error)) return ""; throw error; }
}

async function exists(file: string): Promise<boolean> {
  try { await stat(file); return true; } catch (error) { if (isMissing(error)) return false; throw error; }
}

async function atomicWrite(file: string, data: string | Uint8Array): Promise<void> {
  const temporary = `${file}.${process.pid}.tmp`;
  await writeFile(temporary, data);
  await rename(temporary, file);
}
