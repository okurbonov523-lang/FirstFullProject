using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.Common;
using Application.DTOs.MentorMessageDto;
using Application.Results;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorApp.Services.Api;

public class MentorMessageApiClient(HttpClient http) : ApiClientBase(http)
{
    public async Task<List<GetMentorConversationDto>> GetConversationsAsync()
        => await GetRawAsync<List<GetMentorConversationDto>>("api/mentor-messages/conversations") ?? [];

    public async Task<List<ChatPartnerDto>> GetPartnersAsync()
        => await GetRawAsync<List<ChatPartnerDto>>("api/mentor-messages/partners") ?? [];

    public Task<Result<List<GetMentorMessageDto>>> GetThreadAsync(int otherUserId, int page = 1, int pageSize = 50)
        => GetResultAsync<List<GetMentorMessageDto>>($"api/mentor-messages/{otherUserId}?page={page}&pageSize={pageSize}");

    public Task<Result<string>> MarkReadAsync(int otherUserId) => PutAsync<object?>($"api/mentor-messages/{otherUserId}/read", null);

    public async Task<Result<GetMentorMessageDto>> SendAsync(int receiverUserId, string? text, IBrowserFile? file)
    {
        try
        {
            using var content = new MultipartFormDataContent
            {
                { new StringContent(receiverUserId.ToString()), "ReceiverUserId" }
            };

            if (!string.IsNullOrWhiteSpace(text))
                content.Add(new StringContent(text), "Text");

            Stream? stream = null;
            if (file != null)
            {
                stream = file.OpenReadStream(maxAllowedSize: 50 * 1024 * 1024);
                var streamContent = new StreamContent(stream);
                streamContent.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);
                content.Add(streamContent, "file", file.Name);
            }

            var response = await Http.PostAsync("api/mentor-messages", content);
            if (stream != null)
                await stream.DisposeAsync();

            return await ReadResultAsync(response);
        }
        catch (Exception ex)
        {
            return Result<GetMentorMessageDto>.Fail(ex.Message, ErrorType.Unknown);
        }
    }

    private static async Task<Result<GetMentorMessageDto>> ReadResultAsync(HttpResponseMessage response)
    {
        try
        {
            var body = await response.Content.ReadFromJsonAsync<ResultDto>();
            if (body != null)
                return body.IsSuccess
                    ? Result<GetMentorMessageDto>.Ok(body.Data)
                    : Result<GetMentorMessageDto>.Fail(body.Error ?? "Request failed", ErrorType.Unknown);
        }
        catch
        {
            // fall through
        }

        return Result<GetMentorMessageDto>.Fail($"Request failed with status {(int)response.StatusCode}", ErrorType.Unknown);
    }

    private class ResultDto
    {
        public bool IsSuccess { get; set; }
        public GetMentorMessageDto? Data { get; set; }
        public string? Error { get; set; }
    }
}
