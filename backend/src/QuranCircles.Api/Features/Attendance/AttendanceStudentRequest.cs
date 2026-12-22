using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Attendance;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class AttendanceStudentRequest
{
    public required Guid StudentId { get; init; }
    [Range(1, 3)] public required short Status { get; init; }
    private string? notes;
    [MaxLength(10000)] public string? Notes { get => notes; init { notes = value; NotesSupplied = true; } }
    [JsonIgnore] public bool NotesSupplied { get; private init; }
    [Range(typeof(uint), "1", "4294967295")] public uint? Version { get; init; }
}
