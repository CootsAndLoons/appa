using System.ClientModel;
using OpenAI;
using OpenAI.Chat;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

var client = new OpenAIClient(new ApiKeyCredential("ollama"), new OpenAIClientOptions
{
    Endpoint = new Uri("http://localhost:11434/v1")
});

ChatClient chatClient = client.GetChatClient(model: "llama3.2");

app.MapPost("/", (ChatRequest request) =>
{
    var response = chatClient.CompleteChat(request.Message);
    return Results.Ok(new { reply = response.Value.Content[0].Text });
});

app.Run();

record ChatRequest(string Message);