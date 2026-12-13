using Microsoft.EntityFrameworkCore.Migrations;
using System;

#nullable disable

namespace FSH.Starter.Migrations.PostgreSQL.Civic
{
    /// <inheritdoc />
    public partial class InitialCivicUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserProfiles",
                schema: "civic",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    RegistrationToken = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    RegistrationTokenExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsRegistrationComplete = table.Column<bool>(type: "boolean", nullable: false),
                    RegistrationCompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UserName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DisplayName = table.Column<string>(type: "character varying(220)", maxLength: 220, nullable: true),
                    VoivodeshipCode = table.Column<int>(type: "integer", nullable: true),
                    DistrictCode = table.Column<int>(type: "integer", nullable: true),
                    CommuneCode = table.Column<int>(type: "integer", nullable: true),
                    ElectoralDistrictId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reputation = table.Column<short>(type: "smallint", nullable: false),
                    LastAdminReputationChangeAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AddressChangeCount = table.Column<byte>(type: "smallint", nullable: false),
                    LastAddressChangeDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TermsVersion = table.Column<string>(type: "character varying(50)", maxLength: 10, nullable: true),
                    PrivacyVersion = table.Column<string>(type: "character varying(50)", maxLength: 10, nullable: true),
                    DocumentsAcceptedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletionRequestedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsErasedTombstone = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserProfiles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserProfiles_RegistrationToken",
                schema: "civic",
                table: "UserProfiles",
                column: "RegistrationToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserProfiles_UserName",
                schema: "civic",
                table: "UserProfiles",
                column: "UserName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserProfiles",
                schema: "civic");
        }
    }
}
