using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Platform.Database.Migrations
{
    /// <inheritdoc />
    public partial class UserActivityDays : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserActivityDays",
                columns: table => new
                {
                    IdUser = table.Column<int>(type: "int", nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserActivityDays", x => new { x.IdUser, x.Day });
                    table.ForeignKey(
                        name: "FK_UserActivityDays_Users_IdUser",
                        column: x => x.IdUser,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserActivityDays_Day",
                table: "UserActivityDays",
                column: "Day");

            // What is known of the past: the day each user signed up and the day of their last session.
            migrationBuilder.Sql(
                """
                INSERT INTO UserActivityDays (IdUser, Day)
                SELECT Id, CAST(CreationDate AS date) FROM Users
                UNION
                SELECT Id, CAST(LastConnection AS date) FROM Users WHERE LastConnection IS NOT NULL
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserActivityDays");
        }
    }
}
