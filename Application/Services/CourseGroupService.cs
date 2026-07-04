using Application.Common;
using Application.DTOs.ChatDto;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Application.Results;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace Application.Services;

public class CourseGroupService(
    ICourseGroupRepository courseGroupRepository,
    IGroupMemberRepository groupMemberRepository,
    IGroupMessageRepository groupMessageRepository,
    ICourseParticipantRepository courseParticipantRepository,
    ICourseRepository courseRepository,
    IUserRepository userRepository,
    IFileService fileService,
    IChatNotifier chatNotifier) : ICourseGroupService
{
    public async Task<List<GetCourseGroupDto>> GetMyGroupsAsync(int currentUserId)
    {
        var groups = await courseGroupRepository.GetMyGroupsAsync(currentUserId);
        var result = new List<GetCourseGroupDto>();

        foreach (var g in groups)
        {
            var lastMessage = await groupMessageRepository.GetLastMessageAsync(g.Id);
            var memberCount = (await groupMemberRepository.GetMembersAsync(g.Id)).Count;

            result.Add(new GetCourseGroupDto
            {
                Id = g.Id,
                Name = g.Name,
                IsMentorGroup = g.IsMentorGroup,
                CourseId = g.CourseId,
                CourseTitle = g.Course.Title,
                MemberCount = memberCount,
                LastMessagePreview = lastMessage?.Text
                    ?? (lastMessage?.FileName != null ? $"📎 {lastMessage.FileName}" : null),
                LastMessageAt = lastMessage?.SentAt
            });
        }

        return result.OrderByDescending(g => g.LastMessageAt ?? DateTime.MinValue).ToList();
    }

    public async Task<Result<List<GetGroupMessageDto>>> GetMessagesAsync(int courseGroupId, int currentUserId, int page, int pageSize)
    {
        if (!await groupMemberRepository.IsMemberAsync(courseGroupId, currentUserId))
            return Result<List<GetGroupMessageDto>>.Fail("You are not a member of this group", ErrorType.Forbidden);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 200 ? 50 : pageSize;

        var messages = await groupMessageRepository.GetPageAsync(courseGroupId, page, pageSize);
        return Result<List<GetGroupMessageDto>>.Ok(messages.Select(m => MapToDto(m, currentUserId)).ToList());
    }

    public async Task<Result<GetGroupMessageDto>> SendMessageAsync(int courseGroupId, int currentUserId, SendGroupMessageDto dto, IFormFile? file)
    {
        if (!await groupMemberRepository.IsMemberAsync(courseGroupId, currentUserId))
            return Result<GetGroupMessageDto>.Fail("You are not a member of this group", ErrorType.Forbidden);

        if (string.IsNullOrWhiteSpace(dto.Text) && file == null)
            return Result<GetGroupMessageDto>.Fail("Message must contain text or a file", ErrorType.Validation);

        var sender = await userRepository.GetByIdAsync(currentUserId);
        if (sender == null)
            return Result<GetGroupMessageDto>.Fail("User not found", ErrorType.NotFound);

        GroupMessage? replyTarget = null;
        User? replySender = null;
        if (dto.ReplyToMessageId.HasValue)
        {
            replyTarget = await groupMessageRepository.GetByIdAsync(dto.ReplyToMessageId.Value);
            if (replyTarget == null || replyTarget.CourseGroupId != courseGroupId)
                return Result<GetGroupMessageDto>.Fail("ReplyToMessageId is invalid", ErrorType.Validation);

            replySender = await userRepository.GetByIdAsync(replyTarget.SenderId);
        }

        string? fileUrl = null;
        string? fileName = null;
        if (file != null)
        {
            try
            {
                fileUrl = await fileService.UploadChatFileAsync(file, $"group-{courseGroupId}");
                fileName = file.FileName;
            }
            catch (ArgumentException ex)
            {
                return Result<GetGroupMessageDto>.Fail(ex.Message, ErrorType.Validation);
            }
        }

        var message = new GroupMessage
        {
            CourseGroupId = courseGroupId,
            SenderId = currentUserId,
            Text = string.IsNullOrWhiteSpace(dto.Text) ? null : dto.Text.Trim(),
            FileUrl = fileUrl,
            FileName = fileName,
            ReplyToMessageId = dto.ReplyToMessageId
        };

        await groupMessageRepository.AddAsync(message);

        var result = new GetGroupMessageDto
        {
            Id = message.Id,
            CourseGroupId = courseGroupId,
            SenderId = currentUserId,
            SenderName = sender.FullName,
            SenderAvatarUrl = sender.AvatarUrl,
            Text = message.Text,
            FileUrl = message.FileUrl,
            FileName = message.FileName,
            SentAt = message.SentAt,
            IsMine = true,
            ReplyToMessageId = replyTarget?.Id,
            ReplyToSenderName = replySender?.FullName,
            ReplyToText = replyTarget?.Text
        };

        await chatNotifier.NotifyGroupMessageAsync(courseGroupId, result);

        return Result<GetGroupMessageDto>.Ok(result);
    }

    public async Task EnsureEnrollmentGroupsAsync(int courseId, int instructorId, int studentUserId)
    {
        var course = await courseRepository.GetByIdAsync(courseId);
        var courseTitle = course?.Title ?? "Course";

        var mainGroup = await courseGroupRepository.GetByCourseAndTypeAsync(courseId, isMentorGroup: false);
        if (mainGroup == null)
        {
            mainGroup = new CourseGroup { CourseId = courseId, Name = $"{courseTitle} — группа", IsMentorGroup = false };
            await courseGroupRepository.AddAsync(mainGroup);
        }

        var mentorGroup = await courseGroupRepository.GetByCourseAndTypeAsync(courseId, isMentorGroup: true);
        if (mentorGroup == null)
        {
            mentorGroup = new CourseGroup { CourseId = courseId, Name = $"{courseTitle} — менторская группа", IsMentorGroup = true };
            await courseGroupRepository.AddAsync(mentorGroup);

            if (!await groupMemberRepository.IsMemberAsync(mentorGroup.Id, instructorId))
                await groupMemberRepository.AddAsync(new GroupMember { CourseGroupId = mentorGroup.Id, UserId = instructorId });

            if (!await courseParticipantRepository.IsParticipantAsync(courseId, instructorId))
                await courseParticipantRepository.AddAsync(new CourseParticipant
                {
                    CourseId = courseId,
                    UserId = instructorId,
                    Role = ParticipantRole.Instructor
                });
        }

        if (!await groupMemberRepository.IsMemberAsync(mainGroup.Id, studentUserId))
            await groupMemberRepository.AddAsync(new GroupMember { CourseGroupId = mainGroup.Id, UserId = studentUserId });

        if (!await groupMemberRepository.IsMemberAsync(mentorGroup.Id, studentUserId))
            await groupMemberRepository.AddAsync(new GroupMember { CourseGroupId = mentorGroup.Id, UserId = studentUserId });

        if (!await courseParticipantRepository.IsParticipantAsync(courseId, studentUserId))
            await courseParticipantRepository.AddAsync(new CourseParticipant
            {
                CourseId = courseId,
                UserId = studentUserId,
                Role = ParticipantRole.Student
            });
    }

    public async Task<Result<List<GetCourseGroupDto>>> GetByCourseAsync(int courseId, int currentUserId, string currentUserRole)
    {
        var course = await courseRepository.GetByIdAsync(courseId);
        if (course == null)
            return Result<List<GetCourseGroupDto>>.Fail("Course not found", ErrorType.NotFound);

        var accessError = CheckCourseManageAccess(course, currentUserId, currentUserRole);
        if (accessError != null)
            return Result<List<GetCourseGroupDto>>.Fail(accessError, ErrorType.Forbidden);

        var groups = await courseGroupRepository.GetByCourseAsync(courseId);
        var result = new List<GetCourseGroupDto>();

        foreach (var g in groups)
        {
            var memberCount = (await groupMemberRepository.GetMembersAsync(g.Id)).Count;
            result.Add(new GetCourseGroupDto
            {
                Id = g.Id,
                Name = g.Name,
                IsMentorGroup = g.IsMentorGroup,
                CourseId = g.CourseId,
                CourseTitle = course.Title,
                MemberCount = memberCount
            });
        }

        return Result<List<GetCourseGroupDto>>.Ok(result);
    }

    public async Task<Result<string>> CreateGroupAsync(CreateCourseGroupDto dto, int currentUserId, string currentUserRole)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return Result<string>.Fail("Name is required", ErrorType.Validation);

        var course = await courseRepository.GetByIdAsync(dto.CourseId);
        if (course == null)
            return Result<string>.Fail("Course not found", ErrorType.NotFound);

        var accessError = CheckCourseManageAccess(course, currentUserId, currentUserRole);
        if (accessError != null)
            return Result<string>.Fail(accessError, ErrorType.Forbidden);

        var group = new CourseGroup { CourseId = dto.CourseId, Name = dto.Name.Trim(), IsMentorGroup = dto.IsMentorGroup };
        await courseGroupRepository.AddAsync(group);

        return Result<string>.Ok("Group created successfully");
    }

    public async Task<Result<List<GetGroupMemberDto>>> GetMembersAsync(int courseGroupId, int currentUserId, string currentUserRole)
    {
        var group = await courseGroupRepository.GetByIdAsync(courseGroupId);
        if (group == null)
            return Result<List<GetGroupMemberDto>>.Fail("Group not found", ErrorType.NotFound);

        var accessError = CheckCourseManageAccess(group.Course, currentUserId, currentUserRole);
        if (accessError != null)
            return Result<List<GetGroupMemberDto>>.Fail(accessError, ErrorType.Forbidden);

        var members = await groupMemberRepository.GetMembersAsync(courseGroupId);
        var dtos = members.Select(m => new GetGroupMemberDto
        {
            UserId = m.UserId,
            FullName = m.User.FullName,
            Email = m.User.Email,
            AvatarUrl = m.User.AvatarUrl,
            Role = m.User.Role
        }).ToList();

        return Result<List<GetGroupMemberDto>>.Ok(dtos);
    }

    public async Task<Result<string>> AddMemberAsync(int courseGroupId, int userId, int currentUserId, string currentUserRole)
    {
        var group = await courseGroupRepository.GetByIdAsync(courseGroupId);
        if (group == null)
            return Result<string>.Fail("Group not found", ErrorType.NotFound);

        var accessError = CheckCourseManageAccess(group.Course, currentUserId, currentUserRole);
        if (accessError != null)
            return Result<string>.Fail(accessError, ErrorType.Forbidden);

        if (!await courseParticipantRepository.IsParticipantAsync(group.CourseId, userId))
            return Result<string>.Fail("User must be a participant of this course first", ErrorType.Validation);

        if (await groupMemberRepository.IsMemberAsync(courseGroupId, userId))
            return Result<string>.Fail("User is already a member of this group", ErrorType.Conflict);

        await groupMemberRepository.AddAsync(new GroupMember { CourseGroupId = courseGroupId, UserId = userId });
        return Result<string>.Ok("Member added successfully");
    }

    public async Task<Result<string>> RemoveMemberAsync(int courseGroupId, int userId, int currentUserId, string currentUserRole)
    {
        var group = await courseGroupRepository.GetByIdAsync(courseGroupId);
        if (group == null)
            return Result<string>.Fail("Group not found", ErrorType.NotFound);

        var accessError = CheckCourseManageAccess(group.Course, currentUserId, currentUserRole);
        if (accessError != null)
            return Result<string>.Fail(accessError, ErrorType.Forbidden);

        await groupMemberRepository.RemoveAsync(courseGroupId, userId);
        return Result<string>.Ok("Member removed successfully");
    }

    private static string? CheckCourseManageAccess(Course course, int currentUserId, string currentUserRole)
    {
        if (currentUserRole == Roles.Admin) return null;
        if (currentUserRole == Roles.Instructor && course.InstructorId == currentUserId) return null;
        return "You do not have access to manage this course's groups";
    }

    private static GetGroupMessageDto MapToDto(GroupMessage m, int currentUserId) => new()
    {
        Id = m.Id,
        CourseGroupId = m.CourseGroupId,
        SenderId = m.SenderId,
        SenderName = m.Sender.FullName,
        SenderAvatarUrl = m.Sender.AvatarUrl,
        Text = m.Text,
        FileUrl = m.FileUrl,
        FileName = m.FileName,
        SentAt = m.SentAt,
        IsMine = m.SenderId == currentUserId,
        ReplyToMessageId = m.ReplyToMessageId,
        ReplyToSenderName = m.ReplyToMessage?.Sender?.FullName,
        ReplyToText = m.ReplyToMessage?.Text
    };
}
