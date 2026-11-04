using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Qubell.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "order_queue_seq");

            migrationBuilder.CreateTable(
                name: "data_protection_keys",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    friendly_name = table.Column<string>(type: "text", nullable: true),
                    xml = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_data_protection_keys", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "login_throttles",
                columns: table => new
                {
                    key = table.Column<string>(type: "text", nullable: false),
                    failures = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    window_started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    locked_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_login_throttles", x => x.key);
                });

            migrationBuilder.CreateTable(
                name: "restaurants",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    slug = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    primary_color = table.Column<string>(type: "text", nullable: true),
                    secondary_color = table.Column<string>(type: "text", nullable: true),
                    time_zone = table.Column<string>(type: "text", nullable: false, defaultValue: "UTC"),
                    default_language = table.Column<string>(type: "text", nullable: false, defaultValue: "ar"),
                    order_numbering_mode = table.Column<string>(type: "text", nullable: false, defaultValue: "MANUAL"),
                    archived_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_restaurants", x => x.id);
                    table.CheckConstraint("ck_restaurants_default_language", "default_language in ('ar', 'en')");
                    table.CheckConstraint("ck_restaurants_name", "char_length(btrim(name)) between 1 and 120");
                    table.CheckConstraint("ck_restaurants_order_numbering_mode", "order_numbering_mode in ('AUTO', 'MANUAL')");
                    table.CheckConstraint("ck_restaurants_primary_color", "primary_color is null or primary_color ~ '^#[0-9a-f]{6}$'");
                    table.CheckConstraint("ck_restaurants_secondary_color", "secondary_color is null or secondary_color ~ '^#[0-9a-f]{6}$'");
                    table.CheckConstraint("ck_restaurants_slug", "slug ~ '^[a-z0-9][a-z0-9-]{1,38}[a-z0-9]$'");
                    table.CheckConstraint("ck_restaurants_slug_lower", "slug = lower(slug)");
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    display_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    disabled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: true),
                    security_stamp = table.Column<string>(type: "text", nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    phone_number_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    lockout_end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    access_failed_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.CheckConstraint("ck_users_kind", "kind in ('ADMIN', 'OWNER', 'BRANCH')");
                });

            migrationBuilder.CreateTable(
                name: "branches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    restaurant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    review_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    archived_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_branches", x => x.id);
                    table.UniqueConstraint("uq_branches_restaurant_id_id", x => new { x.restaurant_id, x.id });
                    table.CheckConstraint("ck_branches_name", "char_length(btrim(name)) between 1 and 120");
                    table.ForeignKey(
                        name: "fk_branches_restaurants_restaurant_id",
                        column: x => x.restaurant_id,
                        principalTable: "restaurants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "restaurant_logos",
                columns: table => new
                {
                    restaurant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    content = table.Column<byte[]>(type: "bytea", nullable: false),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    width = table.Column<int>(type: "integer", nullable: false),
                    height = table.Column<int>(type: "integer", nullable: false),
                    sha256 = table.Column<byte[]>(type: "bytea", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_restaurant_logos", x => x.restaurant_id);
                    table.CheckConstraint("ck_restaurant_logos_content_size", "octet_length(content) <= 2097152");
                    table.CheckConstraint("ck_restaurant_logos_height", "height between 1 and 512");
                    table.CheckConstraint("ck_restaurant_logos_sha256", "octet_length(sha256) = 32");
                    table.CheckConstraint("ck_restaurant_logos_width", "width between 1 and 512");
                    table.ForeignKey(
                        name: "fk_restaurant_logos_restaurants_restaurant_id",
                        column: x => x.restaurant_id,
                        principalTable: "restaurants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "admin_audit_logs",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    entity_type = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    entity_id = table.Column<Guid>(type: "uuid", nullable: true),
                    data = table.Column<string>(type: "jsonb", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_admin_audit_logs", x => x.id);
                    table.CheckConstraint("ck_admin_audit_logs_action", "char_length(btrim(action)) between 1 and 120");
                    table.CheckConstraint("ck_admin_audit_logs_entity_type", "char_length(btrim(entity_type)) between 1 and 120");
                    table.ForeignKey(
                        name: "fk_admin_audit_logs_users_actor_user_id",
                        column: x => x.actor_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "restaurant_owners",
                columns: table => new
                {
                    restaurant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_restaurant_owners", x => new { x.restaurant_id, x.user_id });
                    table.ForeignKey(
                        name: "fk_restaurant_owners_restaurants_restaurant_id",
                        column: x => x.restaurant_id,
                        principalTable: "restaurants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_restaurant_owners_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_claims",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_type = table.Column<string>(type: "text", nullable: true),
                    claim_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_claims", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_claims_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_logins",
                columns: table => new
                {
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    provider_key = table.Column<string>(type: "text", nullable: false),
                    provider_display_name = table.Column<string>(type: "text", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_logins", x => new { x.login_provider, x.provider_key });
                    table.ForeignKey(
                        name: "fk_user_logins_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    last_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_sessions", x => x.id);
                    table.CheckConstraint("ck_user_sessions_expiry", "expires_at > created_at");
                    table.ForeignKey(
                        name: "fk_user_sessions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_tokens",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_tokens", x => new { x.user_id, x.login_provider, x.name });
                    table.ForeignKey(
                        name: "fk_user_tokens_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "branch_accounts",
                columns: table => new
                {
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    restaurant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    login_name = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    password_rotated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_branch_accounts", x => x.branch_id);
                    table.CheckConstraint("ck_branch_accounts_login_name", "login_name ~ '^[a-z0-9][a-z0-9-]{2,39}$'");
                    table.ForeignKey(
                        name: "fk_branch_accounts_branches_restaurant_id_branch_id",
                        columns: x => new { x.restaurant_id, x.branch_id },
                        principalTable: "branches",
                        principalColumns: new[] { "restaurant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_branch_accounts_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branch_counters",
                columns: table => new
                {
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    run = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    last_number = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    queue_revision = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_branch_counters", x => x.branch_id);
                    table.CheckConstraint("ck_branch_counters_last_number", "last_number >= 0");
                    table.CheckConstraint("ck_branch_counters_queue_revision", "queue_revision >= 0");
                    table.CheckConstraint("ck_branch_counters_run", "run > 0");
                    table.ForeignKey(
                        name: "fk_branch_counters_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    restaurant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    run = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    number = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "PREPARING"),
                    revision = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    queue_sequence = table.Column<long>(type: "bigint", nullable: false),
                    creation_request_id = table.Column<Guid>(type: "uuid", nullable: true),
                    ready_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    collected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_orders", x => x.id);
                    table.UniqueConstraint("uq_orders_id_restaurant_id_branch_id", x => new { x.id, x.restaurant_id, x.branch_id });
                    table.CheckConstraint("ck_orders_number", "number > 0");
                    table.CheckConstraint("ck_orders_revision", "revision >= 0");
                    table.CheckConstraint("ck_orders_run", "run > 0");
                    table.CheckConstraint("ck_orders_status", "status in ('PREPARING', 'READY', 'COLLECTED', 'CANCELLED')");
                    table.CheckConstraint("ck_orders_status_timestamps", "(status = 'PREPARING' and ready_at is null and collected_at is null and cancelled_at is null) or (status = 'READY' and ready_at is not null and collected_at is null and cancelled_at is null) or (status = 'COLLECTED' and ready_at is not null and collected_at is not null and cancelled_at is null) or (status = 'CANCELLED' and collected_at is null and cancelled_at is not null)");
                    table.CheckConstraint("ck_orders_timestamp_order", "(ready_at is null or created_at <= ready_at) and (collected_at is null or ready_at <= collected_at) and (cancelled_at is null or (created_at <= cancelled_at and (ready_at is null or ready_at <= cancelled_at)))");
                    table.ForeignKey(
                        name: "fk_orders_branches_restaurant_id_branch_id",
                        columns: x => new { x.restaurant_id, x.branch_id },
                        principalTable: "branches",
                        principalColumns: new[] { "restaurant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "guest_links",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_guest_links", x => x.id);
                    table.CheckConstraint("ck_guest_links_expiry", "expires_at > created_at");
                    table.CheckConstraint("ck_guest_links_token_hash", "octet_length(token_hash) = 32");
                    table.ForeignKey(
                        name: "fk_guest_links_orders_order_id",
                        column: x => x.order_id,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "notification_outbox",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    restaurant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_revision = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    topic = table.Column<string>(type: "text", nullable: false),
                    payload = table.Column<string>(type: "jsonb", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "PENDING"),
                    attempts = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    available_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    locked_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_error = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notification_outbox", x => x.id);
                    table.CheckConstraint("ck_notification_outbox_attempts", "attempts >= 0");
                    table.CheckConstraint("ck_notification_outbox_last_error", "last_error is null or char_length(last_error) <= 500");
                    table.CheckConstraint("ck_notification_outbox_revision", "order_revision >= 0");
                    table.CheckConstraint("ck_notification_outbox_status", "status in ('PENDING', 'PROCESSING', 'SENT', 'FAILED', 'EXPIRED')");
                    table.CheckConstraint("ck_notification_outbox_topic", "topic in ('ORDER_READY')");
                    table.ForeignKey(
                        name: "fk_notification_outbox_orders_order_id_restaurant_id_branch_id",
                        columns: x => new { x.order_id, x.restaurant_id, x.branch_id },
                        principalTable: "orders",
                        principalColumns: new[] { "id", "restaurant_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "order_events",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    restaurant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    from_status = table.Column<string>(type: "text", nullable: true),
                    to_status = table.Column<string>(type: "text", nullable: false),
                    order_revision = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    actor = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_events", x => x.id);
                    table.CheckConstraint("ck_order_events_actor", "actor in ('BRANCH_ACCOUNT', 'SYSTEM')");
                    table.CheckConstraint("ck_order_events_from_status", "from_status is null or from_status in ('PREPARING', 'READY', 'COLLECTED', 'CANCELLED')");
                    table.CheckConstraint("ck_order_events_revision", "order_revision >= 0");
                    table.CheckConstraint("ck_order_events_to_status", "to_status in ('PREPARING', 'READY', 'COLLECTED', 'CANCELLED')");
                    table.CheckConstraint("ck_order_events_type", "type in ('ORDER_CREATED', 'ORDER_STATUS_CHANGED', 'ORDER_READY_UNDONE', 'ORDER_COLLECTION_UNDONE', 'ORDER_CANCELLED')");
                    table.ForeignKey(
                        name: "fk_order_events_orders_order_id_restaurant_id_branch_id",
                        columns: x => new { x.order_id, x.restaurant_id, x.branch_id },
                        principalTable: "orders",
                        principalColumns: new[] { "id", "restaurant_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "push_subscriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    guest_link_id = table.Column<Guid>(type: "uuid", nullable: false),
                    restaurant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    endpoint = table.Column<string>(type: "text", nullable: false),
                    p256dh = table.Column<string>(type: "text", nullable: false),
                    auth = table.Column<string>(type: "text", nullable: false),
                    language = table.Column<string>(type: "text", nullable: false, defaultValue: "ar"),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_push_subscriptions", x => x.id);
                    table.CheckConstraint("ck_push_subscriptions_auth", "auth ~ '^[A-Za-z0-9_-]{22,24}$'");
                    table.CheckConstraint("ck_push_subscriptions_endpoint", "char_length(endpoint) <= 2048 and endpoint ~ '^https://'");
                    table.CheckConstraint("ck_push_subscriptions_language", "language in ('ar', 'en')");
                    table.CheckConstraint("ck_push_subscriptions_p256dh", "p256dh ~ '^[A-Za-z0-9_-]{86,88}$'");
                    table.ForeignKey(
                        name: "fk_push_subscriptions_guest_links_guest_link_id",
                        column: x => x.guest_link_id,
                        principalTable: "guest_links",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_push_subscriptions_orders_order_id_restaurant_id_branch_id",
                        columns: x => new { x.order_id, x.restaurant_id, x.branch_id },
                        principalTable: "orders",
                        principalColumns: new[] { "id", "restaurant_id", "branch_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "push_deliveries",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    outbox_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subscription_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "QUEUED"),
                    attempts = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    push_status_code = table.Column<int>(type: "integer", nullable: true),
                    last_error = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_push_deliveries", x => x.id);
                    table.CheckConstraint("ck_push_deliveries_last_error", "last_error is null or char_length(last_error) <= 500");
                    table.CheckConstraint("ck_push_deliveries_push_status_code", "push_status_code is null or push_status_code between 100 and 599");
                    table.CheckConstraint("ck_push_deliveries_status", "status in ('QUEUED', 'ACCEPTED', 'FAILED', 'EXPIRED')");
                    table.ForeignKey(
                        name: "fk_push_deliveries_notification_outbox_outbox_id",
                        column: x => x.outbox_id,
                        principalTable: "notification_outbox",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_push_deliveries_push_subscriptions_subscription_id",
                        column: x => x.subscription_id,
                        principalTable: "push_subscriptions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_admin_audit_logs_actor_user_id",
                table: "admin_audit_logs",
                column: "actor_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_admin_audit_logs_created_at",
                table: "admin_audit_logs",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_branch_accounts_login_name",
                table: "branch_accounts",
                column: "login_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_branch_accounts_restaurant_id_branch_id",
                table: "branch_accounts",
                columns: new[] { "restaurant_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "ix_branch_accounts_user_id",
                table: "branch_accounts",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_branches_restaurant_id",
                table: "branches",
                column: "restaurant_id");

            migrationBuilder.CreateIndex(
                name: "ix_guest_links_order_id",
                table: "guest_links",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_guest_links_token_hash",
                table: "guest_links",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_notification_outbox_order_id_restaurant_id_branch_id",
                table: "notification_outbox",
                columns: new[] { "order_id", "restaurant_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "ix_notification_outbox_pending",
                table: "notification_outbox",
                column: "available_at",
                filter: "status = 'PENDING'");

            migrationBuilder.CreateIndex(
                name: "ix_order_events_order_id_id",
                table: "order_events",
                columns: new[] { "order_id", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_order_events_order_id_restaurant_id_branch_id",
                table: "order_events",
                columns: new[] { "order_id", "restaurant_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "ix_order_events_restaurant_id_created_at",
                table: "order_events",
                columns: new[] { "restaurant_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_orders_active_queue",
                table: "orders",
                columns: new[] { "branch_id", "queue_sequence" },
                filter: "status in ('PREPARING', 'READY')");

            migrationBuilder.CreateIndex(
                name: "ix_orders_history",
                table: "orders",
                columns: new[] { "branch_id", "created_at" },
                descending: new[] { false, true },
                filter: "status in ('COLLECTED', 'CANCELLED')");

            migrationBuilder.CreateIndex(
                name: "ix_orders_restaurant_created_at",
                table: "orders",
                columns: new[] { "restaurant_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_orders_restaurant_id_branch_id",
                table: "orders",
                columns: new[] { "restaurant_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "ux_orders_branch_active_number",
                table: "orders",
                columns: new[] { "branch_id", "number" },
                unique: true,
                filter: "status in ('PREPARING', 'READY')");

            migrationBuilder.CreateIndex(
                name: "ux_orders_branch_creation_request_id",
                table: "orders",
                columns: new[] { "branch_id", "creation_request_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_orders_branch_run_number",
                table: "orders",
                columns: new[] { "branch_id", "run", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_push_deliveries_outbox_id_subscription_id",
                table: "push_deliveries",
                columns: new[] { "outbox_id", "subscription_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_push_deliveries_subscription_id",
                table: "push_deliveries",
                column: "subscription_id");

            migrationBuilder.CreateIndex(
                name: "ix_push_subscriptions_expires_at",
                table: "push_subscriptions",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "ix_push_subscriptions_guest_link_id",
                table: "push_subscriptions",
                column: "guest_link_id");

            migrationBuilder.CreateIndex(
                name: "ix_push_subscriptions_order_id_endpoint",
                table: "push_subscriptions",
                columns: new[] { "order_id", "endpoint" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_push_subscriptions_order_id_restaurant_id_branch_id",
                table: "push_subscriptions",
                columns: new[] { "order_id", "restaurant_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "ix_restaurant_owners_user_id",
                table: "restaurant_owners",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_restaurants_slug",
                table: "restaurants",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_claims_user_id",
                table: "user_claims",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_logins_user_id",
                table: "user_logins",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_sessions_user_id",
                table: "user_sessions",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_users_normalized_email",
                table: "users",
                column: "normalized_email",
                unique: true,
                filter: "normalized_email is not null");

            migrationBuilder.CreateIndex(
                name: "ix_users_normalized_user_name",
                table: "users",
                column: "normalized_user_name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "admin_audit_logs");

            migrationBuilder.DropTable(
                name: "branch_accounts");

            migrationBuilder.DropTable(
                name: "branch_counters");

            migrationBuilder.DropTable(
                name: "data_protection_keys");

            migrationBuilder.DropTable(
                name: "login_throttles");

            migrationBuilder.DropTable(
                name: "order_events");

            migrationBuilder.DropTable(
                name: "push_deliveries");

            migrationBuilder.DropTable(
                name: "restaurant_logos");

            migrationBuilder.DropTable(
                name: "restaurant_owners");

            migrationBuilder.DropTable(
                name: "user_claims");

            migrationBuilder.DropTable(
                name: "user_logins");

            migrationBuilder.DropTable(
                name: "user_sessions");

            migrationBuilder.DropTable(
                name: "user_tokens");

            migrationBuilder.DropTable(
                name: "notification_outbox");

            migrationBuilder.DropTable(
                name: "push_subscriptions");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "guest_links");

            migrationBuilder.DropTable(
                name: "orders");

            migrationBuilder.DropTable(
                name: "branches");

            migrationBuilder.DropTable(
                name: "restaurants");

            migrationBuilder.DropSequence(
                name: "order_queue_seq");
        }
    }
}
