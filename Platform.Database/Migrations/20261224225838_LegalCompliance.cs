using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Platform.Database.Migrations
{
    /// <inheritdoc />
    public partial class LegalCompliance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "IdTarget",
                table: "Reports",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "IdReporter",
                table: "Reports",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<DateTime>(
                name: "DecisionDate",
                table: "Reports",
                type: "datetime",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Details",
                table: "Reports",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Rule",
                table: "Reports",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VisitorEmail",
                table: "Reports",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VisitorName",
                table: "Reports",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Rule",
                table: "Banned",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AgeConfirmedAt",
                table: "Accounts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TermsAcceptedAt",
                table: "Accounts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TermsVersion",
                table: "Accounts",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DecisionDate",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "Details",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "Rule",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "VisitorEmail",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "VisitorName",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "Rule",
                table: "Banned");

            migrationBuilder.DropColumn(
                name: "AgeConfirmedAt",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "TermsAcceptedAt",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "TermsVersion",
                table: "Accounts");

            migrationBuilder.AlterColumn<int>(
                name: "IdTarget",
                table: "Reports",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "IdReporter",
                table: "Reports",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
