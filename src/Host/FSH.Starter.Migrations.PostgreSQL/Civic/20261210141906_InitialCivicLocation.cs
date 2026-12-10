using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FSH.Starter.Migrations.PostgreSQL.Civic
{
    /// <inheritdoc />
    public partial class InitialCivicLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "civic");

            // Raw TERC source table. Kept verbatim from the TERC export so the
            // normalised civic tables can always be rebuilt from it.
            migrationBuilder.Sql(
                """
                CREATE TABLE IF NOT EXISTS public.teryt_terc (
                    woj   smallint      NOT NULL,
                    pow   smallint      NULL,
                    gmi   smallint      NULL,
                    rodz  smallint      NULL,
                    nazwa varchar(25)   NOT NULL
                );
                """);

            migrationBuilder.CreateTable(
                name: "Communes",
                schema: "civic",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    DistrictCode = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Communes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Countries",
                schema: "civic",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Countries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Districts",
                schema: "civic",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    VoivodeshipCode = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    ElectoralDistrictId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Districts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ElectoralDistricts",
                schema: "civic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Code = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    SeatCity = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ElectoralDistricts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Voivodeships",
                schema: "civic",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Voivodeships", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Communes_DistrictCode",
                schema: "civic",
                table: "Communes",
                column: "DistrictCode");

            migrationBuilder.CreateIndex(
                name: "IX_Districts_ElectoralDistrictId",
                schema: "civic",
                table: "Districts",
                column: "ElectoralDistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_Districts_VoivodeshipCode",
                schema: "civic",
                table: "Districts",
                column: "VoivodeshipCode");

            migrationBuilder.CreateIndex(
                name: "IX_ElectoralDistricts_Code",
                schema: "civic",
                table: "ElectoralDistricts",
                column: "Code",
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_ElectoralDistricts_Number",
                schema: "civic",
                table: "ElectoralDistricts",
                column: "Number",
                unique: true,
                filter: "\"IsDeleted\" = FALSE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS public.teryt_terc;");

            migrationBuilder.DropTable(
                name: "Communes",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "Countries",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "Districts",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "ElectoralDistricts",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "Voivodeships",
                schema: "civic");
        }
    }
}
