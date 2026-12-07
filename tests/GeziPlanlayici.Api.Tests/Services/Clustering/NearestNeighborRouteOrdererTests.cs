using GeziPlanlayici.Api.Dtos;
using GeziPlanlayici.Api.Services.Clustering;
using GeziPlanlayici.Api.Tests.TestData;

namespace GeziPlanlayici.Api.Tests.Services.Clustering;

public class NearestNeighborRouteOrdererTests
{
    private readonly NearestNeighborRouteOrderer _orderer = new();

    [Fact]
    public void Order_VisitsPointsAlongALineWithoutZigzag()
    {
        List<AttractionDto> items =
        [
            Places.Attraction("p0", 41.0, 29.00),
            Places.Attraction("p3", 41.0, 29.03),
            Places.Attraction("p1", 41.0, 29.01),
            Places.Attraction("p2", 41.0, 29.02),
        ];

        var ordered = _orderer.Order(items).Select(a => a.Id).ToList();

        Assert.Equal(["p0", "p1", "p2", "p3"], ordered);
    }

    [Fact]
    public void Order_KeepsAllItems()
    {
        List<AttractionDto> items =
        [
            Places.Attraction("a", 41.00, 29.00),
            Places.Attraction("b", 41.05, 29.10),
            Places.Attraction("c", 40.95, 29.03),
            Places.Attraction("d", 41.02, 28.97),
            Places.Attraction("e", 41.08, 29.01),
        ];

        var ordered = _orderer.Order(items);

        Assert.Equal(items.OrderBy(i => i.Id), ordered.OrderBy(i => i.Id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Order_WithTwoOrFewerItems_ReturnsInputUnchanged(int count)
    {
        var items = Enumerable.Range(0, count)
            .Select(i => Places.Attraction($"p{i}", 41.0, 29.0 + i))
            .ToList();

        Assert.Equal(items, _orderer.Order(items));
    }
}
