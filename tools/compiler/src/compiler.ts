import { createHash } from "node:crypto";
import { readFile } from "node:fs/promises";
import path from "node:path";
import { fileURLToPath } from "node:url";
import ts from "typescript";
import { compileExpression } from "./expression.js";
import { compileStyle } from "./style.js";
import {
  DUIB_FORMAT_VERSION,
  DUI_COMPONENT_API_VERSION,
  DUI_RUNTIME_API_VERSION,
  type DuiDocument,
  type DuiLocalState,
  type DuiNode,
  type DuiProperty,
  type SourceLocation,
} from "./schema.js";
import { DiagnosticBag, DuiCompileError } from "./diagnostics.js";

interface NodeDraft {
  readonly id: number;
  readonly type: string;
  readonly parentId: number;
  readonly children: number[];
  readonly properties: DuiProperty[];
  readonly source: SourceLocation;
  templateScope?: string;
}

export interface CompileOptions {
  readonly projectRoot?: string;
  readonly typeCheck?: boolean;
  readonly externalStyleText?: string;
}

export interface CompileResult {
  readonly document: DuiDocument;
  readonly diagnostics: readonly import("./diagnostics.js").DuiDiagnostic[];
}

export async function compileDuiFile(
  filePath: string,
  options: CompileOptions = {},
): Promise<CompileResult> {
  const absolute = path.resolve(filePath);
  const sourceText = await readFile(absolute, "utf8");
  const diagnostics = new DiagnosticBag();
  let sourceFile: ts.SourceFile;
  if (options.typeCheck !== false) {
    // duic is often invoked from a Mod project that has no node_modules of its
    // own. Resolve the compile-only JSX package from duic's installation so a
    // player-facing project never has to copy JavaScript dependencies around.
    const compilerRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../..");
    const typePackage = process.env.DUINATIVE_TYPES_DIR ??
      path.join(compilerRoot, "node_modules/@duinative/native/dist");
    const program = ts.createProgram({
      rootNames: [absolute],
      options: {
        target: ts.ScriptTarget.ES2022,
        module: ts.ModuleKind.NodeNext,
        moduleResolution: ts.ModuleResolutionKind.NodeNext,
        jsx: ts.JsxEmit.Preserve,
        jsxImportSource: "@duinative/native",
        strict: true,
        skipLibCheck: true,
        noEmit: true,
        baseUrl: compilerRoot,
        ignoreDeprecations: "6.0",
        paths: {
          "@duinative/native": [path.join(typePackage, "index.d.ts")],
          "@duinative/native/jsx-runtime": [path.join(typePackage, "jsx-runtime.d.ts")],
          "@duinative/native/jsx-dev-runtime": [path.join(typePackage, "jsx-runtime.d.ts")],
        },
      },
    });
    sourceFile = program.getSourceFile(absolute) ??
      ts.createSourceFile(absolute, sourceText, ts.ScriptTarget.Latest, true, ts.ScriptKind.TSX);
    for (const item of ts.getPreEmitDiagnostics(program)) diagnostics.fromTypeScript(item);
  } else {
    sourceFile = ts.createSourceFile(
      absolute,
      sourceText,
      ts.ScriptTarget.Latest,
      true,
      ts.ScriptKind.TSX,
    );
    for (const item of parseDiagnostics(sourceFile)) diagnostics.fromTypeScript(item);
  }
  const document = compileSourceFile(
    sourceFile,
    sourceText,
    options.projectRoot ?? path.dirname(absolute),
    diagnostics,
    options.externalStyleText ?? "",
  );
  if (diagnostics.hasErrors) throw new DuiCompileError(diagnostics.items);
  return { document, diagnostics: diagnostics.items };
}

export function compileDuiSource(
  sourceText: string,
  fileName = "View.dui.tsx",
): CompileResult {
  const diagnostics = new DiagnosticBag();
  const sourceFile = ts.createSourceFile(
    fileName,
    sourceText,
    ts.ScriptTarget.Latest,
    true,
    ts.ScriptKind.TSX,
  );
  for (const item of parseDiagnostics(sourceFile)) diagnostics.fromTypeScript(item);
  const document = compileSourceFile(sourceFile, sourceText, path.dirname(fileName), diagnostics);
  if (diagnostics.hasErrors) throw new DuiCompileError(diagnostics.items);
  return { document, diagnostics: diagnostics.items };
}

