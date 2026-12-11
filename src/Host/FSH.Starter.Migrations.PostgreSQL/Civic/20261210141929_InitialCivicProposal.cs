using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FSH.Starter.Migrations.PostgreSQL.Civic
{
    /// <inheritdoc />
    public partial class InitialCivicProposal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProposalApprovals",
                schema: "civic",
                columns: table => new
                {
                    ProposalId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserIntId = table.Column<int>(type: "integer", nullable: false),
                    IsApprove = table.Column<bool>(type: "boolean", nullable: false),
                    Weight = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProposalApprovals", x => new { x.ProposalId, x.UserIntId });
                    table.ForeignKey(
                        name: "FK_ProposalApprovals_UserProfiles_UserIntId",
                        column: x => x.UserIntId,
                        principalSchema: "civic",
                        principalTable: "UserProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Proposals",
                schema: "civic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    ScopeLevel = table.Column<int>(type: "integer", nullable: false),
                    ScopeId = table.Column<int>(type: "integer", nullable: false),
                    ProposalType = table.Column<int>(type: "integer", nullable: false),
                    EndDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                    IsAdminClosed = table.Column<bool>(type: "boolean", nullable: false),
                    AuthorUserIntId = table.Column<int>(type: "integer", nullable: true),
                    CreatorReputationWeight = table.Column<int>(type: "integer", nullable: false),
                    AcceptanceBonusApplied = table.Column<bool>(type: "boolean", nullable: false),
                    PenaltyLatchActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Proposals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Proposals_UserProfiles_AuthorUserIntId",
                        column: x => x.AuthorUserIntId,
                        principalSchema: "civic",
                        principalTable: "UserProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProposalVotes",
                schema: "civic",
                columns: table => new
                {
                    ProposalId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserIntId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProposalVotes", x => new { x.ProposalId, x.UserIntId });
                    table.ForeignKey(
                        name: "FK_ProposalVotes_UserProfiles_UserIntId",
                        column: x => x.UserIntId,
                        principalSchema: "civic",
                        principalTable: "UserProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProposalApprovals_UserIntId",
                schema: "civic",
                table: "ProposalApprovals",
                column: "UserIntId");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_AuthorUserIntId",
                schema: "civic",
                table: "Proposals",
                column: "AuthorUserIntId");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_CreatedAtUtc",
                schema: "civic",
                table: "Proposals",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_IsPublished",
                schema: "civic",
                table: "Proposals",
                column: "IsPublished");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_ScopeLevel_ScopeId",
                schema: "civic",
                table: "Proposals",
                columns: new[] { "ScopeLevel", "ScopeId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProposalVotes_UserIntId",
                schema: "civic",
                table: "ProposalVotes",
                column: "UserIntId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProposalApprovals",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "Proposals",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "ProposalVotes",
                schema: "civic");
        }
    }
}
