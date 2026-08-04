import { createServer } from "node:http";
import { readFile } from "node:fs/promises";
import { readDuib } from "./binary.js";

export async function startPreview(file: string, port = 41731): Promise<void> {
  const document = readDuib(new Uint8Array(await readFile(file)));
  const payload = JSON.stringify(document).replaceAll("<", "\\u003c");
  const html = previewHtml(payload);
  const server = createServer((_request, response) => {
    response.writeHead(200, { "content-type": "text/html; charset=utf-8" });
    response.end(html);
  });
  await new Promise<void>((resolve, reject) => {
    server.once("error", reject);
    server.listen(port, "127.0.0.1", resolve);
  });
  process.stdout.write(`DuiNative preview: http://127.0.0.1:${port}\n`);
}

function previewHtml(payload: string): string {
  return `<!doctype html>
<meta charset="utf-8">
<title>DuiNative Preview</title>
<style>
  :root { color-scheme: dark; font-family: Inter, "Microsoft YaHei", sans-serif; }
  body { margin: 0; background: #071014; color: #e7f1ef; }
  header { padding: 16px 22px; border-bottom: 1px solid #19312f; color: #63e6c2; }
  main { display: grid; grid-template-columns: 300px 1fr; min-height: calc(100vh - 58px); }
  aside { padding: 16px; border-right: 1px solid #19312f; }
  section { padding: 24px; }
  .node { margin: 6px 0; padding: 8px 10px; border: 1px solid #18302f; border-radius: 7px; }
  .type { color: #63e6c2; font-weight: 700; }
  .prop { color: #93a6a4; font-size: 12px; margin-left: 8px; }
</style>
<header>DuiNative 结构预览 · <span id="name"></span></header>
<main><aside><strong>页面信息</strong><pre id="meta"></pre></aside><section id="tree"></section></main>
<script>
const doc = ${payload};
name.textContent = doc.viewName;
meta.textContent = JSON.stringify({ source: doc.sourceFile, hash: doc.sourceHash, styles: doc.styles.length }, null, 2);
const byId = new Map(doc.nodes.map(n => [n.id, n]));
function render(id) {
  const n = byId.get(id);
  const el = document.createElement('div');
  el.className = 'node';
  el.innerHTML = '<span class="type"></span>';
  el.firstChild.textContent = n.type;
  for (const p of n.properties) {
    const prop = document.createElement('span');
    prop.className = 'prop';
    prop.textContent = p.name + '=' + (p.value.expression ?? JSON.stringify(p.value.value));
    el.append(prop);
  }
  for (const child of n.children) el.append(render(child));
  return el;
}
for (const root of doc.roots) tree.append(render(root));
</script>`;
}
