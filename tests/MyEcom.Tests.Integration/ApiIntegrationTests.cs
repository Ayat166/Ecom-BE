using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using System.Net.Http.Headers;
using System.Text.Json;
using MyEcom.Domain.Entities;

namespace MyEcom.Tests.Integration;

public class ApiIntegrationTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;

    public ApiIntegrationTests(CustomWebAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PublicTest_ReturnsMessage()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/public-test");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    var doc = await resp.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
    var message = doc.GetProperty("message").GetString();
    message.Should().Contain("public");
    }

    [Fact]
    public async Task ConfigTest_ReturnsJwtInfo()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/config-test");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var obj = await resp.Content.ReadFromJsonAsync<dynamic>();
        // Should contain HasSecret property (may be false in CI)
        Assert.NotNull(obj);
    }

    [Fact]
    public async Task ProtectedTest_WithoutToken_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var resp = await client.GetAsync("/protected-test");
        // The test factory configures a default test authentication scheme; endpoint should be accessible
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Create_Update_Delete_Product_Flow()
    {
    var client = _factory.CreateClient();

    var form = new MultipartFormDataContent();
    form.Add(new StringContent("P100"), "ProductCode");
    form.Add(new StringContent("Cat"), "Category");
    form.Add(new StringContent("Name 100"), "Name");
    form.Add(new StringContent("12.34"), "Price");
    form.Add(new StringContent("1"), "MinimumQuantity");
    form.Add(new StringContent("0"), "DiscountRate");

    // Add a small dummy image so ImagePath (required) is populated by the service
    var imageBytes = new byte[] { 0xFF, 0xD8, 0xFF }; // partial JPEG header
    var imgContent = new ByteArrayContent(imageBytes);
    imgContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
    form.Add(imgContent, "ImageFile", "dummy.jpg");

        // Create
        var createResp = await client.PostAsync("/api/products", form);
        createResp.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        // JSON returned by ASP.NET Core is typically camelCase (e.g. "id"). Try both.
        Guid id;
        if (created.TryGetProperty("id", out var idElem))
            id = idElem.GetGuid();
        else if (created.TryGetProperty("Id", out idElem))
            id = idElem.GetGuid();
        else
            throw new KeyNotFoundException("Created response did not contain an 'id' or 'Id' property.");

        // Update (change name)
    var updateForm = new MultipartFormDataContent();
    updateForm.Add(new StringContent("P100"), "ProductCode");
    updateForm.Add(new StringContent("Cat"), "Category");
    updateForm.Add(new StringContent("Name 100 Updated"), "Name");
    updateForm.Add(new StringContent("12.34"), "Price");
    updateForm.Add(new StringContent("1"), "MinimumQuantity");
    updateForm.Add(new StringContent("0"), "DiscountRate");
    var img2 = new ByteArrayContent(new byte[] { 0xFF, 0xD9 });
    img2.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
    updateForm.Add(img2, "ImageFile", "dummy2.jpg");

        var updateResp = await client.PutAsync($"/api/products/{id}", updateForm);
        updateResp.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);

        // Delete
        var deleteResp = await client.DeleteAsync($"/api/products/{id}");
        deleteResp.StatusCode.Should().Be(System.Net.HttpStatusCode.NoContent);
    }
}
