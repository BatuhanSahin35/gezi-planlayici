using GeziPlanlayici.Api.ExternalClients;

namespace GeziPlanlayici.Api.Tests.ExternalClients;

public class CityKeyNormalizerTests
{
    [Theory]
    [InlineData("İstanbul")]
    [InlineData("istanbul")]
    [InlineData("ISTANBUL")]
    [InlineData("ıstanbul")]
    [InlineData("  İstanbul  ")]
    public void Normalize_FoldsTurkishIVariantsAndWhitespace(string city)
    {
        Assert.Equal("istanbul", CityKeyNormalizer.Normalize(city));
    }

    [Fact]
    public void Normalize_LowercasesNonTurkishCities()
    {
        Assert.Equal("barselona", CityKeyNormalizer.Normalize("Barselona"));
    }
}
