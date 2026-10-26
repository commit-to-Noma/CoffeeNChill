namespace CoffeeNChill.Gateway.Configuration;

/// <summary>Where the Azure Functions app lives. Bound from the "Functions" config section.</summary>
public class FunctionsApiOptions
{
    public const string SectionName = "FunctionsApi";

    /// <summary>Base URL including the /api route prefix, e.g. http://localhost:7071/api</summary>
    public string BaseUrl { get; set; } = "http://localhost:7071/api";

    public int TimeoutSeconds { get; set; } = 30;
}
