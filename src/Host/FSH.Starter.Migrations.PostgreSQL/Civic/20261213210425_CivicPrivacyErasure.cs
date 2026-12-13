using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FSH.Starter.Migrations.PostgreSQL.Civic
{
    /// <inheritdoc />
    public partial class CivicPrivacyErasure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletionRequestedAtUtc",
                schema: "civic",
                table: "UserProfiles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DocumentsAcceptedAtUtc",
                schema: "civic",
                table: "UserProfiles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DocumentsAcceptedIpAddress",
                schema: "civic",
                table: "UserProfiles",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsErasedTombstone",
                schema: "civic",
                table: "UserProfiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PrivacyVersion",
                schema: "civic",
                table: "UserProfiles",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TermsVersion",
                schema: "civic",
                table: "UserProfiles",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeletionRequestedAtUtc",
                schema: "civic",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "DocumentsAcceptedAtUtc",
                schema: "civic",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "DocumentsAcceptedIpAddress",
                schema: "civic",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "IsErasedTombstone",
                schema: "civic",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "PrivacyVersion",
                schema: "civic",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "TermsVersion",
                schema: "civic",
                table: "UserProfiles");
        }
    }
}
