import { cpSync, mkdirSync, rmSync } from "node:fs";
import path from "node:path";
import { build } from "esbuild";

const here = import.meta.dirname;
const root = path.resolve(here, "../..");
const output = path.join(here, "dist");
mkdirSync(path.join(root, "artifacts/editors"), { recursive: true });
rmSync(output, { recursive: true, force: true });
mkdirSync(output, { recursive: true });

await build({
  entryPoints: [path.join(here, "src/extension.ts")],
  outfile: path.join(output, "extension.cjs"),
  bundle: true,
  platform: "node",
  format: "cjs",
  target: "node20",
  external: ["vscode"],
  sourcemap: true,
});
await build({
  entryPoints: [path.join(root, "tools/compiler/src/cli.ts")],
  outfile: path.join(output, "dui-cli.mjs"),
  bundle: true,
  platform: "node",
  format: "esm",
  target: "node20",
  sourcemap: true,
  banner: { js: "#!/usr/bin/env node" },
});
cpSync(path.join(root, "packages/types/dist"), path.join(output, "dui-types"), { recursive: true });
