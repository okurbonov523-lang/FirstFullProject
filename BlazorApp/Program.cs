using BlazorApp.Components;
using BlazorApp.Services.Api;
using BlazorApp.Services.Auth;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

var apiBaseUrl = builder.Configuration["Api:BaseUrl"]
                 ?? throw new InvalidOperationException("Api:BaseUrl is not configured.");

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();

// This app authenticates its own users with a cookie (LoginPath -> /login). The JWT issued by
// WebApi is stored as claims inside that (encrypted, server-side) cookie and used purely to call
// the separate WebApi - the browser never sees it directly. A cookie scheme is required here
// (rather than pure client-managed JWT) because [Authorize] on a routable Razor component is also
// ASP.NET Core endpoint metadata: the very first HTTP request for a protected page is authorized
// by the standard AuthenticationMiddleware/AuthorizationMiddleware pipeline before any Blazor
// circuit exists, so there has to be a real IAuthenticationService registered.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/account/access-denied";
        options.Cookie.Name = "CourseAcademy.Auth";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<BlazorApp.Services.PageTitleService>();
builder.Services.AddScoped<TokenProvider>();
builder.Services.AddScoped<AuthorizedHttpMessageHandler>();

// Plain client (no auth handler) - used for login/logout and for token-refresh retries to avoid
// recursive 401 handling. Safe to manage via IHttpClientFactory since it has no scoped dependencies.
builder.Services.AddHttpClient("ApiRaw", client => client.BaseAddress = new Uri(apiBaseUrl));

// The authorized client is built manually (not via IHttpClientFactory.AddHttpMessageHandler) so
// that AuthorizedHttpMessageHandler is resolved from the SAME DI scope as the rest of the circuit.
// IHttpClientFactory pools/constructs its message handlers in its own internal scope, which is not
// guaranteed to match the current circuit - a scoped dependency like AuthenticationStateProvider
// injected into a factory-managed handler silently ends up pointing at the wrong (or an
// already-disposed) scope, and every request made through it fails.
builder.Services.AddScoped(sp =>
{
    var handler = sp.GetRequiredService<AuthorizedHttpMessageHandler>();
    handler.InnerHandler = new HttpClientHandler();
    return new HttpClient(handler) { BaseAddress = new Uri(apiBaseUrl) };
});

builder.Services.AddScoped<AuthApiClient>();
builder.Services.AddScoped<DashboardApiClient>();
builder.Services.AddScoped<CourseApiClient>();
builder.Services.AddScoped<CategoryApiClient>();
builder.Services.AddScoped<UserApiClient>();
builder.Services.AddScoped<StudentApiClient>();
builder.Services.AddScoped<PaymentApiClient>();
builder.Services.AddScoped<ReviewApiClient>();
builder.Services.AddScoped<NotificationApiClient>();
builder.Services.AddScoped<MeApiClient>();
builder.Services.AddScoped<LessonApiClient>();
builder.Services.AddScoped<LessonMaterialApiClient>();
builder.Services.AddScoped<EnrollmentApiClient>();
builder.Services.AddScoped<ChatApiClient>();
builder.Services.AddScoped<MentorMessageApiClient>();
builder.Services.AddScoped<StudentStatisticApiClient>();
builder.Services.AddScoped<CourseParticipantApiClient>();
builder.Services.AddScoped<BlazorApp.Services.Chat.ChatHubService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapAuthEndpoints();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
