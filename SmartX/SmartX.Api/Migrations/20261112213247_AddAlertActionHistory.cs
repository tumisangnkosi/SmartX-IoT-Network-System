using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartX.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddAlertActionHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AlertActionHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AlertCorrelationId = table.Column<Guid>(type: "TEXT", nullable: false),
                    AlertType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    SensorDeviceId = table.Column<int>(type: "INTEGER", nullable: false),
                    ActionType = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    ActionValue = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    CommandState = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    TimestampUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertActionHistories", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AlertActionHistories_AlertCorrelationId",
                table: "AlertActionHistories",
                column: "AlertCorrelationId");

            migrationBuilder.CreateIndex(
                name: "IX_AlertActionHistories_AlertType_ActionType_ActionValue",
                table: "AlertActionHistories",
                columns: new[] { "AlertType", "ActionType", "ActionValue" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlertActionHistories");
        }
    }
}
