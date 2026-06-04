using APPA.DAL;
using APPA.Domain;
using APPA.BLL;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var dataSourceBuilder = new NpgsqlDataSourceBuilder(
    builder.Configuration.GetConnectionString("DefaultConnection"));
dataSourceBuilder.UseVector();
var dataSource = dataSourceBuilder.Build();
builder.Services.AddSingleton(dataSource);

builder.Services.AddDbContext<AppaContext>(options =>
    options.UseNpgsql(dataSource, o => o.UseVector()));

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;

    // Password settings
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 2;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;

    // User settings
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<AppaContext>();

builder.Services.AddHttpClient("api", client =>
{
    client.BaseAddress = new Uri("http://localhost:5092");
});

builder.Services.AddHttpClient("BamlAPI", client =>
{
    client.BaseAddress = new Uri("http://localhost:8000/");
});

builder.Services.AddScoped<TaskEventRepository>();
builder.Services.AddScoped<ChatSessionRepository>();
builder.Services.AddScoped<EmbeddingEngine>();
builder.Services.AddScoped<RankingService>();
builder.Services.AddScoped<QuestionFlowService>(provider =>
{
    var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
    var httpClient = httpClientFactory.CreateClient("BamlAPI");
    return new QuestionFlowService(httpClient);
});
builder.Services.AddScoped<TaskEventService>(provider =>
{
    var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
    var repository = provider.GetRequiredService<TaskEventRepository>();
    var chatSessionRepository = provider.GetRequiredService<ChatSessionRepository>();
    var embedding = provider.GetRequiredService<EmbeddingEngine>();
    var rankingService = provider.GetRequiredService<RankingService>();
    var httpClient = httpClientFactory.CreateClient("BamlAPI");
    return new TaskEventService(repository, chatSessionRepository, httpClient, embedding, rankingService);
});

// Add services to the container.
builder.Services.AddRazorPages();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.MapStaticAssets();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", context =>
{
    context.Response.Redirect("/Identity/Account/Login");
    return Task.CompletedTask;
});

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
