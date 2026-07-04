using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.Common;
using Application.DTOs.MeDto;
using Application.Results;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorApp.Services.Api;

public class MeApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<Result<GetMeDto>> GetMeAsync() => GetResultAsync<GetMeDto>("api/me");

    public Task<Result<string>> UpdateMeAsync(UpdateMeDto dto) => PutAsync("api/me", dto);

    public async Task<string?> UploadAvatarAsync(IBrowserFile file)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            var stream = file.OpenReadStream(maxAllowedSize: 5 * 1024 * 1024);
            var streamContent = new StreamContent(stream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
            content.Add(streamContent, "file", file.Name);

            var response = await Http.PostAsync("api/me/avatar", content);
            if (!response.IsSuccessStatusCode)
                return null;

            var body = await response.Content.ReadFromJsonAsync<AvatarResponse>();
            return body?.AvatarUrl;
        }
        catch
        {
            return null;
        }
    }

    private class AvatarResponse
    {
        public string? AvatarUrl { get; set; }
    }
}
