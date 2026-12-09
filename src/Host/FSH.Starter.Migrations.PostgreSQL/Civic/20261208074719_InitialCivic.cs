using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FSH.Starter.Migrations.PostgreSQL.Civic
{
    /// <inheritdoc />
    public partial class InitialCivic : Migration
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
                name: "Proposals",
                schema: "civic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    IsOpen = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Proposals", x => x.Id);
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
                });

            migrationBuilder.CreateTable(
                name: "Representatives",
                schema: "civic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FullName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    ElectoralDistrictId = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_Representatives", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RepresentativeVotes",
                schema: "civic",
                columns: table => new
                {
                    UserIntId = table.Column<int>(type: "integer", nullable: false),
                    RepresentativeId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepresentativeVotes", x => x.UserIntId);
                });

            migrationBuilder.CreateTable(
                name: "UserProfiles",
                schema: "civic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RegistrationToken = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    RegistrationTokenExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsRegistrationComplete = table.Column<bool>(type: "boolean", nullable: false),
                    UserName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DisplayName = table.Column<string>(type: "character varying(220)", maxLength: 220, nullable: true),
                    VoivodeshipCode = table.Column<int>(type: "integer", nullable: true),
                    DistrictCode = table.Column<int>(type: "integer", nullable: true),
                    CommuneCode = table.Column<int>(type: "integer", nullable: true),
                    ElectoralDistrictId = table.Column<Guid>(type: "uuid", nullable: true),
                    IntId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserProfiles", x => x.Id);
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
                name: "IX_Proposals_CreatedAtUtc",
                schema: "civic",
                table: "Proposals",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_IsOpen",
                schema: "civic",
                table: "Proposals",
                column: "IsOpen");

            migrationBuilder.CreateIndex(
                name: "IX_ProposalVotes_UserIntId",
                schema: "civic",
                table: "ProposalVotes",
                column: "UserIntId");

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

            migrationBuilder.CreateIndex(
                name: "IX_Referrals_NewReferredUserIntId",
                schema: "civic",
                table: "Referrals",
                column: "NewReferredUserIntId");

            migrationBuilder.CreateIndex(
                name: "IX_Representatives_ElectoralDistrictId",
                schema: "civic",
                table: "Representatives",
                column: "ElectoralDistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_Representatives_ElectoralDistrictId_IsActive",
                schema: "civic",
                table: "Representatives",
                columns: new[] { "ElectoralDistrictId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Representatives_IsActive",
                schema: "civic",
                table: "Representatives",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_RepresentativeVotes_RepresentativeId",
                schema: "civic",
                table: "RepresentativeVotes",
                column: "RepresentativeId");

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

            migrationBuilder.CreateIndex(
                name: "IX_UserProfiles_IntId",
                schema: "civic",
                table: "UserProfiles",
                column: "IntId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS public.teryt_terc;");

            migrationBuilder.DropTable(
                name: "Communes",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "Proposals",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "ProposalVotes",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "Districts",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "ElectoralDistricts",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "ReferralPointVotes",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "Referrals",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "Representatives",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "RepresentativeVotes",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "UserProfiles",
                schema: "civic");

            migrationBuilder.DropTable(
                name: "Voivodeships",
                schema: "civic");
        }
    }
}
