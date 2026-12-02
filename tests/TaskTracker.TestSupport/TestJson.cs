using System.Text.Json;
using System.Text.Json.Serialization;

namespace TaskTracker.TestSupport;

/// <summary>Client-side JSON settings matching the APIs (web defaults + string enums).</summary>
public static class TestJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };
}
