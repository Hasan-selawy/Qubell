using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Qubell.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIsolatedPublicDemo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "demo_budgets",
                columns: table => new
                {
                    key = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    window = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    used = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_demo_budgets", x => new { x.key, x.window });
                });

            migrationBuilder.CreateTable(
                name: "demo_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    counter_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_demo_sessions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "demo_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    guest_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    revision = table.Column<long>(type: "bigint", nullable: false),
                    sequence = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ready_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    collected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_demo_orders", x => new { x.session_id, x.id });
                    table.CheckConstraint("ck_demo_number", "number > 0");
                    table.CheckConstraint("ck_demo_status", "status IN ('PREPARING','READY','COLLECTED','CANCELLED')");
                    table.ForeignKey(
                        name: "fk_demo_orders_demo_session_session_id",
                        column: x => x.session_id,
                        principalTable: "demo_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_demo_orders_guest_hash",
                table: "demo_orders",
                column: "guest_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_demo_orders_session_id_number",
                table: "demo_orders",
                columns: new[] { "session_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_demo_sessions_counter_hash",
                table: "demo_sessions",
                column: "counter_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_demo_sessions_expires_at",
                table: "demo_sessions",
                column: "expires_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "demo_budgets");

            migrationBuilder.DropTable(
                name: "demo_orders");

            migrationBuilder.DropTable(
                name: "demo_sessions");
        }
    }
}
