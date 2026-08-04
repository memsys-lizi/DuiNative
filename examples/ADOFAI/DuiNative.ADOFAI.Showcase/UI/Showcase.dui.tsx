import {
  Button,
  Case,
  Column,
  For,
  If,
  NumberInput,
  Row,
  Section,
  Select,
  Slider,
  Switch,
  Text,
  TextInput,
  Toggle,
  css,
  defineView,
  type DuiCommand,
} from "@duinative/native";

interface ShowcaseModel {
  readonly enabled: boolean;
  readonly parametersOpen: boolean;
  readonly showDetails: boolean;
  readonly speed: number;
  readonly displayMode: string;
  readonly note: string;
  readonly status: string;
  readonly metrics: readonly Readonly<{
    id: number;
    name: string;
    value: string;
  }>[];
}

interface ShowcaseCommands {
  readonly setEnabled: DuiCommand<readonly [value: boolean]>;
  readonly setParametersOpen: DuiCommand<readonly [value: boolean]>;
  readonly setShowDetails: DuiCommand<readonly [value: boolean]>;
  readonly setSpeed: DuiCommand<readonly [value: number]>;
  readonly setDisplayMode: DuiCommand<readonly [value: string]>;
  readonly setNote: DuiCommand<readonly [value: string]>;
  readonly simulateWork: DuiCommand<readonly []>;
  readonly exportConfiguration: DuiCommand<readonly []>;
}

export default defineView<ShowcaseModel, ShowcaseCommands>(({ model, command }) => (
  <Column class="glass-shell">
    <Row class="topbar">
      <Column class="brand">
        <Text value="DuiNative" color="#63E6C2" />
        <Text value="ADOFAI / Unity Mono / Core UI" color="#8FA7A5" />
      </Column>
      <Text value="F8 显示或隐藏界面" color="#8FA7A5" />
    </Row>

    <Row class="workspace">
      <Column class="sidebar">
        <Text value="Showcase" color="#63E6C2" />
        <Text value="基础组件示例" />
        <Text value="TSX 组合布局" />
        <Text value="C# 数据绑定" />
        <Section title="说明">
          <Text value="主分支只提供基础积木。复杂页面由开发者自己用 TSX 组合。" />
        </Section>
      </Column>

      <Column class="content">
        <Section title="运行状态">
          <Toggle
            label="启用演示功能"
            checked={model.enabled}
            onChange={command.setEnabled}
          />
          <Text value={model.status} />
        </Section>

        <Section
          title="基础控件"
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
          <TextInput
            label="备注"
            placeholder="输入一段配置说明"
            value={model.note}
            onChange={command.setNote}
          />
          <Toggle
            label="显示控件说明"
            checked={model.showDetails}
            onChange={command.setShowDetails}
          />
          <If when={model.showDetails}>
            <Text value="这些控件由 Dear ImGui 绘制，数据由 C# 提供。" color="#8FA7A5" />
          </If>
          <Switch value={model.displayMode}>
            <Case value="compact"><Text value="当前：紧凑布局" /></Case>
            <Case value="balanced"><Text value="当前：平衡布局" /></Case>
            <Case value="comfortable"><Text value="当前：宽松布局" /></Case>
          </Switch>
        </Section>

        <Section title="C# 命令">
          <Row>
            <Button
              text={command.simulateWork.pending ? "执行中..." : "运行可取消任务"}
              cancelWhenPending
              onClick={command.simulateWork}
            />
            <Button text="导出演示配置" onClick={command.exportConfiguration} />
          </Row>
          <Text value={command.simulateWork.pending ? "任务运行中，再次点击可取消" : model.status} />
        </Section>

        <Section title="动态列表">
          <For each={model.metrics} key="id">
            {(metric) => (
              <Row class="metric-row">
                <Text value={metric.name} />
                <Text value={metric.value} color="#8FA7A5" />
              </Row>
            )}
          </For>
        </Section>
      </Column>
    </Row>

    <Row class="statusbar">
      <Text value="DuiNative 1.0.0 Core" color="#8FA7A5" />
      <Text value="玩家端不运行 JavaScript" color="#8FA7A5" />
    </Row>
  </Column>
));

export const style = css`
  .glass-shell {
    background-color: rgba(7, 14, 18, 0.92);
    color: #e7f1ef;
    gap: 14px;
    padding: 18px;
  }

  .topbar {
    align-items: center;
    justify-content: space-between;
  }

  .brand {
    gap: 2px;
  }

  .workspace {
    gap: 14px;
    align-items: stretch;
  }

  .sidebar {
    width: 250px;
    background-color: rgba(9, 20, 24, 0.92);
    border: 1px solid rgba(99, 230, 194, 0.16);
    border-radius: 9px;
    padding: 14px;
    gap: 10px;
  }

  .content {
    flex-grow: 1;
    background-color: rgba(9, 20, 24, 0.88);
    border: 1px solid rgba(99, 230, 194, 0.14);
    border-radius: 9px;
    padding: 14px;
    gap: 12px;
  }

  Section {
    background-color: rgba(15, 31, 34, 0.86);
    border: 1px solid rgba(99, 230, 194, 0.12);
    border-radius: 8px;
    padding: 12px;
    gap: 8px;
  }

  .metric-row {
    justify-content: space-between;
  }

  .statusbar {
    justify-content: space-between;
  }
`;
