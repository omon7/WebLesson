using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ListingsApi.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace ListingsApi.Tests;

public class ListingsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<string> RegisterAsync(string email)
    {
        var res = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "secret123"));
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<AuthResponse>())!.Token;
    }

    [Fact]
    public async Task Список_отдаёт_200_и_страницу()
    {
        var page = await _client.GetFromJsonAsync<PagedResponse<ListingResponse>>("/api/listings?pageSize=2");

        Assert.NotNull(page);
        Assert.True(page.Items.Count <= 2);
        Assert.Equal(2, page.PageSize);
    }

    [Fact]
    public async Task Создание_без_токена_даёт_401()
    {
        var res = await _client.PostAsJsonAsync("/api/listings", new CreateListingRequest("Квартира у парка", 100, 2, 1, null));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Пустой_title_даёт_400_с_errors_title()
    {
        var token = await RegisterAsync("v@test.uz");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var res = await _client.PostAsJsonAsync("/api/listings", new CreateListingRequest("", 100, 2, 1, null));

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var problem = await res.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("title", problem!.Errors.Keys);
    }

    [Fact]
    public async Task С_токеном_создаётся_201_и_автор_я()
    {
        var token = await RegisterAsync("c@test.uz");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var res = await _client.PostAsJsonAsync("/api/listings", new CreateListingRequest("Новая квартира", 100, 2, 1, null));

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var created = await res.Content.ReadFromJsonAsync<ListingResponse>();
        Assert.NotNull(created!.OwnerId);
    }

    [Fact]
    public async Task Несуществующее_объявление_404()
    {
        var res = await _client.GetAsync("/api/listings/999999");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Изменение_чужого_объявления_даёт_403()
    {
        var ownerToken = await RegisterAsync("owner@test.uz");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);

        var createRes = await _client.PostAsJsonAsync(
            "/api/listings",
            new CreateListingRequest("Объявление владельца", 500, 2, 1, null));
        createRes.EnsureSuccessStatusCode();
        var created = await createRes.Content.ReadFromJsonAsync<ListingResponse>();

        var strangerToken = await RegisterAsync("stranger@test.uz");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", strangerToken);

        var putRes = await _client.PutAsJsonAsync(
            $"/api/listings/{created!.Id}",
            new UpdateListingRequest("Взломанный заголовок", 1, 1, 1, null));

        Assert.Equal(HttpStatusCode.Forbidden, putRes.StatusCode);
    }

    [Fact]
    public async Task Удаление_своего_объявления_даёт_204_а_потом_404()
    {
        var token = await RegisterAsync("deleter@test.uz");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createRes = await _client.PostAsJsonAsync(
            "/api/listings",
            new CreateListingRequest("На удаление", 300, 1, 1, null));
        createRes.EnsureSuccessStatusCode();
        var created = await createRes.Content.ReadFromJsonAsync<ListingResponse>();

        var delRes = await _client.DeleteAsync($"/api/listings/{created!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);

        var getRes = await _client.GetAsync($"/api/listings/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getRes.StatusCode);
    }
}
