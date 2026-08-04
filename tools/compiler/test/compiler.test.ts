import assert from "node:assert/strict";
import test from "node:test";
import { mkdtemp, readFile, rm, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import path from "node:path";
import { compileDuiSource } from "../src/compiler.js";
import { readDuib, writeDuib } from "../src/binary.js";
import { DuiCompileError } from "../src/diagnostics.js";
import { createProject, initializeProject } from "../src/scaffold.js";
import { DUI_TOOL_VERSION } from "../src/version.js";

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

test("compiles Switch cases and records complete list template scope", () => {
  const result = compileDuiSource(`
    import { Case, For, Switch, Text, defineView } from "@duinative/native";
    export default defineView(({ model }) => (
      <Switch value={model.page}>
        <Case value="home"><Text value="主页" /></Case>
        <Case default>
          <For each={model.items} key="id">
            {(item) => <Text value={item.name} />}
          </For>
        </Case>
      </Switch>
    ));
  `);
  const itemText = result.document.nodes.find((node) => node.templateScope === "item" && node.type === "Text");
  assert.ok(itemText);
  assert.equal(itemText.properties[0]?.value.kind, "binding");
});

test("compiles menus, empty states, and table sorting contracts", () => {
  const result = compileDuiSource(`
    import { ContextMenu, EmptyState, LogViewer, Plot, Table, defineView } from "@duinative/native";
    export default defineView(({ model, command, local }) => (
      <ContextMenu
        items={[{ id: "open", label: "打开", shortcut: "Enter" }]}
        onSelect={command.runMenuAction}
      >
        <EmptyState title="没有内容" actionText="创建" onAction={command.create} />
        <Table
          source={model.rows}
          rowKey="id"
          sortKey={model.sortKey}
          sortDirection={model.sortDirection}
          onSort={command.sortRows}
          onCellChange={command.setCell}
          onColumnResize={command.resizeColumn}
          columns={[{ key: "name", label: "名称", sortable: true, resizable: true, editable: "text" }]}
        />
        <Plot source={model.multiPlot} />
        <LogViewer source={model.logs} filter={model.logSearch} levels={["warning", "error"]} showCopy />
      </ContextMenu>
    ));
  `);
  assert.ok(result.document.nodes.some((node) => node.type === "ContextMenu"));
  assert.ok(result.document.nodes.some((node) => node.type === "EmptyState"));
  const table = result.document.nodes.find((node) => node.type === "Table");
  assert.equal(table?.properties.find((property) => property.name === "sortKey")?.value.kind, "binding");
});

test("rejects malformed structural controls", () => {
  assert.throws(
    () => compileDuiSource(`
      import { Case, If, Switch, Text, defineView } from "@duinative/native";
      export default defineView(() => (
        <Switch value="x">
          <Text value="不是 Case" />
          <Case default><If><Text value="缺少条件" /></If></Case>
          <Case default><Text value="重复默认项" /></Case>
        </Switch>
      ));
    `),
    (error) => error instanceof DuiCompileError &&
      ["DUI1304", "DUI1306", "DUI1307"].every((code) =>
        error.diagnostics.some((item) => item.code === code)
      ),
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

test("rejects a view compiled for a different runtime API", () => {
  const result = compileDuiSource(`
    import { Page, defineView } from "@duinative/native";
    export default defineView(() => <Page title="hello" />);
  `);
  const bytes = writeDuib(result.document);
  bytes[6] = 2;
  assert.throws(() => readDuib(bytes), /DUIB0018/);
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
    assert.equal(packageJson.devDependencies["@duinative/native"], DUI_TOOL_VERSION);
  } finally {
    await rm(root, { recursive: true, force: true });
  }
});

test("create normalizes pnpm metadata written by pnpm init", async () => {
  const root = await mkdtemp(path.join(tmpdir(), "duinative-create-"));
  try {
    await writeFile(path.join(root, "package.json"), JSON.stringify({
      name: "new-mod",
      devEngines: {
        packageManager: { name: "pnpm", version: "^11.13.1", onFail: "download" },
      },
    }));
    await createProject(root);
    const packageJson = JSON.parse(await readFile(path.join(root, "package.json"), "utf8"));
    assert.equal(packageJson.packageManager, "pnpm@11.20.0");
    assert.equal(packageJson.devEngines.packageManager.version, "11.20.0");
    assert.equal(packageJson.devEngines.packageManager.onFail, "download");
  } finally {
    await rm(root, { recursive: true, force: true });
  }
});
