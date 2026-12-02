using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QTKD.Api.Migrations
{
    /// <inheritdoc />
    public partial class Week06ContractSubmissionFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApprovalReferenceId",
                table: "Contracts",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContentSummary",
                table: "Contracts",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequiredDocumentRef",
                table: "Contracts",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SubmissionComment",
                table: "Contracts",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SubmittedAt",
                table: "Contracts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Contracts",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ApprovalReferenceId", "ContentSummary", "RequiredDocumentRef", "SubmissionComment", "SubmittedAt" },
                values: new object[] { null, null, null, null, null });

            // Đồng bộ PostgreSQL Identity Sequence sau khi Seed Data bằng HasData
            migrationBuilder.Sql("""
                SELECT setval(pg_get_serial_sequence('"Customers"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Customers"), 0) + 1, false);
                SELECT setval(pg_get_serial_sequence('"Contracts"', 'Id'), COALESCE((SELECT MAX("Id") FROM "Contracts"), 0) + 1, false);
                SELECT setval(pg_get_serial_sequence('"PriceLists"', 'Id'), COALESCE((SELECT MAX("Id") FROM "PriceLists"), 0) + 1, false);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApprovalReferenceId",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "ContentSummary",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "RequiredDocumentRef",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "SubmissionComment",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "SubmittedAt",
                table: "Contracts");
        }
    }
}
