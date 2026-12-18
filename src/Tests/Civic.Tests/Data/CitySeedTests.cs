using FSH.Modules.Civic.Data;

namespace Civic.Tests.Data;

public sealed class CitySeedTests
{
    private const string Header = "WOJ;POW;GMI;RODZ_GMI;RM;MZ;NAZWA;SYM;SYMPOD;STAN_NA";

    [Fact]
    public void Parse_Keeps_Supported_Kinds_And_Computes_Commune_Code()
    {
        string[] lines =
        [
            Header,
            "02;24;04;2;01;1;Jemna;0855434;0855434;2026-01-01",
            "02;24;05;4;96;1;Ząbkowice Śląskie;0984692;0984692;2026-01-01",
            "14;65;01;8;95;1;Mokotów;0915106;0915106;2026-01-01",
            "30;64;01;9;98;1;Poznań-Grunwald;0971059;0971059;2026-01-01",
        ];

        IReadOnlyList<CitySeed.Row> rows = CitySeed.Parse(lines);

        rows.Count.ShouldBe(4);
        rows.ShouldContain(new CitySeed.Row(855434, 224042, "Jemna", 1));
        rows.ShouldContain(new CitySeed.Row(984692, 224054, "Ząbkowice Śląskie", 96));
        rows.ShouldContain(new CitySeed.Row(915106, 1465018, "Mokotów", 95));
        rows.ShouldContain(new CitySeed.Row(971059, 3064019, "Poznań-Grunwald", 98));
    }

    [Fact]
    public void Parse_Rejects_Unsupported_Kinds_And_Out_Of_Area_Districts()
    {
        string[] lines =
        [
            Header,
            // RM 02, 03, 04 are not independent localities.
            "02;24;04;2;02;1;Wieś;0855434;0855434;2026-01-01",
            "02;24;04;2;03;1;Kolonia;0855435;0855435;2026-01-01",
            "02;24;04;3;04;1;Osada;0855436;0855436;2026-01-01",
            // RM 95 outside Warszawa (woj 14, pow 65).
            "12;61;01;8;95;1;Kraków część;0915106;0915106;2026-01-01",
            // RM 98 outside the four delegated cities.
            "06;61;01;9;98;1;Wrocław część;0971059;0971059;2026-01-01",
            // A locality whose SYM differs from SYMPOD is subordinate, not independent.
            "02;24;04;2;01;1;Przysiółek;0855437;0855434;2026-01-01",
            // Valid town survives.
            "02;24;05;4;96;1;Miasto;0984692;0984692;2026-01-01",
        ];

        IReadOnlyList<CitySeed.Row> rows = CitySeed.Parse(lines);

        rows.ShouldHaveSingleItem();
        rows[0].Name.ShouldBe("Miasto");
    }

    [Fact]
    public void Parse_Deduplicates_Same_Name_And_Kind_Keeping_Lowest_Code()
    {
        string[] lines =
        [
            Header,
            "04;18;01;2;01;1;Przywieczerzyn;0865102;0865102;2026-01-01",
            "04;18;01;2;01;1;Przywieczerzyn;0865020;0865020;2026-01-01",
            // Same name but a different kind is a distinct locality.
            "04;18;01;2;96;1;Przywieczerzyn;0865021;0865021;2026-01-01",
        ];

        IReadOnlyList<CitySeed.Row> rows = CitySeed.Parse(lines);

        rows.Count.ShouldBe(2);
        rows.ShouldContain(r => r.Code == 865020 && r.Kind == 1);
        rows.ShouldContain(r => r.Code == 865021 && r.Kind == 96);
        rows.ShouldNotContain(r => r.Code == 865102);
    }

    [Fact]
    public void Parse_Skips_Header_And_Malformed_Rows()
    {
        string[] lines =
        [
            "",
            Header,
            "02;24;04;2;01",
            "not-a-number;24;04;2;01;1;X;0855434;0855434;2026-01-01",
            "02;24;04;2;01;1;;0855434;0855434;2026-01-01",
        ];

        IReadOnlyList<CitySeed.Row> rows = CitySeed.Parse(lines);

        rows.ShouldBeEmpty();
    }
}
