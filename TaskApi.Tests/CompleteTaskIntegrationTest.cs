using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TaskApi;

namespace TaskApi.Tests;

public class CompleteTaskIntegrationTest : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public CompleteTaskIntegrationTest(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateAndCompleteTask_ShouldPublishMessage()
    {
        var mockPublisher = new Mock<IMessagePublisher>();

        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton(mockPublisher.Object);
            });
        }).CreateClient();

        var createReq = new { Title = "Buy milk", Priority = Priority.High };
        var createRes = await client.PostAsJsonAsync("/tasks", createReq);
        createRes.EnsureSuccessStatusCode();

        var task = await createRes.Content.ReadFromJsonAsync<TaskItem>();
        Assert.NotNull(task);

        var completeRes = await client.PutAsync($"/tasks/{task.Id}/complete", null);
        completeRes.EnsureSuccessStatusCode();

        mockPublisher.Verify(p => p.PublishTaskCompleted(
            task.Id,
            task.Title,
            It.IsAny<DateTimeOffset>(),
            task.Priority), Times.Once);
    }
}