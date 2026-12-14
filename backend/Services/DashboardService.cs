using System.Diagnostics;
using Insightboard.Api.Ai;
using Insightboard.Api.Ai.Prompts;
using Insightboard.Api.Ai.Validation;
using Insightboard.Api.Background;
using Insightboard.Api.Files.Parsing;
using Insightboard.Api.Models.AiCalls;
using Insightboard.Api.Models.Dashboards;
using Insightboard.Api.Services.Abstractions;
using Insightboard.Api.Storage;

namespace Insightboard.Api.Services;

public class DashboardService : IDashboardService
{
    private readonly IAiProvider _ai;
    private readonly DashboardSpecValidator _validator;
    private readonly DashboardPromptBuilder _builder;
    private readonly IEnumerable<IFileParser> _parsers;
    private readonly DashboardStore _store;
    private readonly DashboardGenerationQueue _queue;
    private readonly AiCallLogStore _aiCallLogStore;

    public DashboardService(
        IAiProvider ai,
        DashboardSpecValidator validator,
        DashboardPromptBuilder builder,
        IEnumerable<IFileParser> parsers,
        DashboardStore store,
        DashboardGenerationQueue queue,
        AiCallLogStore aiCallLogStore
    )
    {
        _ai = ai;
        _validator = validator;
        _builder = builder;
        _parsers = parsers;
        _store = store;
        _queue = queue;
        _aiCallLogStore = aiCallLogStore;
    }

    public async Task<DashboardSpec?> GenerateAsync(
        Guid dashboardId,
        TableData parsed,
        int ChartCount
    )
    {
        var columns = parsed.Columns;
        var errors = new List<string>();
        for (int i = 0; i < 3; i++)
        {
            var prompt = _builder.Build(columns, errors, ChartCount);

            var stopwatch = Stopwatch.StartNew();
            var response = await _ai.SendMessageAsync(prompt);
            var durationMs = (int)stopwatch.ElapsedMilliseconds;

            var result = _validator.Validate(response.Text, columns, ChartCount);

            await _aiCallLogStore.AddAsync(
                new AiCallLog
                {
                    Id = Guid.NewGuid(),
                    DashboardId = dashboardId,
                    Attempt = i + 1,
                    Model = response.Model,
                    InputTokens = response.InputTokens,
                    OutputTokens = response.OutputTokens,
                    DurationMs = durationMs,
                    IsValid = result.IsValid,
                    CreatedAt = DateTimeOffset.UtcNow,
                }
            );

            if (result.IsValid)
            {
                result.Spec!.Data = parsed.Rows;
                result.Spec!.Columns = parsed.Columns;
                return result.Spec;
            }
            errors = result.Errors ?? new List<string>();
        }
        return null;
    }

    public async Task<DashboardSpec?> EditAsync(Guid dashboardId, string userEditText)
    {
        var dashboard = await _store.Get(dashboardId);

        if (dashboard == null || dashboard.Spec == null)
        {
            return null;
        }

        var columns = dashboard.Spec.Columns;
        var errors = new List<string>();

        for (int i = 0; i < 3; i++)
        {
            var prompt = _builder.BuildEdit(columns, errors, dashboard.Spec.Charts, userEditText);

            var stopwatch = Stopwatch.StartNew();
            var response = await _ai.SendMessageAsync(prompt);

            var durationMs = (int)stopwatch.ElapsedMilliseconds;

            var result = _validator.Validate(response.Text, columns, null);

            await _aiCallLogStore.AddAsync(
                new AiCallLog
                {
                    Id = Guid.NewGuid(),
                    DashboardId = dashboardId,
                    Attempt = i + 1,
                    Model = response.Model,
                    InputTokens = response.InputTokens,
                    OutputTokens = response.OutputTokens,
                    DurationMs = durationMs,
                    IsValid = result.IsValid,
                    CreatedAt = DateTimeOffset.UtcNow,
                }
            );

            if (result.IsValid)
            {
                result.Spec!.Data = dashboard.Spec.Data;
                result.Spec!.Columns = dashboard.Spec.Columns;
                return result.Spec;
            }
            errors = result.Errors ?? new List<string>();
        }

        return null;
    }

