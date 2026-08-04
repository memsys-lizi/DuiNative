import { Page, Text, defineView } from "@duinative/native";

export default defineView(({ model }) => (
  <Page title={model.title}>
    <Text value={model.count + 1} />
  </Page>
));