function compileSourceFile(
  sourceFile: ts.SourceFile,
  sourceText: string,
  projectRoot: string,
  diagnostics: DiagnosticBag,
  externalStyleText = "",
): DuiDocument {
  const exportAssignment = sourceFile.statements.find(ts.isExportAssignment);
  if (!exportAssignment || exportAssignment.isExportEquals) {
    diagnostics.error("DUI1001", "文件必须使用 export default defineView(...)。", sourceFile);
    return emptyDocument(sourceFile, sourceText, projectRoot);
  }
  if (!ts.isCallExpression(exportAssignment.expression)) {
    diagnostics.error("DUI1002", "默认导出必须是 defineView(...) 或 defineComponent(...)。", exportAssignment);
    return emptyDocument(sourceFile, sourceText, projectRoot);
  }
  const definitionCall = exportAssignment.expression;
  const definitionName = definitionCall.expression.getText(sourceFile);
  if (!["defineView", "defineComponent"].includes(definitionName)) {
    diagnostics.error("DUI1002", "默认导出必须是 defineView(...) 或 defineComponent(...)。", definitionCall);
  }
  const factory = definitionCall.arguments[0];
  if (!factory || (!ts.isArrowFunction(factory) && !ts.isFunctionExpression(factory))) {
    diagnostics.error("DUI1003", "defineView 需要一个声明界面的箭头函数。", definitionCall);
    return emptyDocument(sourceFile, sourceText, projectRoot);
  }
  if (factory.modifiers?.some((modifier) => modifier.kind === ts.SyntaxKind.AsyncKeyword)) {
    diagnostics.error("DUI1101", "UI 声明函数不能使用 async。", factory);
  }
  validateForbiddenSyntax(factory.body, factory, diagnostics);

  const drafts: NodeDraft[] = [];
  const localStates: DuiLocalState[] = [];
  let returnExpression: ts.Expression | undefined;
  if (ts.isBlock(factory.body)) {
    for (const statement of factory.body.statements) {
      if (ts.isVariableStatement(statement)) {
        compileLocalStateStatement(statement, localStates, diagnostics);
      } else if (ts.isReturnStatement(statement)) {
        returnExpression = statement.expression;
      } else {
        diagnostics.error(
          "DUI1102",
          "UI 声明函数中只允许局部 UI 状态声明和 return；业务逻辑请放进 C#。",
          statement,
        );
      }
    }
  } else {
    returnExpression = factory.body;
  }

  const roots = returnExpression
    ? compileRootExpression(returnExpression, -1, drafts, sourceFile, diagnostics)
    : [];
  if (!returnExpression) diagnostics.error("DUI1004", "UI 声明函数必须返回 JSX。", factory);

  const styleText = [extractStyles(sourceFile, diagnostics), externalStyleText].filter(Boolean).join("\n");
  const styles = compileStyle(styleText, diagnostics);
  const nodes: DuiNode[] = drafts.map((draft) => ({
    id: draft.id,
    type: draft.type,
    parentId: draft.parentId,
    children: draft.children,
    properties: draft.properties,
    source: draft.source,
    ...(draft.templateScope ? { templateScope: draft.templateScope } : {}),
  }));
  const sourceFileName = normalizePath(path.relative(projectRoot, sourceFile.fileName));
  return {
    formatVersion: DUIB_FORMAT_VERSION,
    runtimeApiVersion: DUI_RUNTIME_API_VERSION,
    componentApiVersion: DUI_COMPONENT_API_VERSION,
    sourceFile: sourceFileName || path.basename(sourceFile.fileName),
    viewName: path.basename(sourceFile.fileName).replace(/\.dui\.tsx$/i, ""),
    nodes,
    roots,
    localStates,
    styles,
    sourceHash: createHash("sha256").update(sourceText).digest("hex"),
  };
}

function compileRootExpression(
  expression: ts.Expression,
  parentId: number,
  drafts: NodeDraft[],
  sourceFile: ts.SourceFile,
  diagnostics: DiagnosticBag,
): number[] {
  const current = unwrapParentheses(expression);
  if (ts.isJsxElement(current) || ts.isJsxSelfClosingElement(current)) {
    return [compileJsxElement(current, parentId, drafts, sourceFile, diagnostics)];
  }
  if (ts.isJsxFragment(current)) {
    return current.children.flatMap((child) =>
      compileJsxChild(child, parentId, drafts, sourceFile, diagnostics)
    );
  }
  diagnostics.error("DUI1005", "页面根返回值必须是 JSX 元素或 Fragment。", expression);
  return [];
}

