import {
  AppShell,
  Button,
  ColorPicker,
  ContextMenu,
  Dialog,
  EmptyState,
  FilePicker,
  For,
  If,
  KeyViewer,
  KeyCapture,
  MultiSelect,
  LogViewer,
  MenuButton,
  NumberInput,
  Page,
  Progress,
  Plot,
  RangeSlider,
  SearchBar,
  Select,
  Row,
  Section,
  Sidebar,
  Slider,
  Spinner,
  StatusBar,
  Table,
  Text,
  Toast,
  Toggle,
  Tooltip,
  Tree,
  VirtualList,
  css,
  defineView,
  type DuiCommand,
  type DuiLogSource,
  type DuiKeySource,
  type DuiMultiPlotSource,
  type DuiTreeSource,
} from "@duinative/native";

interface ShowcaseModel {
  readonly enabled: boolean;
  readonly advanced: boolean;
  readonly parametersOpen: boolean;
  readonly speed: number;
  readonly blur: number;
  readonly accentColor: string;
  readonly displayMode: string;
  readonly speedRange: readonly [number, number];
  readonly activePanels: readonly string[];
  readonly loadProgress: number;
  readonly dialogOpen: boolean;
  readonly toastVisible: boolean;
  readonly telemetryOpen: boolean;
  readonly frameTimes: DuiMultiPlotSource;
  readonly runtimeLogs: DuiLogSource;
  readonly dataComponentsOpen: boolean;
  readonly selectedMetric: number;
  readonly metricSortKey: "name" | "value";
  readonly metricSortDirection: "ascending" | "descending";
  readonly componentTree: DuiTreeSource;
  readonly keyStates: DuiKeySource;
  readonly menuHotkey: string;
  readonly importedFile: string;
  readonly status: string;
  readonly metrics: readonly Readonly<{
    id: number;
    name: string;
    value: string;
  }>[];
  readonly logEntries: readonly Readonly<{
    id: number;
    message: string;
  }>[];
}

interface ShowcaseCommands {
  readonly setEnabled: DuiCommand<readonly [value: boolean]>;
  readonly setAdvanced: DuiCommand<readonly [value: boolean]>;
  readonly setParametersOpen: DuiCommand<readonly [value: boolean]>;
  readonly setSpeed: DuiCommand<readonly [value: number]>;
  readonly setBlur: DuiCommand<readonly [value: number]>;
  readonly setAccentColor: DuiCommand<readonly [value: string]>;
  readonly setDisplayMode: DuiCommand<readonly [value: string]>;
  readonly setSpeedRange: DuiCommand<readonly [value: readonly [number, number]]>;
  readonly setActivePanels: DuiCommand<readonly [value: readonly string[]]>;
  readonly openDialog: DuiCommand<readonly []>;
  readonly closeDialog: DuiCommand<readonly []>;
  readonly showToast: DuiCommand<readonly []>;
  readonly dismissToast: DuiCommand<readonly []>;
  readonly setTelemetryOpen: DuiCommand<readonly [value: boolean]>;
  readonly setDataComponentsOpen: DuiCommand<readonly [value: boolean]>;
  readonly setSelectedMetric: DuiCommand<readonly [value: string | number]>;
  readonly sortMetrics: DuiCommand<readonly [key: "id" | "name" | "value", direction: "ascending" | "descending"]>;
  readonly runMenuAction: DuiCommand<readonly [id: string]>;
  readonly setMetricCell: DuiCommand<readonly [rowKey: string | number, column: "id" | "name" | "value", value: string | number]>;
  readonly resizeMetricColumn: DuiCommand<readonly [column: "id" | "name" | "value", width: number]>;
  readonly setMenuHotkey: DuiCommand<readonly [value: string]>;
  readonly setImportedFile: DuiCommand<readonly [value: string]>;
  readonly simulateWork: DuiCommand<readonly []>;
  readonly exportConfiguration: DuiCommand<readonly []>;
}

