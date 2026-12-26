using System.Net;
using Microsoft.Extensions.DependencyInjection;
using POS.Core.Contracts;
using Xunit;
namespace POS.IntegrationTests;
public sealed class MenuImageMigrationTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;
    public MenuImageMigrationTests(TestWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Menu_image_paths_match_renamed_shared_photos_and_files_exist()
    {
        var items = await _factory.Services.GetRequiredService<IMenuItemRepository>().GetAllAsync();
        var byName = items.ToDictionary(i => i.Name, i => i.ImagePath);
        Assert.Equal("/images/menu/ca-phe-den.jpg", byName["Cà phê đen nóng"]);
        Assert.Equal("/images/menu/ca-phe-den-da.jpg", byName["Cà phê đen đá"]);
        Assert.Equal("/images/menu/ca-phe-sua.jpg", byName["Cà phê sữa nóng"]);
        Assert.Equal("/images/menu/ca-phe-sua-da.jpg", byName["Cà phê sữa đá"]);
        Assert.Equal("/images/menu/ca-phe-kem-muoi.jpg", byName["Cà phê kem muối"]);
        Assert.Equal("/images/menu/nuoc-dua.jpg", byName["Nước dừa"]);

        using var client = _factory.CreateClient();
        foreach (var path in new[]
        {
            "/images/menu/ca-phe-den.jpg", "/images/menu/ca-phe-den-da.jpg",
            "/images/menu/ca-phe-sua.jpg", "/images/menu/ca-phe-sua-da.jpg",
            "/images/menu/ca-phe-kem-muoi.jpg", "/images/menu/nuoc-dua.jpg"
        })
        {
            var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("image/jpeg", response.Content.Headers.ContentType?.MediaType);
        }
    }
}
