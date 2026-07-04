using Domain.Entities;

namespace Application.Interfaces.Repository;

public interface IGroupMemberRepository
{
    Task<bool> IsMemberAsync(int courseGroupId, int userId);
    Task<List<GroupMember>> GetMembersAsync(int courseGroupId);
    Task AddAsync(GroupMember member);
    Task RemoveAsync(int courseGroupId, int userId);
}
