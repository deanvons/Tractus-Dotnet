using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tractus.Migrations
{
    /// <inheritdoc />
    public partial class AddTrainingWeek : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TrainingWeekId",
                table: "Sessions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TrainingWeeks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WeekNumber = table.Column<int>(type: "integer", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrainingWeeks", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_TrainingWeekId",
                table: "Sessions",
                column: "TrainingWeekId");

            migrationBuilder.AddForeignKey(
                name: "FK_Sessions_TrainingWeeks_TrainingWeekId",
                table: "Sessions",
                column: "TrainingWeekId",
                principalTable: "TrainingWeeks",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sessions_TrainingWeeks_TrainingWeekId",
                table: "Sessions");

            migrationBuilder.DropTable(
                name: "TrainingWeeks");

            migrationBuilder.DropIndex(
                name: "IX_Sessions_TrainingWeekId",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "TrainingWeekId",
                table: "Sessions");
        }
    }
}