function compileJsxElement(
  element: ts.JsxElement | ts.JsxSelfClosingElement,
  parentId: number,
  drafts: NodeDraft[],
  sourceFile: ts.SourceFile,
  diagnostics: DiagnosticBag,
): number {
  const tag = ts.isJsxElement(element)
    ? element.openingElement.tagName
    : element.tagName;
  const attributes = ts.isJsxElement(element)
    ? element.openingElement.attributes
    : element.attributes;
  const type = tag.getText(sourceFile);
  if (!/^[A-Z][A-Za-z0-9_.]*$/.test(type)) {
    diagnostics.error("DUI1006", "DuiNative 组件名必须以大写字母开头。", tag);
  }
  const id = drafts.length;
  const draft: NodeDraft = {
    id,
    type,
    parentId,
    children: [],
    properties: [],
    source: locationOf(element, sourceFile),
  };
  drafts.push(draft);

  for (const attribute of attributes.properties) {
    if (ts.isJsxSpreadAttribute(attribute)) {
      diagnostics.error("DUI1201", "不支持 JSX 展开属性；请显式写出每个属性。", attribute);
      continue;
    }
    const name = attribute.name.getText(sourceFile);
    if (!attribute.initializer) {
      draft.properties.push({
        name,
        value: { kind: "constant", value: true },
        source: locationOf(attribute, sourceFile),
      });
      continue;
    }
    if (ts.isStringLiteral(attribute.initializer)) {
      draft.properties.push({
        name,
        value: { kind: "constant", value: attribute.initializer.text },
        source: locationOf(attribute, sourceFile),
      });
      continue;
    }
    if (!ts.isJsxExpression(attribute.initializer)) {
      diagnostics.error("DUI1202", "JSX 属性中不支持直接嵌套元素。", attribute.initializer);
      continue;
    }
    const expression = attribute.initializer.expression;
    if (!expression) continue;
    draft.properties.push({
      name,
      value: compileExpression(expression, diagnostics, /^on[A-Z]/.test(name)),
      source: locationOf(attribute, sourceFile),
    });
  }

  if (ts.isJsxElement(element)) {
    for (const child of element.children) {
      draft.children.push(...compileJsxChild(child, id, drafts, sourceFile, diagnostics));
    }
  }
  validateStructuralNode(draft, element, drafts, diagnostics);
  return id;
}

function compileJsxChild(
  child: ts.JsxChild,
  parentId: number,
  drafts: NodeDraft[],
  sourceFile: ts.SourceFile,
  diagnostics: DiagnosticBag,
): number[] {
  if (ts.isJsxElement(child) || ts.isJsxSelfClosingElement(child)) {
    return [compileJsxElement(child, parentId, drafts, sourceFile, diagnostics)];
  }
  if (ts.isJsxFragment(child)) {
    return child.children.flatMap((nested) =>
      compileJsxChild(nested, parentId, drafts, sourceFile, diagnostics)
    );
  }
  if (ts.isJsxText(child)) {
    const text = child.text.replace(/\s+/g, " ").trim();
    return text ? [createValueNode(text, parentId, drafts, child, sourceFile)] : [];
  }
  if (ts.isJsxExpression(child) && child.expression) {
    if (ts.isArrowFunction(child.expression)) {
      const parentType = drafts[parentId]?.type;
      if (parentType !== "For" && parentType !== "VirtualList") {
        diagnostics.error(
          "DUI1303",
          "模板箭头函数只能作为 <For> 或 <VirtualList> 的直接子项。",
          child.expression,
        );
        return [];
      }
      const scope = child.expression.parameters[0]?.name.getText(sourceFile);
      if (!scope) {
        diagnostics.error("DUI1301", "列表模板函数必须声明项目参数。", child.expression);
        return [];
      }
      if (ts.isBlock(child.expression.body)) {
        diagnostics.error("DUI1302", "列表模板必须直接返回 JSX，不能包含语句块。", child.expression.body);
        return [];
      }
      const roots = compileRootExpression(
        child.expression.body,
        parentId,
        drafts,
        sourceFile,
        diagnostics,
      );
      for (const id of roots) {
        markTemplateScope(id, scope, drafts);
      }
      return roots;
    }
    const id = drafts.length;
    drafts.push({
      id,
      type: "Value",
      parentId,
      children: [],
      properties: [{
        name: "value",
        value: compileExpression(child.expression, diagnostics, false),
        source: locationOf(child, sourceFile),
      }],
      source: locationOf(child, sourceFile),
    });
    return [id];
  }
  return [];
}

function markTemplateScope(id: number, scope: string, drafts: NodeDraft[]): void {
  const draft = drafts[id];
  if (!draft) return;
  draft.templateScope = scope;
  for (const child of draft.children) markTemplateScope(child, scope, drafts);
}

