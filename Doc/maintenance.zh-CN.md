# 长期维护规则

## 版本边界

DuiNative 分开管理二进制文件格式、运行时 API、组件 API、模型哈希和原生 ABI。加载时逐项验证，不允许“版本差不多就试着跑”。

原生大版本使用独立文件名，例如 `duinative_native_v1`；共享宿主使用 `DuiNative.Host.v1`。破坏兼容性的下一代可以与 v1 并存，不会让两个 Mod 各自创建一套 ImGui 上下文。

## 固定依赖

- 工具版本记录在 `eng/toolchain.lock.json`。
- cimgui 提交和 Yoga 标签记录在 `eng/native-deps.lock.json`。
- pnpm 使用冻结锁文件。
- NuGet 使用中央版本文件。
- `pnpm generate-sbom` 生成 CycloneDX 软件依赖清单和 npm 许可清单。

## 发布门槛

`0.x-dev` 表示公共 API 尚未冻结，不表示它是被包装成最终版的半成品。稳定 `1.0.0` 工作流有硬门：只有 `Doc/acceptance/1.0.0-approved.txt` 在全部验收完成后被正式加入，工作流才允许发布 1.0.0。

任何二进制格式变更都必须同时提供：旧文件读取测试、损坏输入测试、版本错误提示和迁移说明。任何性能优化都必须保留等价手写 Dear ImGui 基线数据。
