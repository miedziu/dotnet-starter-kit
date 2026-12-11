using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FSH.Starter.Migrations.PostgreSQL.Civic
{
    /// <inheritdoc />
    public partial class InitialCivicPoints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReferralPointVotes",
                schema: "civic",
                columns: table => new
                {
                    UserIntId = table.Column<int>(type: "integer", nullable: false),
                    Value = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReferralPointVotes", x => x.UserIntId);
                    table.ForeignKey(
                        name: "FK_ReferralPointVotes_UserProfiles_UserIntId",
                        column: x => x.UserIntId,
                        principalSchema: "civic",
                        principalTable: "UserProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Referrals",
                schema: "civic",
                columns: table => new
                {
                    ReferrerUserIntId = table.Column<int>(type: "integer", nullable: false),
                    NewReferredUserIntId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Referrals", x => new { x.ReferrerUserIntId, x.NewReferredUserIntId });
                    table.ForeignKey(
                        name: "FK_Referrals_UserProfiles_NewReferredUserIntId",
                        column: x => x.NewReferredUserIntId,
                        principalSchema: "civic",
                        principalTable: "UserProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Referrals_UserProfiles_ReferrerUserIntId",
                        column: x => x.ReferrerUserIntId,
                        principalSchema: "civic",
                        principalTable: "UserProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Referrals_NewReferredUserIntId",
                schema: "civic",
                table: "Referrals",
                column: "NewReferredUserIntId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReferralPointVotes",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "Referrals",
                schema: "civic");
        }
    }
}
