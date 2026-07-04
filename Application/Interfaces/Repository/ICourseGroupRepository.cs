using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface ICourseGroupRepository
{
    Task<IQueryable<CourseGroup>> GetAllAsync();
    Task<CourseGroup?> GetByIdAsync(int id);
    Task<List<CourseGroup>> GetByCourseAsync(int courseId);
    Task<CourseGroup?> GetByCourseAndTypeAsync(int courseId, bool isMentorGroup);
    Task<List<CourseGroup>> GetMyGroupsAsync(int userId);
    Task AddAsync(CourseGroup group);
}
