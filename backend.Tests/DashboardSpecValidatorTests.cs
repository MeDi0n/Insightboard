using Insightboard.Api.Ai.Validation;

namespace DashboardSpecValidatorTests;

public class DashboardSpecValidatorTests
{
    [Fact]
    public void Validate_ValidResponse_ReturnsValid()
    {
        // Arrange
        var validator = new DashboardSpecValidator();
        var example = """
            {"charts":[{"type":"bar","title":"sales","x":"month","y":"sales"}]}
            """;
        List<string> columns = ["month", "sales"];

        // Act
        var result = validator.Validate(example, columns, 1);

        // Assert
        Assert.NotNull(result.Spec);
        Assert.Single(result.Spec!.Charts);
        Assert.Equal("sales", result.Spec!.Charts[0].Title);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_BrokenJson_ReturnsInvalid()
    {
        // Arrange
        var validator = new DashboardSpecValidator();
        var example = "hello";
        List<string> columns = ["month", "sales"];

        // Act
        var result = validator.Validate(example, columns, 1);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("invalid Json", result.Errors!);
    }

    [Fact]
    public void Validate_NoColumns_ReturnsInvalid()
    {
        // Arrange
        var validator = new DashboardSpecValidator();
        var example = """
            {"charts":[{"type":"bar","title":"sales","x":"month","y":"sales"}]}
            """;
        List<string> columns = [];

        // Act
        var result = validator.Validate(example, columns, 1);

        // Assert
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_NoCharts_ReturnsInvalid()
    {
        // Arrange
        var validator = new DashboardSpecValidator();
        var example = """
            {"charts":[{}]}
            """;
        List<string> columns = ["month", "sales"];

        // Act
        var result = validator.Validate(example, columns, 1);

        // Assert
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_UnknownColumn_ReturnsInvalid()
    {
        // Arrange
        var validator = new DashboardSpecValidator();
        var example = """
            {"charts":[{"type":"bar","title":"sales","x":"banana","y":"sales"}]}
            """;
        List<string> columns = ["month", "sales"];

        // Act
        var result = validator.Validate(example, columns, 1);

        // Assert
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_EmptyChartFields_ReturnsAllErrors()
    {
        // Arrange
        var validator = new DashboardSpecValidator();
        var example = """
            {"charts":[{"type":"","title":"","x":"","y":""}]}
            """;
        List<string> columns = ["month", "sales"];

        // Act
        var result = validator.Validate(example, columns, 1);

        // Assert
        Assert.Equal(4, result.Errors!.Count);
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_BrokenJson_ReturnsSingleError()
    {
        // Arrange
        var validator = new DashboardSpecValidator();
        var example = "hello";
        List<string> columns = ["month", "sales"];

        // Act
        var result = validator.Validate(example, columns, 1);

        // Assert
        Assert.Single(result.Errors!);
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_EmptyChartType_ReturnsStructureError()
    {
        // Arrange
        var validator = new DashboardSpecValidator();
        var example = """
            {"charts":[{"type":"","title":"sales","x":"month","y":"sales"}]}
            """;
        List<string> columns = ["month", "sales"];

        // Act
        var result = validator.Validate(example, columns, 1);

        // Assert
        Assert.Contains("chart type is empty", result.Errors!);
        Assert.DoesNotContain("unsupported chart type", result.Errors!);
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_NullCharts_ReturnsInvalid()
    {
        // Arrange
        var validator = new DashboardSpecValidator();
        var example = """
            {"charts": null}
            """;
        List<string> columns = ["month", "sales"];

        // Act
        var result = validator.Validate(example, columns, 1);

        // Assert
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_InvalidDashboardCount_ReturnsInvalid()
    {
        // Arrange
        var validator = new DashboardSpecValidator();
        var example = """
            {"charts":[{"type":"bar","title":"sales","x":"month","y":"sales"}]}
            """;
        List<string> columns = ["month", "sales"];

        // Act
        var result = validator.Validate(example, columns, 2);

        // Assert
        Assert.Contains("Expected: 2 Received: 1", result.Errors!);
    }

    [Fact]
    public void Validate_EditWithTooManyCharts_ReturnsInvalid()
    {
        // Arrange
        var validator = new DashboardSpecValidator();
        var example = """
            {"charts":[{"type":"bar","title":"sales","x":"month","y":"sales"}, {"type":"bar","title":"sales","x":"month","y":"sales"}, {"type":"bar","title":"sales","x":"month","y":"sales"}, {"type":"bar","title":"sales","x":"month","y":"sales"}, {"type":"bar","title":"sales","x":"month","y":"sales"}, {"type":"bar","title":"sales","x":"month","y":"sales"}, {"type":"bar","title":"sales","x":"month","y":"sales"}]}
            """;
        List<string> columns = ["month", "sales"];

        // Act
        var result = validator.Validate(example, columns, null);

        // Assert
        Assert.Contains("At most 6 charts allowed, received: 7", result.Errors!);
    }
}