    public async Task<DashboardEditStatus> RequestEditAsync(Guid dashboardId, string userEditText)
    {
        var isTextEmpty = string.IsNullOrWhiteSpace(userEditText);
        if (isTextEmpty)
        {
            return DashboardEditStatus.EmptyMessage;
        }

        var dashboard = await _store.Get(dashboardId);
        if (dashboard == null)
        {
            return DashboardEditStatus.NotFound;
        }

        if (dashboard.Status == DashboardStatus.Processing)
        {
            return DashboardEditStatus.AlreadyProcessing;
        }
        dashboard.Status = DashboardStatus.Processing;
        await _store.Update(dashboard);
        await _queue.EnqueueAsync(
            new DashboardEditJob { UserEditText = userEditText, DashboardId = dashboardId }
        );

        return DashboardEditStatus.Queued;
    }

    private const long MaxFileSizeBytes = 5 * 1024 * 1024;
    private const int MaxChartCount = 6;
    private const int DefaultChartCount = 2;

    public async Task<CreateDashboardResult> CreateAsync(
        Stream stream,
        string filename,
        int? chartCount
    )
    {
        var requestedChartCount = chartCount ?? DefaultChartCount;

        if (requestedChartCount > MaxChartCount || requestedChartCount <= 0)
        {
            return new CreateDashboardResult
            {
                IsSuccess = false,
                Error = $"The charts must be from 1 to {MaxChartCount}",
            };
        }

        if (stream.Length == 0)
        {
            return new CreateDashboardResult
            {
                IsSuccess = false,
                Error = "File is empty or was not provided.",
            };
        }

        if (stream.Length > MaxFileSizeBytes)
        {
            return new CreateDashboardResult
            {
                IsSuccess = false,
                Error = "The file is larger than 5 MB.",
            };
        }

        var ext = Path.GetExtension(filename);
        var parser = _parsers.FirstOrDefault(p => p.AllowedExtension(ext));
        if (parser == null)
        {
            return new CreateDashboardResult
            {
                IsSuccess = false,
                Error = "Unsupported file type. Upload .csv, .xlsx or .pdf.",
            };
        }

        TableData parsed;
        try
        {
            parsed = parser.Parse(stream);
        }
        catch
        {
            return new CreateDashboardResult
            {
                IsSuccess = false,
                Error = "Cannot read that file.",
            };
        }

        if (parsed.Rows.Count == 0)
        {
            return new CreateDashboardResult
            {
                IsSuccess = false,
                Error = "The file has no data rows.",
            };
        }

        var maxCurrentCharts = (parsed.Columns.Count - 1) * 2;

        if (requestedChartCount > maxCurrentCharts)
        {
            return new CreateDashboardResult
            {
                IsSuccess = false,
                Error = $"The charts must be from 1 to {maxCurrentCharts}",
            };
        }

        var id = Guid.NewGuid();
        var dashboard = new DashboardModel
        {
            Status = DashboardStatus.Processing,
            Id = id,
            FileName = filename,
            CreatedAt = DateTimeOffset.UtcNow,
            ChartCount = requestedChartCount,
        };
        await _store.Add(dashboard);
        await _queue.EnqueueAsync(
            new DashboardGenerationJob
            {
                DashboardId = id,
                Table = parsed,
                ChartCount = requestedChartCount,
            }
        );

        return new CreateDashboardResult { IsSuccess = true, Id = id };
    }

    public async Task<IReadOnlyCollection<DashboardListItem>> GetAll()
    {
        return (await _store.GetAll())
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new DashboardListItem
            {
                Id = d.Id,
                FileName = d.FileName,
                CreatedAt = d.CreatedAt,
                Status = d.Status,
            })
            .ToList();
    }
}