function validateStructuralNode(
  draft: NodeDraft,
  element: ts.JsxElement | ts.JsxSelfClosingElement,
  drafts: NodeDraft[],
  diagnostics: DiagnosticBag,
): void {
  const has = (name: string): boolean => draft.properties.some((property) => property.name === name);
  if (draft.type === "If" && !has("when")) {
    diagnostics.error("DUI1304", "<If> 必须提供 when 条件。", element);
  }
  if (draft.type === "Switch") {
    if (!has("value")) diagnostics.error("DUI1305", "<Switch> 必须提供 value。", element);
    const children = draft.children.map((id) => drafts[id]).filter((value): value is NodeDraft => !!value);
    if (children.some((child) => child.type !== "Case")) {
      diagnostics.error("DUI1306", "<Switch> 的直接子项只能是 <Case>。", element);
    }
    const defaults = children.filter((child) =>
      child.type === "Case" && child.properties.some((property) =>
        property.name === "default" && property.value.kind === "constant" && property.value.value === true
      )
    );
    if (defaults.length > 1) diagnostics.error("DUI1307", "<Switch> 最多只能有一个默认 <Case>。", element);
  }
  if (draft.type === "Case") {
    if (draft.parentId < 0 || drafts[draft.parentId]?.type !== "Switch") {
      diagnostics.error("DUI1308", "<Case> 只能作为 <Switch> 的直接子项。", element);
    }
    if (has("value") === has("default")) {
      diagnostics.error("DUI1309", "<Case> 必须在 value 和 default 中选择一个。", element);
    }
  }
  if (draft.type === "For") {
    if (!has("each") || !has("key")) {
      diagnostics.error("DUI1310", "<For> 必须提供 each 和稳定的 key。", element);
    }
    if (!draft.children.some((id) => !!drafts[id]?.templateScope)) {
      diagnostics.error("DUI1311", "<For> 必须包含一个直接返回 JSX 的项目模板。", element);
    }
  }
  if (draft.type === "VirtualList") {
    if (!has("source") || !has("key") || !has("estimatedRowHeight")) {
      diagnostics.error(
        "DUI1312",
        "<VirtualList> 必须提供 source、稳定的 key 和 estimatedRowHeight。",
        element,
      );
    }
    if (!draft.children.some((id) => !!drafts[id]?.templateScope)) {
      diagnostics.error("DUI1313", "<VirtualList> 必须包含一个直接返回 JSX 的项目模板。", element);
    }
    if (draft.children.filter((id) => !!drafts[id]?.templateScope).length !== 1) {
      diagnostics.error("DUI1314", "<VirtualList> 的每一项必须只有一个根元素。", element);
    }
  }
}

function createValueNode(
  value: string,
  parentId: number,
  drafts: NodeDraft[],
  node: ts.Node,
  sourceFile: ts.SourceFile,
): number {
  const id = drafts.length;
  drafts.push({
    id,
    type: "Text",
    parentId,
    children: [],
    properties: [{
      name: "value",
      value: { kind: "constant", value },
      source: locationOf(node, sourceFile),
    }],
    source: locationOf(node, sourceFile),
  });
  return id;
}

function compileLocalStateStatement(
  statement: ts.VariableStatement,
  states: DuiLocalState[],
  diagnostics: DiagnosticBag,
): void {
  if ((statement.declarationList.flags & ts.NodeFlags.Const) === 0) {
    diagnostics.error("DUI1401", "局部 UI 状态必须使用 const。", statement);
  }
  for (const declaration of statement.declarationList.declarations) {
    if (!ts.isIdentifier(declaration.name) || !declaration.initializer ||
      !ts.isCallExpression(declaration.initializer) ||
      !ts.isPropertyAccessExpression(declaration.initializer.expression) ||
      !ts.isIdentifier(declaration.initializer.expression.expression) ||
      declaration.initializer.expression.expression.text !== "local") {
      diagnostics.error(
        "DUI1402",
        "只允许 const name = local.boolean/string/number(key, initial)。",
        declaration,
      );
      continue;
    }
    const valueType = declaration.initializer.expression.name.text;
    if (!["boolean", "string", "number"].includes(valueType)) {
      diagnostics.error("DUI1403", `不支持局部状态类型 ${valueType}。`, declaration);
      continue;
    }
    const [keyNode, initialNode] = declaration.initializer.arguments;
    if (!keyNode || !ts.isStringLiteral(keyNode) || !initialNode) {
      diagnostics.error("DUI1404", "局部状态需要固定字符串 key 和固定初始值。", declaration);
      continue;
    }
    const initial = literalValue(initialNode);
    if (initial === undefined || typeof initial !== valueType) {
      diagnostics.error("DUI1405", "局部状态初始值与声明类型不匹配。", initialNode);
      continue;
    }
    states.push({
      name: declaration.name.text,
      key: keyNode.text,
      valueType: valueType as DuiLocalState["valueType"],
      initialValue: initial,
      source: locationOf(declaration, declaration.getSourceFile()),
    });
  }
}

