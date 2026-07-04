using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.Common;
using Application.DTOs.ChatDto;
using Application.Results;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorApp.Services.Api;

public class ChatApiClient(HttpClient http) : ApiClientBase(http)
{
    public async Task<List<GetCourseGroupDto>> GetMyGroupsAsync()
        => await GetRawAsync<List<GetCourseGroupDto>>("api/course-groups/my") ?? [];

    public Task<Result<List<GetGroupMessageDto>>> GetMessagesAsync(int courseGroupId, int page = 1, int pageSize = 50)
        => GetResultAsync<List<GetGroupMessageDto>>($"api/course-groups/{courseGroupId}/messages?page={page}&pageSize={pageSize}");

    public Task<Result<List<GetCourseGroupDto>>> GetByCourseAsync(int courseId)
        => GetResultAsync<List<GetCourseGroupDto>>($"api/course-groups/by-course/{courseId}");

    public Task<Result<string>> CreateGroupAsync(CreateCourseGroupDto dto) => PostAsync("api/course-groups", dto);

    public Task<Result<List<GetGroupMemberDto>>> GetMembersAsync(int courseGroupId)
        => GetResultAsync<List<GetGroupMemberDto>>($"api/course-groups/{courseGroupId}/members");

    public Task<Result<string>> AddMemberAsync(int courseGroupId, int userId)
        => PostAsync($"api/course-groups/{courseGroupId}/members/{userId}");

    public Task<Result<string>> RemoveMemberAsync(int courseGroupId, int userId)
        => DeleteAsync($"api/course-groups/{courseGroupId}/members/{userId}");

    public async Task<Result<GetGroupMessageDto>> SendMessageAsync(int courseGroupId, string? text, int? replyToMessageId, IBrowserFile? file)
    {
        try
        {
            using var content = new MultipartFormDataContent();

            if (!string.IsNullOrWhiteSpace(text))
                content.Add(new StringContent(text), "Text");

            if (replyToMessageId.HasValue)
                content.Add(new StringContent(replyToMessageId.Value.ToString()), "ReplyToMessageId");

            Stream? stream = null;
            if (file != null)
            {
                stream = file.OpenReadStream(maxAllowedSize: 50 * 1024 * 1024);
                var streamContent = new StreamContent(stream);
                streamContent.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);
                content.Add(streamContent, "file", file.Name);
            }

            var response = await Http.PostAsync($"api/course-groups/{courseGroupId}/messages", content);
            if (stream != null)
                await stream.DisposeAsync();

            return await ReadResultAsync(response);
        }
        catch (Exception ex)
        {
            return Result<GetGroupMessageDto>.Fail(ex.Message, ErrorType.Unknown);
        }
    }

    private static async Task<Result<GetGroupMessageDto>> ReadResultAsync(HttpResponseMessage response)
    {
        try
        {
            var body = await response.Content.ReadFromJsonAsync<ResultDto>();
            if (body != null)
                return body.IsSuccess
                    ? Result<GetGroupMessageDto>.Ok(body.Data)
                    : Result<GetGroupMessageDto>.Fail(body.Error ?? "Request failed", ErrorType.Unknown);
        }
        catch
        {
            // fall through
        }

        return Result<GetGroupMessageDto>.Fail($"Request failed with status {(int)response.StatusCode}", ErrorType.Unknown);
    }

    private class ResultDto
    {
        public bool IsSuccess { get; set; }
        public GetGroupMessageDto? Data { get; set; }
        public string? Error { get; set; }
    }
}
