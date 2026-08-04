import { execFileSync, execSync } from "node:child_process";
import { mkdirSync, readFileSync, writeFileSync } from "node:fs";
import path from "node:path";
import process from "node:process";

const root = path.resolve(import.meta.dirname, "..");
const versionInfo = JSON.parse(readFileSync(path.join(root, "eng", "version.json"), "utf8"));
const pnpmLicenses = JSON.parse(execSync("pnpm licenses list --json", {
  cwd: root,
  encoding: "utf8",
  shell: process.platform === "win32" ? "powershell.exe" : "/bin/sh",
}));
const dotnet = JSON.parse(execFileSync("dotnet", ["list", "DuiNative.sln", "package", "--format", "json"], {
  cwd: root,
  encoding: "utf8",
}));
const native = JSON.parse(readFileSync(path.join(root, "eng/native-deps.lock.json"), "utf8"));
const components = new Map();

for (const [license, packages] of Object.entries(pnpmLicenses)) {
  for (const item of packages) {
    for (const version of item.versions) {
      add({ type: "library", name: item.name, version, purl: `pkg:npm/${encodeURIComponent(item.name)}@${version}`, licenses: [{ license: { id: license } }] });
    }
  }
}
for (const project of dotnet.projects ?? []) {
  for (const framework of project.frameworks ?? []) {
    for (const item of [...(framework.topLevelPackages ?? []), ...(framework.transitivePackages ?? [])]) {
      add({ type: "library", name: item.id, version: item.resolvedVersion, purl: `pkg:nuget/${item.id}@${item.resolvedVersion}` });
    }
  }
}
add({ type: "library", name: "cimgui", version: native.cimgui.commit, purl: `pkg:github/cimgui/cimgui@${native.cimgui.commit}`, licenses: [{ license: { id: "MIT" } }] });
add({ type: "library", name: "Dear ImGui", version: native.cimgui.commit, purl: `pkg:github/ocornut/imgui@${native.cimgui.commit}`, licenses: [{ license: { id: "MIT" } }] });
add({ type: "library", name: "Yoga", version: native.yoga.tag, purl: `pkg:github/facebook/yoga@${native.yoga.tag}`, licenses: [{ license: { id: "MIT" } }] });

const sbom = {
  bomFormat: "CycloneDX",
  specVersion: "1.5",
  serialNumber: `urn:uuid:${crypto.randomUUID()}`,
  version: 1,
  metadata: {
    timestamp: new Date().toISOString(),
    component: { type: "framework", name: "DuiNative", version: versionInfo.version, licenses: [{ license: { id: "MIT" } }] },
  },
  components: [...components.values()].sort((a, b) => a.purl.localeCompare(b.purl)),
};
const output = path.join(root, "artifacts/sbom");
mkdirSync(output, { recursive: true });
writeFileSync(path.join(output, "duinative.cdx.json"), JSON.stringify(sbom, null, 2));
writeFileSync(path.join(output, "pnpm-licenses.json"), JSON.stringify(pnpmLicenses, null, 2));
process.stdout.write(`Generated ${sbom.components.length} components in ${output}\n`);

function add(component) {
  components.set(component.purl, component);
}
