using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FSH.Starter.Migrations.PostgreSQL.Civic
{
    /// <inheritdoc />
    public partial class InitialCivicCandidate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Candidates",
                schema: "civic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FullName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    ElectoralDistrictId = table.Column<Guid>(type: "uuid", nullable: false),
                    ElectionId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UserIntId = table.Column<int>(type: "integer", nullable: false),
                    Party = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    Bio = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    PhotoUrl = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Candidates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Candidates_UserProfiles_UserIntId",
                        column: x => x.UserIntId,
                        principalSchema: "civic",
                        principalTable: "UserProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CandidateVotes",
                schema: "civic",
                columns: table => new
                {
                    ElectionId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UserIntId = table.Column<int>(type: "integer", nullable: false),
                    CandidateId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateVotes", x => new { x.ElectionId, x.UserIntId });
                    table.ForeignKey(
                        name: "FK_CandidateVotes_UserProfiles_UserIntId",
                        column: x => x.UserIntId,
                        principalSchema: "civic",
                        principalTable: "UserProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Candidates_ElectionId_IsActive",
                schema: "civic",
                table: "Candidates",
                columns: new[] { "ElectionId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Candidates_ElectoralDistrictId",
                schema: "civic",
                table: "Candidates",
                column: "ElectoralDistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_Candidates_IsActive",
                schema: "civic",
                table: "Candidates",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_Candidates_UserIntId_ElectionId",
                schema: "civic",
                table: "Candidates",
                columns: new[] { "UserIntId", "ElectionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CandidateVotes_CandidateId",
                schema: "civic",
                table: "CandidateVotes",
                column: "CandidateId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateVotes_UserIntId",
                schema: "civic",
                table: "CandidateVotes",
                column: "UserIntId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Candidates",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "CandidateVotes",
                schema: "civic");
        }
    }
}
