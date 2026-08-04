import assert from "node:assert/strict";
import test from "node:test";
import { mkdtemp, readFile, rm, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import path from "node:path";
import { compileDuiSource } from "../src/compiler.js";
import { readDuib, writeDuib } from "../src/binary.js";
import { DuiCompileError } from "../src/diagnostics.js";
import { initializeProject } from "../src/scaffold.js";

test("compiles TSX, local state, bindings and CSS", () => {
  const result = compileDuiSource(`
    import { AppShell, Page, Section, Toggle, defineView, css } from "@duinative/native";
    export default defineView(({ model, command, local }) => {
      const advanced = local.boolean("advanced", false);
      return (
        <AppShell>
          <Page title={model.title}>
            <Section title="设置">
              <Toggle label="启用" value={model.enabled} onChange={command.setEnabled} />
              <Toggle label="高级" value={advanced.value} onChange={advanced.set} />
            </Section>
          </Page>
        </AppShell>
      );
    });
    export const style = css\`.x { color: #63e6c2; padding: 8px; }\`;
  `);
  assert.equal(result.document.nodes.length, 5);
  assert.equal(result.document.localStates[0]?.key, "advanced");
  assert.equal(result.document.styles[0]?.selector, ".x");
  const roundTrip = readDuib(writeDuib(result.document));
  assert.deepEqual(roundTrip, result.document);
});

test("rejects arbitrary runtime loops", () => {
  assert.throws(
    () => compileDuiSource(`
      import { Page, defineView } from "@duinative/native";
      export default defineView(() => {
        for (;;) break;
        return <Page title="x" />;
      });
    `),
    (error) => error instanceof DuiCompileError &&
      error.diagnostics.some((item) => item.code === "DUI1103"),
  );
});

test("rejects unsupported expressions", () => {
  assert.throws(
    () => compileDuiSource(`
      import { Text, defineView } from "@duinative/native";
      export default defineView(({ model }) => <Text value={model.items.map(x => x.name)} />);
    `),
    (error) => error instanceof DuiCompileError &&
      error.diagnostics.some((item) => item.code === "DUI1204"),
  );
});

test("detects tampered binary chunks", () => {
  const result = compileDuiSource(`
    import { Page, defineView } from "@duinative/native";
    export default defineView(() => <Page title="hello" />);
  `);
  const bytes = writeDuib(result.document);
  bytes[bytes.length - 1] = (bytes[bytes.length - 1] ?? 0) ^ 0xff;
  assert.throws(() => readDuib(bytes), /checksum mismatch/);
});

test("init creates a portable editor project and preserves existing scripts", async () => {
  const root = await mkdtemp(path.join(tmpdir(), "duinative-init-"));
  try {
    await writeFile(path.join(root, "package.json"), JSON.stringify({
      name: "existing-mod",
      scripts: { build: "dotnet build" },
    }));
    await initializeProject(root);
    const config = JSON.parse(await readFile(path.join(root, "tsconfig.json"), "utf8"));
    const packageJson = JSON.parse(await readFile(path.join(root, "package.json"), "utf8"));
    assert.equal(config.compilerOptions.jsxImportSource, "@duinative/native");
    assert.deepEqual(config.include, ["UI/**/*.dui.tsx", "obj/dui/**/*.d.ts"]);
    assert.equal(packageJson.scripts.build, "dotnet build");
    assert.equal(packageJson.scripts["dui:check"], "dui check");
    assert.equal(packageJson.devDependencies["@duinative/native"], "0.1.0-dev");
  } finally {
    await rm(root, { recursive: true, force: true });
  }
});
