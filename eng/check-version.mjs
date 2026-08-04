import { readFile } from "node:fs/promises";
import path from "node:path";

const root = path.resolve(import.meta.dirname, "..");
const expected = JSON.parse(await read("eng/version.json"));
const errors = [];

await checkJson("package.json", "version", expected.version);
await checkJson("packages/types/package.json", "version", expected.version);
await checkJson("tools/compiler/package.json", "version", expected.version);
await checkJson("tools/compiler/package.json", "peerDependencies.@duinative/native", expected.version);
await checkJson("editors/vscode/package.json", "version", expected.version);
await checkJson("examples/ADOFAI/DuiNative.ADOFAI.Showcase/dui.config.json", "version", expected.version);
await checkJson("examples/ADOFAI/DuiNative.Host.v1/Info.json", "Version", expected.numericVersion);
await checkJson("examples/ADOFAI/DuiNative.ADOFAI.Showcase/Info.json", "Version", expected.numericVersion);
await checkJson("examples/ADOFAI/DuiNative.ADOFAI.Showcase/Info.json", "Requirements.0", `DuiNative.Host.v1-${expected.numericVersion}`);
await contains("Directory.Build.props", `<VersionPrefix>${expected.numericVersion}</VersionPrefix>`);
await contains("Directory.Build.props", `<VersionSuffix>${suffix(expected.version)}</VersionSuffix>`);
await contains("src/native/CMakeLists.txt", `project(duinative_native_v1 VERSION ${expected.numericVersion}`);
await contains("editors/rider/build.gradle.kts", `version = "${expected.version}"`);
await contains("tools/compiler/src/version.ts", `DUI_TOOL_VERSION = "${expected.version}"`);
await contains("examples/ADOFAI/DuiNative.ADOFAI.Showcase/UI/Showcase.dui.tsx", `DuiNative ${expected.version}`);

if (errors.length !== 0) {
  throw new Error("DuiNative version mismatch:\n" + errors.map((item) => `- ${item}`).join("\n"));
}
process.stdout.write(`All package and runtime versions match ${expected.version}.\n`);

async function read(relative) {
  return readFile(path.join(root, relative), "utf8");
}

async function checkJson(relative, dottedPath, wanted) {
  let value = JSON.parse(await read(relative));
  for (const part of dottedPath.split(".")) value = value?.[part];
  if (value !== wanted) errors.push(`${relative} ${dottedPath} is ${JSON.stringify(value)}, expected ${JSON.stringify(wanted)}`);
}

async function contains(relative, wanted) {
  if (!(await read(relative)).includes(wanted)) errors.push(`${relative} does not contain ${wanted}`);
}

function suffix(version) {
  return version.includes("-") ? version.slice(version.indexOf("-") + 1) : "";
}
