using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Attendance;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class SaveAttendanceRequest : IValidatableObject
{
    [MinLength(1), MaxLength(100)] public required IReadOnlyList<AttendanceStudentRequest> Students { get; init; }
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Students != null && Students.Any(s => s == null))
            yield return new ValidationResult("لا يمكن أن تحتوي قائمة الطلاب عنصراً فارغاً.", [nameof(Students)]);
    }
}
