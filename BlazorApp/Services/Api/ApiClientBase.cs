using System.Net.Http.Json;
using Application.Common;
using Application.Results;

namespace BlazorApp.Services.Api;

public abstract class ApiClientBase(HttpClient http)
{
    protected readonly HttpClient Http = http;

    protected async Task<Result<T>> GetResultAsync<T>(string url)
    {
        try
        {
            var response = await Http.GetAsync(url);
            return await ReadResultAsync<T>(response);
        }
        catch (Exception ex)
        {
            return Result<T>.Fail(ex.Message, ErrorType.Unknown);
        }
    }

    /// <summary>For endpoints that return the DTO directly (no Result&lt;T&gt; envelope), e.g. DashboardController.</summary>
    protected async Task<T?> GetRawAsync<T>(string url)
    {
        try
        {
            var response = await Http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return default;

            return await response.Content.ReadFromJsonAsync<T>();
        }
        catch
        {
            return default;
        }
    }

    protected async Task<PagedResult<T>> GetPagedAsync<T>(string url)
    {
        try
        {
            var response = await Http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return PagedResult<T>.Ok([], 0, 1, 10);

            var data = await response.Content.ReadFromJsonAsync<PagedResultDto<T>>();
            return PagedResult<T>.Ok(data?.Items ?? [], data?.TotalCount ?? 0, data?.Page ?? 1, data?.PageSize ?? 10);
        }
        catch
        {
            return PagedResult<T>.Ok([], 0, 1, 10);
        }
    }

    protected async Task<Result<TResponse>> PostAsync<TRequest, TResponse>(string url, TRequest body)
    {
        try
        {
            var response = await Http.PostAsJsonAsync(url, body);
            return await ReadResultAsync<TResponse>(response);
        }
        catch (Exception ex)
        {
            return Result<TResponse>.Fail(ex.Message, ErrorType.Unknown);
        }
    }

    protected async Task<Result<string>> PostAsync<TRequest>(string url, TRequest body)
        => await PostAsync<TRequest, string>(url, body);

    protected async Task<Result<string>> PostAsync(string url)
    {
        try
        {
            var response = await Http.PostAsync(url, null);
            return await ReadResultAsync<string>(response);
        }
        catch (Exception ex)
        {
            return Result<string>.Fail(ex.Message, ErrorType.Unknown);
        }
    }

    protected async Task<Result<string>> PutAsync<TRequest>(string url, TRequest body)
    {
        try
        {
            var response = await Http.PutAsJsonAsync(url, body);
            return await ReadResultAsync<string>(response);
        }
        catch (Exception ex)
        {
            return Result<string>.Fail(ex.Message, ErrorType.Unknown);
        }
    }

    protected async Task<Result<string>> PatchAsync<TRequest>(string url, TRequest body)
    {
        try
        {
            var response = await Http.PatchAsJsonAsync(url, body);
            return await ReadResultAsync<string>(response);
        }
        catch (Exception ex)
        {
            return Result<string>.Fail(ex.Message, ErrorType.Unknown);
        }
    }

    protected async Task<Result<string>> PostMultipartAsync(string url, MultipartFormDataContent content)
    {
        try
        {
            var response = await Http.PostAsync(url, content);
            return await ReadResultAsync<string>(response);
        }
        catch (Exception ex)
        {
            return Result<string>.Fail(ex.Message, ErrorType.Unknown);
        }
    }

    protected async Task<Result<string>> DeleteAsync(string url)
    {
        try
        {
            var response = await Http.DeleteAsync(url);
            return await ReadResultAsync<string>(response);
        }
        catch (Exception ex)
        {
            return Result<string>.Fail(ex.Message, ErrorType.Unknown);
        }
    }

    private static async Task<Result<T>> ReadResultAsync<T>(HttpResponseMessage response)
    {
        try
        {
            var body = await response.Content.ReadFromJsonAsync<ResultDto<T>>();
            if (body != null)
                return body.IsSuccess
                    ? Result<T>.Ok(body.Data)
                    : Result<T>.Fail(body.Error ?? "Request failed", ErrorType.Unknown);
        }
        catch
        {
            // response wasn't a Result<T> envelope (e.g. plain text error) - fall through
        }

        return response.IsSuccessStatusCode
            ? Result<T>.Ok(default)
            : Result<T>.Fail($"Request failed with status {(int)response.StatusCode}", ErrorType.Unknown);
    }

    // Mirrors the API's JSON shape without relying on Result<T>'s private constructor.
    private class ResultDto<T>
    {
        public bool IsSuccess { get; set; }
        public T? Data { get; set; }
        public string? Error { get; set; }
    }

    private class PagedResultDto<T>
    {
        public List<T> Items { get; set; } = [];
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }
}
