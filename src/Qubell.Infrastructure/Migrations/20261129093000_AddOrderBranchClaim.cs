using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Qubell.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderBranchClaim : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "branch_claimed_at",
                table: "orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_orders_branch_unclaimed",
                table: "orders",
                columns: new[] { "branch_id", "run", "created_at" },
                descending: new[] { false, false, true },
                filter: "branch_claimed_at is null and status in ('PREPARING', 'READY')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_orders_branch_unclaimed",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "branch_claimed_at",
                table: "orders");
        }
    }
}
