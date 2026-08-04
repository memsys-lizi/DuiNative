import postcss from "postcss";
import type { DuiStyleRule } from "./schema.js";
import { DiagnosticBag } from "./diagnostics.js";

const allowedProperties = new Set([
  "display", "position", "left", "top", "right", "bottom",
  "width", "height", "min-width", "min-height", "max-width", "max-height",
  "margin", "margin-left", "margin-top", "margin-right", "margin-bottom",
  "padding", "padding-left", "padding-top", "padding-right", "padding-bottom",
  "gap", "row-gap", "column-gap", "flex-direction", "flex-grow", "flex-shrink",
  "flex-basis", "align-items", "align-self", "justify-content", "overflow",
  "color", "background", "background-color", "opacity",
  "border", "border-color", "border-width", "border-radius",
  "box-shadow", "font-family", "font-size", "font-weight", "line-height",
  "transform", "transition",
]);

export function compileStyle(cssText: string, diagnostics: DiagnosticBag): readonly DuiStyleRule[] {
  let root;
  try {
    root = postcss.parse(cssText);
  } catch (error) {
    diagnostics.add({
      code: "DUI3001",
      severity: "error",
      message: error instanceof Error ? error.message : String(error),
    });
    return [];
  }
  const rules: DuiStyleRule[] = [];
  root.walkAtRules((rule) => {
    if (!["media", "keyframes"].includes(rule.name)) {
      const line = rule.source?.start?.line;
      const column = rule.source?.start?.column;
      diagnostics.add({
        code: "DUI3002",
        severity: "error",
        message: `不支持样式规则 @${rule.name}`,
        ...(line !== undefined ? { line } : {}),
        ...(column !== undefined ? { column } : {}),
      });
    }
  });
  root.walkRules((rule) => {
    const declarations: Record<string, string> = {};
    rule.walkDecls((declaration) => {
      if (declaration.prop.startsWith("--")) {
        declarations[declaration.prop] = declaration.value;
        return;
      }
      if (!allowedProperties.has(declaration.prop)) {
        const line = declaration.source?.start?.line;
        const column = declaration.source?.start?.column;
        diagnostics.add({
          code: "DUI3003",
          severity: "error",
          message: `DuiNative 不支持样式属性 ${declaration.prop}`,
          ...(line !== undefined ? { line } : {}),
          ...(column !== undefined ? { column } : {}),
        });
        return;
      }
      declarations[declaration.prop] = declaration.value;
    });
    rules.push({
      selector: rule.selector,
      declarations,
      sourceLine: rule.source?.start?.line ?? 1,
    });
  });
  return rules;
}
