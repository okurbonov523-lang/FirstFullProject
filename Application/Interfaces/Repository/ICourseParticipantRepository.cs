using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces.Repository;

public interface ICourseParticipantRepository
{
    Task<List<CourseParticipant>> GetByCourseAsync(int courseId);
    Task<bool> IsParticipantAsync(int courseId, int userId);
    Task<CourseParticipant?> GetAsync(int courseId, int userId);
    Task<bool> ShareAnyCourseAsync(int userId1, int userId2);
    Task<List<int>> GetPartnerUserIdsAsync(int userId, ParticipantRole partnerRole);
    Task AddAsync(CourseParticipant participant);
}
