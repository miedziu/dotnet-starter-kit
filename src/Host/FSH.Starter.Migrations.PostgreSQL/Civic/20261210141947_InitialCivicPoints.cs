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
            migrationBuilder.AddColumn<bool>(
                name: "CandidateVotesPublicByDefault",
                schema: "civic",
                table: "UserProfiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ProposalVotesPublicByDefault",
                schema: "civic",
                table: "UserProfiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPublic",
                schema: "civic",
                table: "ProposalVotes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAtUtc",
                schema: "civic",
                table: "ProposalVotes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BodyMarkdown",
                schema: "civic",
                table: "Proposals",
                type: "character varying(20000)",
                maxLength: 20000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsPublic",
                schema: "civic",
                table: "CandidateVotes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "BodyMarkdown",
                schema: "civic",
                table: "Candidates",
                type: "character varying(20000)",
                maxLength: 20000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CandidateSentimentVotes",
                schema: "civic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidateId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserIntId = table.Column<int>(type: "integer", nullable: false),
                    Sentiment = table.Column<int>(type: "integer", nullable: false),
                    Note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ModerationPenaltyApplied = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateSentimentVotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateSentimentVotes_Candidates_CandidateId",
                        column: x => x.CandidateId,
                        principalSchema: "civic",
                        principalTable: "Candidates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CandidateSentimentVotes_UserProfiles_UserIntId",
                        column: x => x.UserIntId,
                        principalSchema: "civic",
                        principalTable: "UserProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Tags",
                schema: "civic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tags", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CandidateTags",
                schema: "civic",
                columns: table => new
                {
                    CandidateId = table.Column<Guid>(type: "uuid", nullable: false),
                    TagId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateTags", x => new { x.CandidateId, x.TagId });
                    table.ForeignKey(
                        name: "FK_CandidateTags_Candidates_CandidateId",
                        column: x => x.CandidateId,
                        principalSchema: "civic",
                        principalTable: "Candidates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CandidateTags_Tags_TagId",
                        column: x => x.TagId,
                        principalSchema: "civic",
                        principalTable: "Tags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProposalTags",
                schema: "civic",
                columns: table => new
                {
                    ProposalId = table.Column<Guid>(type: "uuid", nullable: false),
                    TagId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProposalTags", x => new { x.ProposalId, x.TagId });
                    table.ForeignKey(
                        name: "FK_ProposalTags_Proposals_ProposalId",
                        column: x => x.ProposalId,
                        principalSchema: "civic",
                        principalTable: "Proposals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProposalTags_Tags_TagId",
                        column: x => x.TagId,
                        principalSchema: "civic",
                        principalTable: "Tags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSentimentVotes_CandidateId",
                schema: "civic",
                table: "CandidateSentimentVotes",
                column: "CandidateId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSentimentVotes_CandidateId_UserIntId",
                schema: "civic",
                table: "CandidateSentimentVotes",
                columns: new[] { "CandidateId", "UserIntId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSentimentVotes_UserIntId",
                schema: "civic",
                table: "CandidateSentimentVotes",
                column: "UserIntId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateTags_TagId",
                schema: "civic",
                table: "CandidateTags",
                column: "TagId");

            migrationBuilder.CreateIndex(
                name: "IX_ProposalTags_TagId",
                schema: "civic",
                table: "ProposalTags",
                column: "TagId");

            migrationBuilder.CreateIndex(
                name: "IX_Tags_Name",
                schema: "civic",
                table: "Tags",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CandidateSentimentVotes",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "CandidateTags",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "ProposalTags",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "Tags",
                schema: "civic");

            migrationBuilder.DropColumn(
                name: "CandidateVotesPublicByDefault",
                schema: "civic",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "ProposalVotesPublicByDefault",
                schema: "civic",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "IsPublic",
                schema: "civic",
                table: "ProposalVotes");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                schema: "civic",
                table: "ProposalVotes");

            migrationBuilder.DropColumn(
                name: "BodyMarkdown",
                schema: "civic",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "IsPublic",
                schema: "civic",
                table: "CandidateVotes");

            migrationBuilder.DropColumn(
                name: "BodyMarkdown",
                schema: "civic",
                table: "Candidates");
            migrationBuilder.DropTable(
                name: "ReferralPointVotes",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "Referrals",
                schema: "civic");
        }
    }
}