function extractStyles(sourceFile: ts.SourceFile, diagnostics: DiagnosticBag): string {
  const blocks: string[] = [];
  const visit = (node: ts.Node): void => {
    if (
      ts.isTaggedTemplateExpression(node) &&
      node.tag.getText(sourceFile) === "css"
    ) {
      if (!ts.isNoSubstitutionTemplateLiteral(node.template)) {
        diagnostics.error("DUI3004", "css 样式块不能执行模板表达式。", node.template);
      } else {
        blocks.push(node.template.text);
      }
    }
    node.forEachChild(visit);
  };
  visit(sourceFile);
  return blocks.join("\n");
}

function validateForbiddenSyntax(
  body: ts.Node,
  rootFactory: ts.FunctionLikeDeclaration,
  diagnostics: DiagnosticBag,
): void {
  const forbidden = new Map<ts.SyntaxKind, string>([
    [ts.SyntaxKind.AwaitExpression, "await"],
    [ts.SyntaxKind.NewExpression, "new"],
    [ts.SyntaxKind.ForStatement, "for"],
    [ts.SyntaxKind.ForInStatement, "for-in"],
    [ts.SyntaxKind.ForOfStatement, "for-of"],
    [ts.SyntaxKind.WhileStatement, "while"],
    [ts.SyntaxKind.DoStatement, "do-while"],
    [ts.SyntaxKind.TryStatement, "try"],
    [ts.SyntaxKind.ThrowStatement, "throw"],
    [ts.SyntaxKind.DeleteExpression, "delete"],
  ]);
  const visit = (node: ts.Node): void => {
    const keyword = forbidden.get(node.kind);
    if (keyword) {
      diagnostics.error("DUI1103", `UI 声明中不允许 ${keyword}；请把逻辑放进 C#。`, node);
    }
    if (ts.isCallExpression(node) && ts.isIdentifier(node.expression) &&
      ["eval", "fetch", "require", "setTimeout", "setInterval"].includes(node.expression.text)) {
      diagnostics.error("DUI1104", `UI 声明中不允许调用 ${node.expression.text}。`, node);
    }
    if (ts.isFunctionLike(node) && node !== rootFactory && !ts.isArrowFunction(node)) {
      diagnostics.error("DUI1105", "UI 声明中不能定义运行时函数。", node);
      return;
    }
    node.forEachChild(visit);
  };
  visit(body);
}

function literalValue(node: ts.Expression): boolean | string | number | undefined {
  if (ts.isStringLiteral(node)) return node.text;
  if (ts.isNumericLiteral(node)) return Number(node.text);
  if (node.kind === ts.SyntaxKind.TrueKeyword) return true;
  if (node.kind === ts.SyntaxKind.FalseKeyword) return false;
  return undefined;
}

function locationOf(node: ts.Node, sourceFile: ts.SourceFile): SourceLocation {
  const position = sourceFile.getLineAndCharacterOfPosition(node.getStart(sourceFile));
  return {
    file: normalizePath(sourceFile.fileName),
    line: position.line + 1,
    column: position.character + 1,
  };
}

function unwrapParentheses(expression: ts.Expression): ts.Expression {
  let current = expression;
  while (ts.isParenthesizedExpression(current)) current = current.expression;
  return current;
}

function normalizePath(value: string): string {
  return value.replaceAll("\\", "/");
}

function parseDiagnostics(sourceFile: ts.SourceFile): readonly ts.Diagnostic[] {
  return (sourceFile as ts.SourceFile & { readonly parseDiagnostics?: readonly ts.Diagnostic[] })
    .parseDiagnostics ?? [];
}

function emptyDocument(
  sourceFile: ts.SourceFile,
  sourceText: string,
  projectRoot: string,
): DuiDocument {
  return {
    formatVersion: DUIB_FORMAT_VERSION,
    runtimeApiVersion: DUI_RUNTIME_API_VERSION,
    componentApiVersion: DUI_COMPONENT_API_VERSION,
    sourceFile: normalizePath(path.relative(projectRoot, sourceFile.fileName)),
    viewName: path.basename(sourceFile.fileName),
    nodes: [],
    roots: [],
    localStates: [],
    styles: [],
    sourceHash: createHash("sha256").update(sourceText).digest("hex"),
  };
}
