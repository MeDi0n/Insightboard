using System.Text.Json;
using Insightboard.Api.Models.Charts;

namespace Insightboard.Api.Ai.Prompts;

public class DashboardPromptBuilder
{
    public string Build(List<string> columns, List<string> errors, int ChartCount)
    {
        var prompt = $$"""
                You are an assistant that builds a dashboard. Columns: {{string.Join(
                ", ",
                columns
            )}}. Respond ONLY with JSON like: {"charts":[{"type":"bar","title":"...","x":"...","y":"..."}]}. type must be "bar" or "line"; Return exactly {{ChartCount}} charts; x and y must be from the columns.  Return ONLY the raw JSON object. Do NOT wrap it in markdown code fences (no ``` or ```json). Do NOT add any explanation before or after.
            """;

        if (errors.Count > 0)
        {
            prompt += $"previous errors: {string.Join(", ", errors)} - fix them";
        }
        return prompt;
    }

    public string BuildEdit(
        List<string> columns,
        List<string> errors,
        List<ChartSpec> currentCharts,
        string userEditText
    )
    {
        var prompt = $$"""
                You are an assistant that edits an existing dashboard. Columns: {{string.Join(
                ", ",
                columns
            )}}. Respond ONLY with JSON like: {"charts":[{"type":"bar","title":"...","x":"...","y":"..."}]}. type must be "bar" or "line"; Chart are: {{JsonSerializer.Serialize(currentCharts)}};  Apply the request and return the full updated list of charts, between 1 and 6 charts; The user asks: {{userEditText}}, x and y must be from the columns.  Return ONLY the raw JSON object. Do NOT wrap it in markdown code fences (no ``` or ```json). Do NOT add any explanation before or after.
            """;

        if (errors.Count > 0)
        {
            prompt += $"previous errors: {string.Join(", ", errors)} - fix them";
        }
        return prompt;
    }
}
