using Application.Common;
using Application.DTOs.CourseParticipantDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Constants;

namespace Application.Services;

public class CourseParticipantService(
    ICourseParticipantRepository participantRepository,
    ICourseRepository courseRepository) : ICourseParticipantService
{
    public async Task<Result<List<GetCourseParticipantDto>>> GetByCourseAsync(int courseId, int currentUserId, string currentUserRole)
    {
        var course = await courseRepository.GetByIdAsync(courseId);
        if (course == null)
            return Result<List<GetCourseParticipantDto>>.Fail("Course not found", ErrorType.NotFound);

        if (currentUserRole != Roles.Admin)
        {
            var isOwner = currentUserRole == Roles.Instructor && course.InstructorId == currentUserId;
            var isParticipant = await participantRepository.IsParticipantAsync(courseId, currentUserId);

            // "Участники видят только свой курс": anyone who isn't the course's own instructor or
            // a recorded participant (student/mentor) of THIS course is denied, even other
            // instructors/students who belong to different courses entirely.
            if (!isOwner && !isParticipant)
                return Result<List<GetCourseParticipantDto>>.Fail("You do not have access to this course", ErrorType.Forbidden);
        }

        var participants = await participantRepository.GetByCourseAsync(courseId);
        var dtos = participants.Select(p => new GetCourseParticipantDto
        {
            Id = p.Id,
            CourseId = p.CourseId,
            UserId = p.UserId,
            FullName = p.User.FullName,
            Email = p.User.Email,
            AvatarUrl = p.User.AvatarUrl,
            Role = p.Role.ToString(),
            JoinedAt = p.JoinedAt
        }).ToList();

        return Result<List<GetCourseParticipantDto>>.Ok(dtos);
    }
}
