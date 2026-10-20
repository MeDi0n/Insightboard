import { ChartType, type ChartSpec } from "../../models/ChartModel";
import BarChart from "./BarChart";
import LineChart from "./LineChart";

export type ChartProps = { chart: ChartSpec; data: Record<string, string>[] };

const Chart = ({ chart, data }: ChartProps) => {
  switch (chart.type) {
    case ChartType.Line:
      return <LineChart chart={chart} data={data} />;
    case ChartType.Bar:
      return <BarChart chart={chart} data={data} />;
    default: {
      const unhandled: never = chart.type;
      console.error("Unknown chart type:", unhandled);
      return null;
    }
  }
};

export default Chart;
