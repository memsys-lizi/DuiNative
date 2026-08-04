package dev.duinative.rider

import com.intellij.execution.configurations.GeneralCommandLine
import com.intellij.openapi.project.Project
import com.intellij.openapi.vfs.VirtualFile
import com.intellij.platform.lsp.api.LspServerSupportProvider
import com.intellij.platform.lsp.api.ProjectWideLspServerDescriptor
import java.nio.file.Files
import java.nio.file.Path

class DuiNativeLspSupportProvider : LspServerSupportProvider {
    override fun fileOpened(
        project: Project,
        file: VirtualFile,
        serverStarter: LspServerSupportProvider.LspServerStarter,
    ) {
        if (file.name.endsWith(".dui.tsx")) {
            serverStarter.ensureServerStarted(DuiNativeServerDescriptor(project))
        }
    }
}

private class DuiNativeServerDescriptor(project: Project) :
    ProjectWideLspServerDescriptor(project, "DuiNative") {

    override fun isSupportedFile(file: VirtualFile): Boolean = file.name.endsWith(".dui.tsx")

    override fun createCommandLine(): GeneralCommandLine {
        val cli = findCli(project.basePath?.let(Path::of))
            ?: error("DuiNative compiler was not found. Run pnpm install or install @duinative/compiler.")
        return GeneralCommandLine("node", cli.toString(), "lsp", "--stdio")
            .withWorkDirectory(project.basePath)
    }

    private fun findCli(root: Path?): Path? {
        if (root == null) return null
        val candidates = listOf(
            root.resolve("node_modules/@duinative/compiler/dist/src/cli.js"),
            root.resolve("tools/compiler/dist/src/cli.js"),
        )
        return candidates.firstOrNull(Files::isRegularFile)
    }
}
