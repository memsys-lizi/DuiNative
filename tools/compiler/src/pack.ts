import { mkdir, readFile, readdir, writeFile } from "node:fs/promises";
import path from "node:path";
import { zipSync, strToU8 } from "fflate";
import type { DuiPackManifest } from "./schema.js";
import { DUI_COMPONENT_API_VERSION, DUI_RUNTIME_API_VERSION } from "./schema.js";

export async function createDuiPack(
  id: string,
  version: string,
  viewFiles: readonly string[],
  assetsDir: string,
  outputPath: string,
): Promise<void> {
  const entries: Record<string, Uint8Array> = {};
  const views: string[] = [];
  for (const file of viewFiles) {
    const name = `views/${path.basename(file)}`;
    entries[name] = new Uint8Array(await readFile(file));
    views.push(name);
  }
  const resources = await addDirectory(entries, assetsDir, "assets");
  const manifest: DuiPackManifest = {
    formatVersion: 1,
    id,
    version,
    runtimeApiVersion: DUI_RUNTIME_API_VERSION,
    componentApiVersion: DUI_COMPONENT_API_VERSION,
    views,
    resources,
    createdUtc: new Date().toISOString(),
  };
  entries["manifest.json"] = strToU8(JSON.stringify(manifest, null, 2));
  await mkdir(path.dirname(outputPath), { recursive: true });
  await writeFile(outputPath, zipSync(entries, { level: 6 }));
}

async function addDirectory(
  entries: Record<string, Uint8Array>,
  directory: string,
  prefix: string,
): Promise<string[]> {
  const resources: string[] = [];
  let children;
  try {
    children = await readdir(directory, { withFileTypes: true });
  } catch (error) {
    if (error instanceof Error && "code" in error && error.code === "ENOENT") return resources;
    throw error;
  }
  for (const child of children) {
    const diskPath = path.join(directory, child.name);
    const archivePath = `${prefix}/${child.name}`;
    if (child.isDirectory()) {
      resources.push(...await addDirectory(entries, diskPath, archivePath));
    } else if (child.isFile()) {
      entries[archivePath] = new Uint8Array(await readFile(diskPath));
      resources.push(archivePath);
    }
  }
  return resources;
}
