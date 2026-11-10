import "./DataTable.css";

type DataTableProps = {
  data: Record<string, string>[];
  columns: string[];
  totalRows: number;
};

export const DataTable = ({ columns, data, totalRows }: DataTableProps) => {
  return (
    <div className="data-table-card">
      <div className="data-table-scroll">
        <table>
          <thead>
            <tr>
              {columns.map((column) => (
                <th key={column}>{column}</th>
              ))}
            </tr>
          </thead>
          <tbody>
            {data.map((row, index) => (
              <tr key={index}>
                {columns.map((column) => (
                  <td key={column}>{row[column]}</td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {totalRows > data.length && (
        <div className="data-table-caption">
          Showing {data.length} of {totalRows} rows
        </div>
      )}
    </div>
  );
};
