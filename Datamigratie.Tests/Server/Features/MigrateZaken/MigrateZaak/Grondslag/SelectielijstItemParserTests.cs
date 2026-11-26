using Datamigratie.Server.Features.MigrateZaken.MigrateZaak.Grondslag;

namespace Datamigratie.Tests.Server.Features.MigrateZaken.MigrateZaak.Grondslag;

public class SelectielijstItemParserTests
{
    [Theory]
    [InlineData("6.1 2017 Ingewilligd", "6.1", 2017, 6)]
    [InlineData("1.1.1 2020 Verleend", "1.1.1", 2020, 1)]
    [InlineData("21.2 2020", "21.2", 2020, 21)]
    [InlineData("  6.1   2017  ", "6.1", 2017, 6)]
    [InlineData("2017 6.1 Ingewilligd", "6.1", 2017, 6)]
    [InlineData("Ingewilligd (6.1, 2017)", "6.1", 2017, 6)]
    public void Parse_ReadsNummerAndJaar(string naam, string expectedNummer, int expectedJaar, int expectedDomein)
    {
        var item = SelectielijstItemParser.Parse(naam);

        Assert.Equal(expectedNummer, item.Nummer);
        Assert.Equal(expectedJaar, item.Jaar);
        Assert.Equal(expectedDomein, item.Domein);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_Throws_WhenItemIsEmpty(string? naam)
    {
        var exception = Assert.Throws<GrondslagException>(() => SelectielijstItemParser.Parse(naam));

        Assert.Equal("De zaak heeft geen selectielijstitem.", exception.Message);
    }

    [Fact]
    public void Parse_Throws_WhenItemHasNoNummer()
    {
        var exception = Assert.Throws<GrondslagException>(() => SelectielijstItemParser.Parse("Ingewilligd 2017"));

        Assert.Contains("'Ingewilligd 2017'", exception.Message);
        Assert.Contains("geen selectielijstnummer", exception.Message);
    }

    [Fact]
    public void Parse_Throws_WhenDomeinHasNoSubdomein()
    {
        var exception = Assert.Throws<GrondslagException>(() => SelectielijstItemParser.Parse("6 2017 Ingewilligd"));

        Assert.Contains("'6 2017 Ingewilligd'", exception.Message);
        Assert.Contains("alleen domein 6", exception.Message);
    }

    [Fact]
    public void Parse_Throws_WhenItemHasNoJaar()
    {
        var exception = Assert.Throws<GrondslagException>(() => SelectielijstItemParser.Parse("6.1 Ingewilligd"));

        Assert.Contains("'6.1 Ingewilligd'", exception.Message);
        Assert.Contains("geen jaar", exception.Message);
    }
}
