using Application.DTOs.MentorMessageDto;
using Application.Results;
using Microsoft.AspNetCore.Http;

namespace Application.Interfaces.Services;

public interface IMentorDirectMessageService
{
    Task<List<GetMentorConversationDto>> GetMyConversationsAsync(int currentUserId);
    Task<List<ChatPartnerDto>> GetAvailablePartnersAsync(int currentUserId, string currentUserRole);
    Task<Result<List<GetMentorMessageDto>>> GetThreadAsync(int otherUserId, int currentUserId, int page, int pageSize);
    Task<Result<GetMentorMessageDto>> SendAsync(SendMentorMessageDto dto, int currentUserId, IFormFile? file);
    Task<Result<string>> MarkThreadAsReadAsync(int otherUserId, int currentUserId);
}
