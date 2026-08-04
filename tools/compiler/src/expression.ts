import ts from "typescript";
import type { DuiConstant, DuiInstruction, DuiPropertyValue } from "./schema.js";
import { DiagnosticBag } from "./diagnostics.js";

const approvedCalls = new Set([
  "format.number", "format.percent", "format.duration",
  "math.clamp", "i18n.text", "asset.image", "asset.font",
]);

export function compileExpression(
  expression: ts.Expression,
  diagnostics: DiagnosticBag,
  commandProperty: boolean,
): DuiPropertyValue {
  const constant = readConstant(expression);
  if (constant.matched) {
    return { kind: "constant", value: constant.value };
  }
  validateExpression(expression, diagnostics, commandProperty);
  const text = expression.getText();
  const dependencies = collectDependencies(expression);
  const program: DuiInstruction[] = [];
  emitExpression(expression, program);
  return {
    kind: commandProperty ? "command" : "binding",
    expression: text,
    dependencies,
    program,
  };
}

function emitExpression(node: ts.Expression, output: DuiInstruction[]): void {
  const constant = readConstant(node);
  if (constant.matched) {
    output.push({ op: "constant", value: constant.value });
    return;
  }
  if (ts.isParenthesizedExpression(node)) {
    emitExpression(node.expression, output);
    return;
  }
  if (ts.isIdentifier(node) || ts.isPropertyAccessExpression(node) || ts.isElementAccessExpression(node)) {
    output.push({ op: "read", path: expressionName(node) });
    return;
  }
  if (ts.isPrefixUnaryExpression(node)) {
    emitExpression(node.operand, output);
    const operator = node.operator === ts.SyntaxKind.ExclamationToken
      ? "!"
      : node.operator === ts.SyntaxKind.MinusToken ? "-" : "+";
    output.push({ op: "unary", operator });
    return;
  }
  if (ts.isBinaryExpression(node)) {
    emitExpression(node.left, output);
    emitExpression(node.right, output);
    output.push({ op: "binary", operator: node.operatorToken.getText() });
    return;
  }
  if (ts.isConditionalExpression(node)) {
    emitExpression(node.condition, output);
    emitExpression(node.whenTrue, output);
    emitExpression(node.whenFalse, output);
    output.push({ op: "conditional" });
    return;
  }
  if (ts.isCallExpression(node)) {
    for (const argument of node.arguments) emitExpression(argument, output);
    output.push({
      op: "call",
      name: expressionName(node.expression),
      argumentCount: node.arguments.length,
    });
  }
}

function validateExpression(
  node: ts.Node,
  diagnostics: DiagnosticBag,
  commandProperty: boolean,
): void {
  const allowed = isAllowedNode(node, commandProperty);
  if (!allowed) {
    diagnostics.error(
      "DUI1204",
      `不支持运行时表达式：${ts.SyntaxKind[node.kind]}。请把复杂计算放进 C# 模型。`,
      node,
    );
    return;
  }
  node.forEachChild((child) => validateExpression(child, diagnostics, commandProperty));
}

function isAllowedNode(node: ts.Node, commandProperty: boolean): boolean {
  if (node.kind >= ts.SyntaxKind.FirstToken && node.kind <= ts.SyntaxKind.LastToken) {
    return true;
  }
  if (
    ts.isIdentifier(node) ||
    ts.isPropertyAccessExpression(node) ||
    ts.isElementAccessExpression(node) ||
    ts.isParenthesizedExpression(node) ||
    ts.isConditionalExpression(node) ||
    ts.isBinaryExpression(node) ||
    ts.isPrefixUnaryExpression(node) ||
    ts.isNumericLiteral(node) ||
    ts.isStringLiteral(node) ||
    node.kind === ts.SyntaxKind.TrueKeyword ||
    node.kind === ts.SyntaxKind.FalseKeyword ||
    node.kind === ts.SyntaxKind.NullKeyword
  ) {
    return true;
  }
  if (ts.isCallExpression(node)) {
    const name = expressionName(node.expression);
    return approvedCalls.has(name) || (commandProperty && name.startsWith("command.") && name.endsWith(".with"));
  }
  return false;
}

function collectDependencies(node: ts.Node): readonly string[] {
  const values = new Set<string>();
  const visit = (current: ts.Node): void => {
    if (ts.isPropertyAccessExpression(current)) {
      const name = expressionName(current);
      if (
        name.startsWith("model.") ||
        name.startsWith("command.") ||
        name.startsWith("props.") ||
        /^[A-Za-z_$][\w$]*\.value$/.test(name)
      ) {
        values.add(name);
      }
    }
    current.forEachChild(visit);
  };
  visit(node);
  return [...values].sort();
}

function expressionName(node: ts.Expression): string {
  if (ts.isIdentifier(node)) return node.text;
  if (ts.isPropertyAccessExpression(node)) return `${expressionName(node.expression)}.${node.name.text}`;
  return node.getText();
}

function readConstant(expression: ts.Expression):
  | { readonly matched: true; readonly value: DuiConstant }
  | { readonly matched: false } {
  if (ts.isStringLiteral(expression) || ts.isNoSubstitutionTemplateLiteral(expression)) {
    return { matched: true, value: expression.text };
  }
  if (ts.isNumericLiteral(expression)) return { matched: true, value: Number(expression.text) };
  if (expression.kind === ts.SyntaxKind.TrueKeyword) return { matched: true, value: true };
  if (expression.kind === ts.SyntaxKind.FalseKeyword) return { matched: true, value: false };
  if (expression.kind === ts.SyntaxKind.NullKeyword) return { matched: true, value: null };
  if (
    ts.isPrefixUnaryExpression(expression) &&
    expression.operator === ts.SyntaxKind.MinusToken &&
    ts.isNumericLiteral(expression.operand)
  ) {
    return { matched: true, value: -Number(expression.operand.text) };
  }
  if (ts.isArrayLiteralExpression(expression)) {
    const values: DuiConstant[] = [];
    for (const element of expression.elements) {
      if (ts.isSpreadElement(element)) return { matched: false };
      const item = readConstant(element);
      if (!item.matched) return { matched: false };
      values.push(item.value);
    }
    return { matched: true, value: values };
  }
  if (ts.isObjectLiteralExpression(expression)) {
    const value: Record<string, DuiConstant> = {};
    for (const property of expression.properties) {
      if (!ts.isPropertyAssignment(property) ||
        (!ts.isIdentifier(property.name) && !ts.isStringLiteral(property.name))) {
        return { matched: false };
      }
      const item = readConstant(property.initializer);
      if (!item.matched) return { matched: false };
      value[property.name.text] = item.value;
    }
    return { matched: true, value };
  }
  return { matched: false };
}
