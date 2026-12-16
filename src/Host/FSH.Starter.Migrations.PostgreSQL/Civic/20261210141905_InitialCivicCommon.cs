using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FSH.Starter.Migrations.PostgreSQL.Civic
{
    /// <inheritdoc />
    public partial class InitialCivicCommon : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // First Civic migration: other Initial migrations assume the
            // schema exists, so create it here too (EnsureSchema is a no-op
            // when it already does).
            migrationBuilder.EnsureSchema(
                name: "civic");

            migrationBuilder.CreateTable(
                name: "CivicSettings",
                schema: "civic",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CivicSettings", x => x.Key);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CivicSettings",
                schema: "civic");
        }
    }
}
