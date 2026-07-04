using System.Net.Http.Headers;
using Application.Common;
using Application.DTOs.LessonMaterialDto;
using Application.Results;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorApp.Services.Api;

public class LessonMaterialApiClient(HttpClient http) : ApiClientBase(http)
{
    private const long MaxMaterialSize = 200 * 1024 * 1024;

    public Task<Result<List<GetLessonMaterialDto>>> GetByLessonAsync(int lessonId) =>
        GetResultAsync<List<GetLessonMaterialDto>>($"api/lessons/{lessonId}/materials");

    public async Task<Result<string>> UploadAsync(int lessonId, IBrowserFile file)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            var stream = file.OpenReadStream(maxAllowedSize: MaxMaterialSize);
            var streamContent = new StreamContent(stream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(
                string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);
            content.Add(streamContent, "file", file.Name);

            return await PostMultipartAsync($"api/lessons/{lessonId}/materials", content);
        }
        catch (Exception ex)
        {
            return Result<string>.Fail(ex.Message, ErrorType.Unknown);
        }
    }

    public Task<Result<string>> DeleteAsync(int lessonId, int materialId) =>
        DeleteAsync($"api/lessons/{lessonId}/materials/{materialId}");
}
