using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FSH.Starter.Migrations.PostgreSQL.Civic
{
    /// <inheritdoc />
    public partial class MergeTermsAndPrivacyVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TermsAndPrivacyVersion",
                schema: "civic",
                table: "UserProfiles",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            // Both columns always held the same joint version; keep whichever is set.
            migrationBuilder.Sql(
                "UPDATE civic.\"UserProfiles\" SET \"TermsAndPrivacyVersion\" = COALESCE(\"TermsVersion\", \"PrivacyVersion\");");

            migrationBuilder.DropColumn(
                name: "TermsVersion",
                schema: "civic",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "PrivacyVersion",
                schema: "civic",
                table: "UserProfiles");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TermsVersion",
                schema: "civic",
                table: "UserProfiles",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrivacyVersion",
                schema: "civic",
                table: "UserProfiles",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE civic.\"UserProfiles\" SET \"TermsVersion\" = \"TermsAndPrivacyVersion\", \"PrivacyVersion\" = \"TermsAndPrivacyVersion\";");

            migrationBuilder.DropColumn(
                name: "TermsAndPrivacyVersion",
                schema: "civic",
                table: "UserProfiles");
        }
    }
}
