using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Qubell.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRestaurantKitchenScene : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "kitchen_scene",
                table: "restaurants",
                type: "text",
                nullable: false,
                defaultValue: "GRILL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_restaurants_kitchen_scene",
                table: "restaurants",
                sql: "kitchen_scene in ('GRILL', 'COFFEE', 'BAKERY', 'JUICE')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_restaurants_kitchen_scene",
                table: "restaurants");

            migrationBuilder.DropColumn(
                name: "kitchen_scene",
                table: "restaurants");
        }
    }
}
