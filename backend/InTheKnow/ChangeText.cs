using System.Text.Json.Nodes;

namespace InTheKnow;

// How a change reads, in one language and time zone: the same in an email and in a notification on a device (019 FR-007),
// which leaves out the year to stay short.
sealed class ChangeText(string language, TimeZoneInfo zone, bool year = true)
{
    string T(string key) => Texts.Get(language, key);

    public string LabelText(ChangeView c) => c.Kind switch
    {
        "added" or "removed" => T("kind." + c.Kind),
        _ when c.Field == "time" => T("kind.time"),
        _ => KindName(c.Field!),
    };

    // Where an added or removed event is or was (FR-019).
    public string? WhereOf(ChangeView c) => (c.Kind == "added" ? c.NewValue : c.OldValue)?["fields"] is JsonObject f ? Where(f) : null;

    // The event's date and time; before → after for a time change.
    public string When(ChangeView c) => c is { Kind: "changed", Field: "time" }
        ? $"{Value(c.OldValue)} → {Value(c.NewValue)}"
        : (c.EventAfter ?? (c.Kind == "added" ? c.NewValue : null) ?? c.EventBefore ?? c.OldValue) is JsonObject s && Range(s) is { } r
            ? r
            : Date(c.EventStartsAt);

    // What changed: the kind name, with its old and new value for a field change.
    public string What(ChangeView c) => c.Kind switch
    {
        // FR-019: an added or removed event shows where it is or was.
        "added" or "removed" => WhereOf(c) is { } w
            ? $"{T("kind." + c.Kind)}: {w}"
            : T("kind." + c.Kind),
        _ when c.Field == "time" => T("kind.time"),
        _ => $"{KindName(c.Field!)}: {Value(c.OldValue)} → {Value(c.NewValue)}",
    };

    // The rooms, else the location, as recorded.
    string? Where(JsonObject fields) => fields["rooms"] is JsonArray { Count: > 0 } ? Value(fields["rooms"]) : FilterRules.Text(fields["location"]);

    string KindName(string field) => field switch
    {
        "type" => T("kind.activityType"),
        "name" or "status" or "location" or "description" or "rooms" or "teachers" or "groups" => T("kind." + field),
        _ when field.StartsWith("details.", StringComparison.Ordinal) => field["details.".Length..],
        _ => field,
    };

    public string Value(JsonNode? v) => v switch
    {
        JsonArray a when a.Count > 0 => string.Join(", ", a.Select(x => FilterRules.Text(x) ?? x?.ToJsonString() ?? "")),
        JsonObject o => Range(o) ?? o.ToJsonString(),
        JsonValue s when FilterRules.Text(s) is { Length: > 0 } t => t,
        JsonValue s when s.GetValueKind() != System.Text.Json.JsonValueKind.String => s.ToJsonString(),
        _ => "–",
    };

    string? Range(JsonObject s)
    {
        if (!DateTimeOffset.TryParse(FilterRules.Text(s["start"]), null, System.Globalization.DateTimeStyles.AssumeUniversal, out var start)) return null;
        if (!DateTimeOffset.TryParse(FilterRules.Text(s["end"]), null, System.Globalization.DateTimeStyles.AssumeUniversal, out var end)) return Date(start);
        var (a, b) = (TimeZoneInfo.ConvertTime(start, zone), TimeZoneInfo.ConvertTime(end, zone));
        return a.Date == b.Date ? $"{Date(start)}–{b:HH:mm}" : $"{Date(start)} – {Date(end)}";
    }

    public string Date(DateTimeOffset t) => Texts.Date(language, zone, t, year);
}
