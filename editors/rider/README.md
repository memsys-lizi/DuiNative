# DuiNative Rider 插件

Rider 本身继续负责 TypeScript/TSX 的补全、类型检查、跳转、重命名和重构；该插件只在打开 `*.dui.tsx` 时启动 `dui lsp`，补充 DUI 受限语法、样式和资源诊断。

插件不会把 Node.js 带进 Mod。Node.js 只在开发电脑上供 Rider 调用。

构建需要 JDK 21：

```text
./gradlew buildPlugin
```
