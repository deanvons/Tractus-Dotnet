using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tractus.Migrations
{
    /// <inheritdoc />
    public partial class AddUserSub : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Sub",
                table: "Users",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Sub",
                table: "Users",
                column: "Sub",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_Sub",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Sub",
                table: "Users");
        }
    }
}
