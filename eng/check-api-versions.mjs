import { readFile } from "node:fs/promises";
import path from "node:path";

const root = path.resolve(import.meta.dirname, "..");
const expected = JSON.parse(await read("eng/api-versions.json"));
const errors = [];

await contains("tools/compiler/src/schema.ts", `DUIB_FORMAT_VERSION = ${expected.duibFormat}`);
await contains("tools/compiler/src/schema.ts", `DUI_RUNTIME_API_VERSION = ${expected.runtimeApi}`);
await contains("tools/compiler/src/schema.ts", `DUI_COMPONENT_API_VERSION = ${expected.componentApi}`);
await contains("src/managed/DuiNative.Binary/DuiBinaryVersions.cs", `Format = ${expected.duibFormat};`);
await contains("src/managed/DuiNative.Binary/DuiBinaryVersions.cs", `RuntimeApi = ${expected.runtimeApi};`);
await contains("src/managed/DuiNative.Binary/DuiBinaryVersions.cs", `ComponentApi = ${expected.componentApi};`);
await contains("src/managed/DuiNative.Native/DuiNativeContext.cs", `Version = ${expected.nativeAbi};`);
await contains("src/native/src/duinative.cpp", `return ${expected.nativeAbi};`);
await contains("examples/ADOFAI/DuiNative.Host.v1/Info.json", `"Id": "DuiNative.Host.v${expected.sharedHostMajor}"`);

if (errors.length !== 0) {
  throw new Error("DuiNative API version mismatch:\n" + errors.map((item) => `- ${item}`).join("\n"));
}
process.stdout.write(
  `API versions agree: DUIB ${expected.duibFormat}, runtime ${expected.runtimeApi}, ` +
  `components ${expected.componentApi}, native ABI ${expected.nativeAbi}, host v${expected.sharedHostMajor}.\n`,
);

async function read(relative) {
  return readFile(path.join(root, relative), "utf8");
}

async function contains(relative, wanted) {
  if (!(await read(relative)).includes(wanted)) errors.push(`${relative} does not contain ${wanted}`);
}
