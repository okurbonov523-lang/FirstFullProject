using Application.DTOs.CourseParticipantDto;
using Application.Results;

namespace Application.Interfaces.Services;

public interface ICourseParticipantService
{
    Task<Result<List<GetCourseParticipantDto>>> GetByCourseAsync(int courseId, int currentUserId, string currentUserRole);
}
