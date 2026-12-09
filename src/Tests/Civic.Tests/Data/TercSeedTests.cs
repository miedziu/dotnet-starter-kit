using FSH.Modules.Civic.Data;

namespace Civic.Tests.Data;

public sealed class TercSeedTests
{
    [Fact]
    public void ParseTerc_Reads_The_Seven_Column_Export()
    {
        string[] lines =
        [
            "WOJ;POW;GMI;RODZ;NAZWA;NAZWA_DOD;STAN_NA",
            "02;;;;Dolnośląskie;województwo;2026-01-01",
            "02;01;;;bolesławiecki;powiat;2026-01-01",
            "02;01;01;1;Bolesławiec;gmina miejska;2026-01-01",
        ];

        TercSeed.Snapshot snapshot = TercSeed.ParseTerc(lines);

        snapshot.Voivodeships.ShouldBe([(2, "Dolnośląskie")]);
        snapshot.Districts.ShouldBe([(201, 2, "bolesławiecki")]);
        snapshot.Communes.ShouldBe([(201011, 201, "Bolesławiec", 1)]);
        snapshot.Raw.Count.ShouldBe(3);
        snapshot.Raw[0].Nazwa.ShouldBe("Dolnośląskie");
        snapshot.Raw[2].Nazwa.ShouldBe("Bolesławiec");
    }

    [Fact]
    public void ParseTerc_Skips_Malformed_And_Header_Rows()
    {
        string[] lines =
        [
            "",
            "WOJ;POW;GMI;RODZ;NAZWA",
            "not-a-number;01;;;X",
            "02",
        ];

        TercSeed.Snapshot snapshot = TercSeed.ParseTerc(lines);

        snapshot.Voivodeships.ShouldBeEmpty();
        snapshot.Districts.ShouldBeEmpty();
        snapshot.Communes.ShouldBeEmpty();
        snapshot.Raw.ShouldBeEmpty();
    }

    [Fact]
    public void ParseTerc_Computes_The_Normalised_Keys()
    {
        string[] lines =
        [
            "14;01;;;warszawski;powiat;2026-01-01",
            "14;01;01;3;Piaseczno;gmina miejsko-wiejska;2026-01-01",
            "30;01;;;m. Poznań;powiat;2026-01-01",
        ];

        TercSeed.Snapshot snapshot = TercSeed.ParseTerc(lines);

        snapshot.Districts.ShouldContain((1401, 14, "warszawski"));
        snapshot.Communes.ShouldContain((1401013, 1401, "Piaseczno", 3));
        snapshot.Districts.ShouldContain((3001, 30, "m. Poznań"));
    }

    [Fact]
    public void ParseMapping_Skips_The_Header_And_Invalid_Rows()
    {
        string[] lines =
        [
            "powiatCode;electoralDistrictNumber",
            "201;1",
            "202;2",
            "oops;3",
            "203",
        ];

        IReadOnlyDictionary<int, int> map = TercSeed.ParseMapping(lines);

        map.Count.ShouldBe(2);
        map[201].ShouldBe(1);
        map[202].ShouldBe(2);
    }
}