export default defineView<ShowcaseModel, ShowcaseCommands>(({ model, command, local }) => {
  const search = local.string("search", "");
  const logSearch = local.string("logSearch", "");

  return (
    <AppShell
      class="glass-shell"
      backdrop={{ blur: 18, saturation: 0.82, tint: "#071116E8", quality: "medium" }}
    >
      <Sidebar title="DuiNative" active="showcase">
        <SearchBar
          label="搜索..."
          value={search.value}
          onChange={search.set}
        />
        <Section title="Tools">
          <Text value="概览" />
          <Text value="视觉" />
          <Text value="游戏 UI" />
        </Section>
        <Section title="Showcase">
          <Text value="当前页面" color="#63E6C2" />
          <Text value="组件状态" />
        </Section>
        <Section title="设置">
          <Text value="窗口" />
          <Text value="字体与语言" />
          <Text value="开发者工具" />
        </Section>
      </Sidebar>

      <Page title="DuiNative Showcase" subtitle="ADOFAI / Unity Mono / Native DUI">
        <Section title="运行状态">
          <Toggle
            label="启用演示功能"
            checked={model.enabled}
            onChange={command.setEnabled}
          />
          <Text value={model.status} />
        </Section>

        <Section
          title="实时参数"
          collapsible
          open={model.parametersOpen}
          onOpenChange={command.setParametersOpen}
        >
          <Slider
            label="飞行速度"
            min={100}
            max={1200}
            value={model.speed}
            onChange={command.setSpeed}
          />
          <NumberInput
            label="精确速度"
            min={100}
            max={1200}
            step={10}
            value={model.speed}
            onChange={command.setSpeed}
          />
          <Select
            label="显示模式"
            value={model.displayMode}
            options={[
              { label: "紧凑", value: "compact" },
              { label: "平衡", value: "balanced" },
              { label: "宽松", value: "comfortable" },
            ]}
            onChange={command.setDisplayMode}
          />
          <Slider
            label="背景模糊"
            min={0}
            max={32}
            value={model.blur}
            onChange={command.setBlur}
          />
          <Toggle
            label="显示高级设置"
            checked={model.advanced}
            onChange={command.setAdvanced}
          />
          <If when={model.advanced}>
            <KeyCapture
              label="菜单快捷键"
              value={model.menuHotkey}
              onChange={command.setMenuHotkey}
            />
            <FilePicker
              label="导入配置文件"
              value={model.importedFile}
              dialogTitle="选择 DuiNative 演示配置"
              onChange={command.setImportedFile}
            />
            <RangeSlider
              label="速度生效区间"
              min={100}
              max={1200}
              step={5}
              value={model.speedRange}
              onChange={command.setSpeedRange}
            />
            <MultiSelect
              label="启用的面板"
              placeholder="请选择面板"
              value={model.activePanels}
              options={[
                { label: "帧率图", value: "frame-time" },
                { label: "按键显示", value: "key-viewer" },
                { label: "运行日志", value: "log" },
              ]}
              onChange={command.setActivePanels}
            />
            <ColorPicker
              label="主题强调色"
              value={model.accentColor}
              onChange={command.setAccentColor}
            />
          </If>
        </Section>

        <Section title="配置与调试">
          <Button
            text="导出演示配置"
            disabled={!model.enabled}
            onClick={command.exportConfiguration}
          />
          <Button text="打开原生对话框" onClick={command.openDialog} />
          <MenuButton
            text="更多操作"
            items={[
              { id: "export", label: "导出配置", shortcut: "Ctrl+E" },
              { id: "dialog", label: "打开对话框", separatorBefore: true },
              { id: "toast", label: "显示通知" },
              { id: "unavailable", label: "尚不可用", disabled: true },
            ]}
            onSelect={command.runMenuAction}
          />
          <ContextMenu
            items={[
              { id: "export", label: "导出此配置" },
              { id: "dialog", label: "查看详细信息" },
              { id: "toast", label: "发送通知", separatorBefore: true },
            ]}
            onSelect={command.runMenuAction}
          >
            <Button text="在这里右键打开菜单" />
          </ContextMenu>
          <Tooltip text="通知由 C# 状态控制，不会在游戏端执行 JavaScript。">
            <Button text="显示右上角通知" onClick={command.showToast} />
          </Tooltip>
          <Button
            text={command.simulateWork.pending ? "取消模拟任务" : "运行可取消任务"}
            cancelWhenPending
            onClick={command.simulateWork}
          />
          <Progress
            label="命令执行进度"
            min={0}
            max={1}
            value={command.simulateWork.progress ? command.simulateWork.progress : 0}
          />
          <Text
            value={command.simulateWork.pending ? "命令正在执行，可再次点击取消" : model.status}
          />
          <Progress label="资源载入进度" min={0} max={1} value={model.loadProgress} />
          <Row>
            <Spinner />
            <Text value="原生动画指示器" />
          </Row>
          <Text value="F8 打开或关闭界面；游戏中不运行 JavaScript。" />
        </Section>

        <Section title="原生动态列表">
          <For each={model.metrics} key="id">
            {(metric) => (
              <Row>
                <Text value={metric.name + ": " + metric.value} />
              </Row>
            )}
          </For>
        </Section>

        <Section title="虚拟列表（200 项）">
          <VirtualList
            source={model.logEntries}
            key="id"
            estimatedRowHeight={30}
            height={180}
          >
            {(entry) => <Text value={entry.message} />}
          </VirtualList>
        </Section>

        <Section title="空状态">
          <EmptyState
            height={150}
            title="这里还没有配置"
            text="导入配置后，内容会出现在这里。"
            actionText="选择配置文件"
            onAction={command.openDialog}
          />
        </Section>

        <Section
          title="高频数据源"
          collapsible
          open={model.telemetryOpen}
          onOpenChange={command.setTelemetryOpen}
        >
          <Plot label="最近 240 帧耗时（毫秒）" height={150} source={model.frameTimes} />
          <SearchBar label="搜索运行日志" value={logSearch.value} onChange={logSearch.set} />
          <LogViewer
            height={180}
            rowHeight={24}
            follow
            filter={logSearch.value}
            levels={["information", "warning", "error"]}
            showCopy
            source={model.runtimeLogs}
          />
        </Section>

        <Section
          title="表格、树与按键"
          collapsible
          open={model.dataComponentsOpen}
          onOpenChange={command.setDataComponentsOpen}
        >
          <Table
            height={180}
            source={model.metrics}
            rowKey="id"
            selectedKey={model.selectedMetric}
            onSelectionChange={command.setSelectedMetric}
            sortKey={model.metricSortKey}
            sortDirection={model.metricSortDirection}
            onSort={command.sortMetrics}
            onCellChange={command.setMetricCell}
            onColumnResize={command.resizeMetricColumn}
            columns={[
              { key: "name", label: "项目", width: 150, sortable: true, resizable: true, editable: "text" },
              { key: "value", label: "当前值", sortable: true, resizable: true, editable: "text" },
            ]}
          />
          <Tree height={160} source={model.componentTree} />
          <KeyViewer height={120} columns={4} cellHeight={58} source={model.keyStates} />
        </Section>

        <StatusBar>
          <Text value="DuiNative 0.1.0-dev" />
        </StatusBar>

        <Dialog
          title="确认应用演示配置"
          open={model.dialogOpen}
          closeOnBackdrop
          onClose={command.closeDialog}
        >
          <Text value="这是由 .dui.tsx 声明、由游戏端原生绘制的对话框。" />
          <Button text="确认并关闭" onClick={command.closeDialog} />
        </Dialog>

        <If when={model.toastVisible}>
          <Toast
            title="DuiNative"
            text="通知组件已由 C# 状态控制。"
            kind="success"
            onDismiss={command.dismissToast}
          />
        </If>
      </Page>
    </AppShell>
  );
});

export const style = css`
  .glass-shell {
    --accent: #63e6c2;
    background-color: rgba(7, 14, 18, 0.92);
    color: #e7f1ef;
    gap: 14px;
    padding: 18px;
  }

  Sidebar {
    width: 310px;
    background-color: rgba(9, 20, 24, 0.92);
    border: 1px solid rgba(99, 230, 194, 0.16);
    border-radius: 9px;
    padding: 14px;
  }

  Page {
    background-color: rgba(9, 20, 24, 0.88);
    border: 1px solid rgba(99, 230, 194, 0.14);
    border-radius: 9px;
    padding: 18px;
  }

  Section {
    background-color: rgba(15, 31, 34, 0.86);
    border: 1px solid rgba(99, 230, 194, 0.12);
    border-radius: 8px;
    padding: 12px;
    gap: 8px;
    transition: border-color 120ms ease;
  }

  Section:hover {
    border-color: rgba(99, 230, 194, 0.45);
  }
`;
