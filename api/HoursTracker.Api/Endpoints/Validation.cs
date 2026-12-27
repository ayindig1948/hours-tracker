namespace HoursTracker.Api.Endpoints;

public static class Validation
{
    public static IResult Problem(params (string Field, string Message)[] errors) =>
        Results.ValidationProblem(errors
            .GroupBy(e => e.Field)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray()));

    public static bool IsBlank(string? s) => string.IsNullOrWhiteSpace(s);
}
