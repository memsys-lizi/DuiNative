import { readdir, readFile, writeFile } from "node:fs/promises";
import path from "node:path";

const root = path.resolve(import.meta.dirname, "..");
const requested = process.argv[2];
if (!requested || !/^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$/.test(requested)) {
  throw new Error("Usage: node eng/set-version.mjs <major.minor.patch[-suffix]>");
}

const versionPath = path.join(root, "eng", "version.json");
const previous = JSON.parse(await readFile(versionPath, "utf8"));
const numericVersion = requested.split("-", 1)[0];
const suffix = requested.includes("-") ? requested.slice(requested.indexOf("-") + 1) : "";

await updateJson("package.json", (value) => { value.version = requested; });
await updateJson("packages/types/package.json", (value) => { value.version = requested; });
await updateJson("tools/compiler/package.json", (value) => {
  value.version = requested;
  value.peerDependencies["@duinative/native"] = requested;
});
await updateJson("editors/vscode/package.json", (value) => { value.version = requested; });
await updateJson("examples/ADOFAI/DuiNative.ADOFAI.Showcase/dui.config.json", (value) => {
  value.version = requested;
});
await updateJson("examples/ADOFAI/DuiNative.Host.v1/Info.json", (value) => {
  value.Version = numericVersion;
});
await updateJson("examples/ADOFAI/DuiNative.ADOFAI.Showcase/Info.json", (value) => {
  value.Version = numericVersion;
  value.Requirements = [`DuiNative.Host.v1-${numericVersion}`];
});

await replaceFile("Directory.Build.props", [
  [/<VersionPrefix>[^<]*<\/VersionPrefix>/, `<VersionPrefix>${numericVersion}</VersionPrefix>`],
  [/<VersionSuffix>[^<]*<\/VersionSuffix>/, `<VersionSuffix>${suffix}</VersionSuffix>`],
]);
await replaceFile("src/native/CMakeLists.txt", [
  [/project\(duinative_native_v1 VERSION [^ ]+/, `project(duinative_native_v1 VERSION ${numericVersion}`],
]);
await replaceFile("editors/rider/build.gradle.kts", [
  [/version = "[^"]+"/, `version = "${requested}"`],
]);
await replaceFile("tools/compiler/src/version.ts", [
  [/DUI_TOOL_VERSION = "[^"]+"/, `DUI_TOOL_VERSION = "${requested}"`],
]);
await replaceFile("examples/ADOFAI/DuiNative.ADOFAI.Showcase/UI/Showcase.dui.tsx", [
  [/DuiNative \d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?/, `DuiNative ${requested}`],
]);

for (const file of await markdownFiles()) {
  let text = await readFile(file, "utf8");
  text = text.replaceAll(previous.version, requested);
  if (previous.numericVersion !== numericVersion) {
    text = text.replaceAll(previous.numericVersion, numericVersion);
  }
  await writeFile(file, text);
}

await writeFile(versionPath, JSON.stringify({ version: requested, numericVersion }, null, 2) + "\n");
process.stdout.write(`DuiNative version is now ${requested}.\n`);

async function updateJson(relative, update) {
  const file = path.join(root, relative);
  const value = JSON.parse(await readFile(file, "utf8"));
  update(value);
  await writeFile(file, JSON.stringify(value, null, 2) + "\n");
}

async function replaceFile(relative, replacements) {
  const file = path.join(root, relative);
  let text = await readFile(file, "utf8");
  for (const [pattern, replacement] of replacements) {
    if (!pattern.test(text)) throw new Error(`Version pattern was not found in ${relative}`);
    text = text.replace(pattern, replacement);
  }
  await writeFile(file, text);
}

async function markdownFiles() {
  const files = [path.join(root, "README.md")];
  const visit = async (directory) => {
    for (const entry of await readdir(directory, { withFileTypes: true })) {
      const full = path.join(directory, entry.name);
      if (entry.isDirectory()) await visit(full);
      else if (entry.isFile() && entry.name.endsWith(".md")) files.push(full);
    }
  };
  await visit(path.join(root, "Doc"));
  return files;
}
