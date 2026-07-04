using Application.Common;
using Application.DTOs.MentorMessageDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public class MentorDirectMessageService(
    IMentorDirectMessageRepository mentorMessageRepository,
    ICourseParticipantRepository courseParticipantRepository,
    IUserRepository userRepository,
    IFileService fileService,
    IChatNotifier chatNotifier) : IMentorDirectMessageService
{
    public async Task<List<GetMentorConversationDto>> GetMyConversationsAsync(int currentUserId)
    {
        var messages = await mentorMessageRepository.GetMyConversationsAsync(currentUserId);

        return messages
            .GroupBy(m => m.MentorId == currentUserId ? m.StudentId : m.MentorId)
            .Select(g =>
            {
                var last = g.OrderByDescending(m => m.SentAt).First();
                var otherUser = last.MentorId == currentUserId ? last.Student : last.Mentor;

                return new GetMentorConversationDto
                {
                    OtherUserId = otherUser.Id,
                    OtherUserName = otherUser.FullName,
                    OtherUserAvatarUrl = otherUser.AvatarUrl,
                    LastMessageText = last.Text ?? (last.FileUrl != null ? "📎 Файл" : null),
                    LastMessageAt = last.SentAt,
                    UnreadCount = g.Count(m => !m.IsRead && m.SenderId != currentUserId)
                };
            })
            .OrderByDescending(c => c.LastMessageAt)
            .ToList();
    }

    public async Task<List<ChatPartnerDto>> GetAvailablePartnersAsync(int currentUserId, string currentUserRole)
    {
        var partnerRole = currentUserRole switch
        {
            Roles.Student => ParticipantRole.Instructor,
            Roles.Instructor => ParticipantRole.Student,
            _ => (ParticipantRole?)null
        };

        if (partnerRole == null)
            return [];

        var partnerIds = await courseParticipantRepository.GetPartnerUserIdsAsync(currentUserId, partnerRole.Value);
        if (partnerIds.Count == 0)
            return [];

        var usersQuery = await userRepository.GetAllAsync();
        var partners = await usersQuery
            .Where(u => partnerIds.Contains(u.Id))
            .Select(u => new ChatPartnerDto
            {
                UserId = u.Id,
                FullName = u.FullName,
                AvatarUrl = u.AvatarUrl,
                Role = u.Role
            })
            .ToListAsync();

        return partners;
    }

    public async Task<Result<List<GetMentorMessageDto>>> GetThreadAsync(int otherUserId, int currentUserId, int page, int pageSize)
    {
        var (mentorId, studentId, error) = await ResolvePairAsync(currentUserId, otherUserId);
        if (error != null)
            return Result<List<GetMentorMessageDto>>.Fail(error, ErrorType.Validation);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 200 ? 50 : pageSize;

        var messages = await mentorMessageRepository.GetThreadAsync(mentorId, studentId, page, pageSize);
        return Result<List<GetMentorMessageDto>>.Ok(messages.Select(m => MapToDto(m, currentUserId)).ToList());
    }

    public async Task<Result<GetMentorMessageDto>> SendAsync(SendMentorMessageDto dto, int currentUserId, IFormFile? file)
    {
        if (string.IsNullOrWhiteSpace(dto.Text) && file == null)
            return Result<GetMentorMessageDto>.Fail("Message must contain text or a file", ErrorType.Validation);

        var (mentorId, studentId, error) = await ResolvePairAsync(currentUserId, dto.ReceiverUserId);
        if (error != null)
            return Result<GetMentorMessageDto>.Fail(error, ErrorType.Validation);

        string? fileUrl = null;
        if (file != null)
        {
            try
            {
                fileUrl = await fileService.UploadChatFileAsync(file, $"dm-{mentorId}-{studentId}");
            }
            catch (ArgumentException ex)
            {
                return Result<GetMentorMessageDto>.Fail(ex.Message, ErrorType.Validation);
            }
        }

        var message = new MentorDirectMessage
        {
            MentorId = mentorId,
            StudentId = studentId,
            SenderId = currentUserId,
            Text = string.IsNullOrWhiteSpace(dto.Text) ? null : dto.Text.Trim(),
            FileUrl = fileUrl
        };

        await mentorMessageRepository.AddAsync(message);

        var result = MapToDto(message, currentUserId);
        await chatNotifier.NotifyMentorMessageAsync(dto.ReceiverUserId, result);

        return Result<GetMentorMessageDto>.Ok(result);
    }

    public async Task<Result<string>> MarkThreadAsReadAsync(int otherUserId, int currentUserId)
    {
        var (mentorId, studentId, error) = await ResolvePairAsync(currentUserId, otherUserId);
        if (error != null)
            return Result<string>.Fail(error, ErrorType.Validation);

        await mentorMessageRepository.MarkThreadAsReadAsync(mentorId, studentId, currentUserId);
        return Result<string>.Ok("Thread marked as read");
    }

    private async Task<(int MentorId, int StudentId, string? Error)> ResolvePairAsync(int currentUserId, int otherUserId)
    {
        var currentUser = await userRepository.GetByIdAsync(currentUserId);
        var otherUser = await userRepository.GetByIdAsync(otherUserId);

        if (currentUser == null || otherUser == null)
            return (0, 0, "User not found");

        int mentorId, studentId;
        if (currentUser.Role == Roles.Instructor && otherUser.Role == Roles.Student)
            (mentorId, studentId) = (currentUserId, otherUserId);
        else if (currentUser.Role == Roles.Student && otherUser.Role == Roles.Instructor)
            (mentorId, studentId) = (otherUserId, currentUserId);
        else
            return (0, 0, "Direct messages are only allowed between a mentor and a student");

        if (!await courseParticipantRepository.ShareAnyCourseAsync(mentorId, studentId))
            return (0, 0, "You do not share a course with this user");

        return (mentorId, studentId, null);
    }

    private static GetMentorMessageDto MapToDto(MentorDirectMessage m, int currentUserId) => new()
    {
        Id = m.Id,
        MentorId = m.MentorId,
        StudentId = m.StudentId,
        SenderId = m.SenderId,
        IsMine = m.SenderId == currentUserId,
        Text = m.Text,
        FileUrl = m.FileUrl,
        SentAt = m.SentAt,
        IsRead = m.IsRead
    };
}
