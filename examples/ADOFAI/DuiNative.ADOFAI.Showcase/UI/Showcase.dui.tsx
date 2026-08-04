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
  <Column class="demo-window" center width={680} height={540}>
    <Row class="titlebar">
      <Column>
        <Text value="DuiNative Core" color="#63E6C2" />
        <Text value="基础组件示例" color="#8FA7A5" />
      </Column>
      <Text value="F8 显示 / 隐藏" color="#8FA7A5" />
    </Row>

    <Row class="main-columns">
      <Column width="50%">
        <Section title="基础控件" collapsible open={model.parametersOpen} onOpenChange={command.setParametersOpen}>
          <Toggle label="启用功能" checked={model.enabled} onChange={command.setEnabled} />
          <Slider label="速度" min={100} max={1200} value={model.speed} onChange={command.setSpeed} />
          <NumberInput label="精确速度" min={100} max={1200} step={10} value={model.speed} onChange={command.setSpeed} />
          <TextInput label="备注" placeholder="输入文字" value={model.note} onChange={command.setNote} />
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
        </Section>

        <Section title="条件和状态">
          <Toggle label="显示说明" checked={model.showDetails} onChange={command.setShowDetails} />
          <If when={model.showDetails}>
            <Text value="这些控件由 Dear ImGui 绘制，数据由 C# 提供。" color="#8FA7A5" />
          </If>
          <Switch value={model.displayMode}>
            <Case value="compact"><Text value="当前模式：紧凑" /></Case>
            <Case value="balanced"><Text value="当前模式：平衡" /></Case>
            <Case value="comfortable"><Text value="当前模式：宽松" /></Case>
          </Switch>
        </Section>
      </Column>

      <Column width="50%">
        <Section title="按钮和 C# 命令">
          <Row>
            <Button text="导出" onClick={command.exportConfiguration} />
            <Button
              text={command.simulateWork.pending ? "执行中" : "运行任务"}
              cancelWhenPending
              onClick={command.simulateWork}
            />
          </Row>
          <Text value={command.simulateWork.pending ? "再次点击可以取消任务" : model.status} />
        </Section>

        <Section title="For 动态列表">
          <For each={model.metrics} key="id">
            {(metric) => (
              <Row class="metric-row">
                <Text value={metric.name} />
                <Text value={metric.value} color="#8FA7A5" />
              </Row>
            )}
          </For>
        </Section>

        <Section title="说明">
          <Text value="这是一个普通 TSX 页面，不需要 AppShell、Table 或图表组件。" />
          <Text value="开发者可以用这些基础积木继续组合自己的界面。" color="#8FA7A5" />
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
  .demo-window {
    width: 680px;
    height: 540px;
    background-color: rgba(7, 14, 18, 0.96);
    color: #e7f1ef;
    border: 1px solid rgba(99, 230, 194, 0.28);
    border-radius: 10px;
    padding: 16px;
    gap: 12px;
  }

  .titlebar {
    align-items: center;
    justify-content: space-between;
  }

  .main-columns {
    gap: 12px;
    align-items: stretch;
  }

  Section {
    background-color: rgba(15, 31, 34, 0.9);
    border: 1px solid rgba(99, 230, 194, 0.16);
    border-radius: 8px;
    padding: 10px;
    gap: 6px;
  }

  .metric-row {
    justify-content: space-between;
  }

  .statusbar {
    justify-content: space-between;
  }
`;
