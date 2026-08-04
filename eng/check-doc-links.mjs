import { existsSync, readFileSync, readdirSync } from "node:fs";
import path from "node:path";

const root = path.resolve(import.meta.dirname, "..");
const files = [path.join(root, "README.md"), ...walk(path.join(root, "Doc"))];
const failures = [];

for (const file of files) {
  const text = readFileSync(file, "utf8");
  for (const match of text.matchAll(/\[[^\]]*\]\(([^)]+)\)/g)) {
    const raw = match[1].trim().replace(/^<|>$/g, "");
    if (/^(https?:|mailto:|#)/i.test(raw)) continue;
    const targetText = decodeURIComponent(raw.split("#", 1)[0]);
    if (!targetText) continue;
    const target = path.resolve(path.dirname(file), targetText);
    if (!existsSync(target)) failures.push(`${path.relative(root, file)} -> ${raw}`);
  }
}

if (failures.length > 0) {
  process.stderr.write("以下文档链接不存在：\n" + failures.map((value) => `- ${value}`).join("\n") + "\n");
  process.exitCode = 1;
} else {
  process.stdout.write(`Checked ${files.length} Markdown files; local links are valid.\n`);
}

function walk(directory) {
  const output = [];
  for (const entry of readdirSync(directory, { withFileTypes: true })) {
    const full = path.join(directory, entry.name);
    if (entry.isDirectory()) output.push(...walk(full));
    else if (entry.isFile() && entry.name.endsWith(".md")) output.push(full);
  }
  return output;
}
