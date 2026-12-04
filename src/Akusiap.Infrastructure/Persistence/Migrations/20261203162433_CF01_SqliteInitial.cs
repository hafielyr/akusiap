using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Akusiap.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CF01_SqliteInitial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "plans",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    code = table.Column<string>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    includes_all_exams = table.Column<bool>(type: "INTEGER", nullable: false),
                    includes_authoring = table.Column<bool>(type: "INTEGER", nullable: false),
                    includes_classes = table.Column<bool>(type: "INTEGER", nullable: false),
                    max_own_questions = table.Column<int>(type: "INTEGER", nullable: true),
                    max_own_exams = table.Column<int>(type: "INTEGER", nullable: true),
                    max_import_rows = table.Column<int>(type: "INTEGER", nullable: true),
                    is_active = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_plans", x => x.id);
                    table.CheckConstraint("ck_plans_code", "code IN ('Free', 'Learner', 'Teacher', 'Combined')");
                    table.CheckConstraint("ck_plans_max_import_rows", "max_import_rows >= 0");
                    table.CheckConstraint("ck_plans_max_own_exams", "max_own_exams >= 0");
                    table.CheckConstraint("ck_plans_max_own_questions", "max_own_questions >= 0");
                });

            migrationBuilder.CreateTable(
                name: "promo_codes",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    code = table.Column<string>(type: "TEXT", nullable: false),
                    discount_percent = table.Column<double>(type: "REAL", nullable: true),
                    discount_amount_idr = table.Column<long>(type: "INTEGER", nullable: true),
                    max_uses = table.Column<int>(type: "INTEGER", nullable: true),
                    used_count = table.Column<int>(type: "INTEGER", nullable: false),
                    expires_at = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_promo_codes", x => x.id);
                    table.CheckConstraint("ck_promo_codes_discount_amount_idr", "discount_amount_idr > 0");
                    table.CheckConstraint("ck_promo_codes_discount_percent", "discount_percent > 0 AND discount_percent <= 100");
                    table.CheckConstraint("ck_promo_codes_max_uses", "max_uses > 0");
                    table.CheckConstraint("ck_promo_codes_one_discount", "(discount_percent IS NOT NULL) + (discount_amount_idr IS NOT NULL) = 1");
                    table.CheckConstraint("ck_promo_codes_used_count", "used_count >= 0");
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "text", maxLength: 256, nullable: false),
                    normalized_name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    concurrency_stamp = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "subjects",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    description = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_subjects", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    display_name = table.Column<string>(type: "TEXT", nullable: false),
                    preferred_language = table.Column<string>(type: "TEXT", nullable: false),
                    is_active = table.Column<bool>(type: "INTEGER", nullable: false),
                    deactivated_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    hide_on_leaderboard = table.Column<bool>(type: "INTEGER", nullable: false),
                    plan_reminder_emails = table.Column<bool>(type: "INTEGER", nullable: false),
                    user_name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    normalized_user_name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    email = table.Column<string>(type: "text", maxLength: 256, nullable: false),
                    normalized_email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    email_confirmed = table.Column<bool>(type: "INTEGER", nullable: false),
                    password_hash = table.Column<string>(type: "TEXT", nullable: true),
                    security_stamp = table.Column<string>(type: "TEXT", nullable: true),
                    concurrency_stamp = table.Column<string>(type: "TEXT", nullable: true),
                    phone_number = table.Column<string>(type: "TEXT", nullable: true),
                    phone_number_confirmed = table.Column<bool>(type: "INTEGER", nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    lockout_end = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    access_failed_count = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.CheckConstraint("ck_users_deactivated_at", "is_active OR deactivated_at IS NOT NULL");
                    table.CheckConstraint("ck_users_preferred_language", "preferred_language IN ('id', 'en')");
                });

            migrationBuilder.CreateTable(
                name: "plan_prices",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    plan_id = table.Column<long>(type: "INTEGER", nullable: false),
                    duration_months = table.Column<int>(type: "INTEGER", nullable: false),
                    price_idr = table.Column<long>(type: "INTEGER", nullable: false),
                    original_price_idr = table.Column<long>(type: "INTEGER", nullable: true),
                    is_active = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_plan_prices", x => x.id);
                    table.UniqueConstraint("ak_plan_prices_id_plan_id", x => new { x.id, x.plan_id });
                    table.CheckConstraint("ck_plan_prices_duration_months", "duration_months IN (1, 3, 6, 12)");
                    table.CheckConstraint("ck_plan_prices_original_price_idr", "original_price_idr IS NULL OR original_price_idr > price_idr");
                    table.CheckConstraint("ck_plan_prices_price_idr", "price_idr >= 0");
                    table.ForeignKey(
                        name: "fk_plan_prices_plans_plan_id",
                        column: x => x.plan_id,
                        principalTable: "plans",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "role_claims",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    role_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    claim_type = table.Column<string>(type: "TEXT", nullable: true),
                    claim_value = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_role_claims", x => x.id);
                    table.ForeignKey(
                        name: "fk_role_claims_asp_net_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "topics",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    subject_id = table.Column<long>(type: "INTEGER", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    description = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_topics", x => x.id);
                    table.ForeignKey(
                        name: "fk_topics_subjects_subject_id",
                        column: x => x.subject_id,
                        principalTable: "subjects",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    actor_user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    action = table.Column<string>(type: "TEXT", nullable: false),
                    entity_name = table.Column<string>(type: "TEXT", nullable: false),
                    entity_id = table.Column<string>(type: "TEXT", nullable: false),
                    changes = table.Column<string>(type: "TEXT", nullable: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_logs", x => x.id);
                    table.ForeignKey(
                        name: "fk_audit_logs_users_actor_user_id",
                        column: x => x.actor_user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "classrooms",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    teacher_user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    invite_code = table.Column<string>(type: "TEXT", nullable: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_classrooms", x => x.id);
                    table.ForeignKey(
                        name: "fk_classrooms_users_teacher_user_id",
                        column: x => x.teacher_user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "notifications",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    channel = table.Column<string>(type: "TEXT", nullable: false),
                    template_code = table.Column<string>(type: "TEXT", nullable: false),
                    language = table.Column<string>(type: "TEXT", nullable: false),
                    payload = table.Column<string>(type: "TEXT", nullable: false),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    external_message_id = table.Column<string>(type: "TEXT", nullable: true),
                    scheduled_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    sent_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    error = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notifications", x => x.id);
                    table.CheckConstraint("ck_notifications_channel", "channel IN ('Email', 'InApp')");
                    table.CheckConstraint("ck_notifications_language", "language IN ('id', 'en')");
                    table.CheckConstraint("ck_notifications_status", "status IN ('Queued', 'Sent', 'Delivered', 'Read', 'Failed')");
                    table.CheckConstraint("ck_notifications_template_code", "template_code IN ('Receipt', 'Renewal7d', 'Renewal1d', 'RefundLink', 'ReviewDue')");
                    table.ForeignKey(
                        name: "fk_notifications_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "rule_presets",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    owner_user_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    time_limit_minutes = table.Column<int>(type: "INTEGER", nullable: true),
                    question_count = table.Column<int>(type: "INTEGER", nullable: true),
                    hints_enabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    shuffle_questions = table.Column<bool>(type: "INTEGER", nullable: false),
                    shuffle_options = table.Column<bool>(type: "INTEGER", nullable: false),
                    max_attempts = table.Column<int>(type: "INTEGER", nullable: true),
                    pass_mark_percent = table.Column<int>(type: "INTEGER", nullable: true),
                    show_answers = table.Column<string>(type: "TEXT", nullable: false),
                    is_default = table.Column<bool>(type: "INTEGER", nullable: false),
                    cat_mode = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rule_presets", x => x.id);
                    table.CheckConstraint("ck_rule_presets_max_attempts", "max_attempts > 0");
                    table.CheckConstraint("ck_rule_presets_pass_mark_percent", "pass_mark_percent BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_rule_presets_question_count", "question_count > 0");
                    table.CheckConstraint("ck_rule_presets_show_answers", "show_answers IN ('AfterEach', 'AfterSubmit', 'Never')");
                    table.CheckConstraint("ck_rule_presets_time_limit_minutes", "time_limit_minutes > 0");
                    table.ForeignKey(
                        name: "fk_rule_presets_users_owner_user_id",
                        column: x => x.owner_user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "saved_payment_methods",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    gateway = table.Column<string>(type: "TEXT", nullable: false),
                    type = table.Column<string>(type: "TEXT", nullable: false),
                    display_label = table.Column<string>(type: "TEXT", nullable: false),
                    gateway_token = table.Column<string>(type: "TEXT", nullable: false),
                    is_active = table.Column<bool>(type: "INTEGER", nullable: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_saved_payment_methods", x => x.id);
                    table.CheckConstraint("ck_saved_payment_methods_gateway", "gateway = 'DOKU'");
                    table.CheckConstraint("ck_saved_payment_methods_type", "type IN ('CreditCard', 'DirectDebit')");
                    table.ForeignKey(
                        name: "fk_saved_payment_methods_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "user_claims",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    claim_type = table.Column<string>(type: "TEXT", nullable: true),
                    claim_value = table.Column<string>(type: "TEXT", nullable: true)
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
                name: "user_devices",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    device_key = table.Column<Guid>(type: "TEXT", nullable: false),
                    label = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    last_sign_in_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    revoked_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    pushed_out = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_devices", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_devices_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_logins",
                columns: table => new
                {
                    login_provider = table.Column<string>(type: "TEXT", nullable: false),
                    provider_key = table.Column<string>(type: "TEXT", nullable: false),
                    provider_display_name = table.Column<string>(type: "TEXT", nullable: true),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false)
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
                name: "user_roles",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    role_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_roles", x => new { x.user_id, x.role_id });
                    table.ForeignKey(
                        name: "fk_user_roles_asp_net_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_roles_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_tokens",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    login_provider = table.Column<string>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    value = table.Column<string>(type: "TEXT", nullable: true)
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
                name: "questions",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    owner_user_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    topic_id = table.Column<long>(type: "INTEGER", nullable: false),
                    question_type = table.Column<string>(type: "TEXT", nullable: false),
                    text = table.Column<string>(type: "TEXT", nullable: false),
                    explanation = table.Column<string>(type: "TEXT", nullable: false),
                    key_fact = table.Column<string>(type: "TEXT", nullable: true),
                    hint = table.Column<string>(type: "TEXT", nullable: true),
                    difficulty = table.Column<short>(type: "INTEGER", nullable: true),
                    source_note = table.Column<string>(type: "TEXT", nullable: true),
                    origin = table.Column<string>(type: "TEXT", nullable: true),
                    source_url = table.Column<string>(type: "TEXT", nullable: true),
                    variant_group_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    updated_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_questions", x => x.id);
                    table.CheckConstraint("ck_questions_difficulty", "difficulty BETWEEN 1 AND 5");
                    table.CheckConstraint("ck_questions_origin", "origin IN ('Original', 'ThirdParty')");
                    table.CheckConstraint("ck_questions_question_type", "question_type IN ('SingleChoice', 'MultiSelect', 'TrueFalse')");
                    table.CheckConstraint("ck_questions_status", "status IN ('Draft', 'Active', 'Retired')");
                    table.ForeignKey(
                        name: "fk_questions_topics_topic_id",
                        column: x => x.topic_id,
                        principalTable: "topics",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_questions_users_owner_user_id",
                        column: x => x.owner_user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "class_members",
                columns: table => new
                {
                    classroom_id = table.Column<long>(type: "INTEGER", nullable: false),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    joined_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    removed_at = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_class_members", x => new { x.classroom_id, x.user_id });
                    table.ForeignKey(
                        name: "fk_class_members_classrooms_classroom_id",
                        column: x => x.classroom_id,
                        principalTable: "classrooms",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_class_members_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "exams",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    owner_user_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    owner_kind = table.Column<string>(type: "TEXT", nullable: false),
                    subject_id = table.Column<long>(type: "INTEGER", nullable: true),
                    rule_preset_id = table.Column<long>(type: "INTEGER", nullable: false),
                    title = table.Column<string>(type: "TEXT", nullable: false),
                    description = table.Column<string>(type: "TEXT", nullable: true),
                    is_free = table.Column<bool>(type: "INTEGER", nullable: false),
                    price_idr = table.Column<long>(type: "INTEGER", nullable: true),
                    original_price_idr = table.Column<long>(type: "INTEGER", nullable: true),
                    access_days = table.Column<int>(type: "INTEGER", nullable: true),
                    own_question_allowance = table.Column<int>(type: "INTEGER", nullable: false),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    scoring_scheme = table.Column<string>(type: "TEXT", nullable: false),
                    is_shared = table.Column<bool>(type: "INTEGER", nullable: false),
                    share_token = table.Column<string>(type: "TEXT", nullable: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_exams", x => x.id);
                    table.CheckConstraint("ck_exams_access_days", "access_days > 0");
                    table.CheckConstraint("ck_exams_original_price_idr", "original_price_idr IS NULL OR (price_idr IS NOT NULL AND original_price_idr > price_idr)");
                    table.CheckConstraint("ck_exams_own_question_allowance", "own_question_allowance >= 0");
                    table.CheckConstraint("ck_exams_owner", "(owner_kind = 'App') = (owner_user_id IS NULL)");
                    table.CheckConstraint("ck_exams_owner_kind", "owner_kind IN ('App', 'Teacher', 'Learner')");
                    table.CheckConstraint("ck_exams_price_app_only", "owner_kind = 'App' OR price_idr IS NULL");
                    table.CheckConstraint("ck_exams_price_idr", "price_idr >= 0");
                    table.CheckConstraint("ck_exams_scoring_scheme", "scoring_scheme IN ('Standard', 'Skd')");
                    table.CheckConstraint("ck_exams_shared_has_token", "NOT is_shared OR share_token IS NOT NULL");
                    table.CheckConstraint("ck_exams_status", "status IN ('Draft', 'Published', 'Unpublished', 'TakenDown')");
                    table.ForeignKey(
                        name: "fk_exams_rule_presets_rule_preset_id",
                        column: x => x.rule_preset_id,
                        principalTable: "rule_presets",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_exams_subjects_subject_id",
                        column: x => x.subject_id,
                        principalTable: "subjects",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_exams_users_owner_user_id",
                        column: x => x.owner_user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "subscriptions",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    plan_id = table.Column<long>(type: "INTEGER", nullable: false),
                    plan_price_id = table.Column<long>(type: "INTEGER", nullable: false),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    current_period_start = table.Column<DateTime>(type: "TEXT", nullable: true),
                    current_period_end = table.Column<DateTime>(type: "TEXT", nullable: true),
                    renewal_mode = table.Column<string>(type: "TEXT", nullable: false),
                    saved_payment_method_id = table.Column<long>(type: "INTEGER", nullable: true),
                    grace_until = table.Column<DateTime>(type: "TEXT", nullable: true),
                    reminder_7d_sent_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    reminder_1d_sent_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    gateway_subscription_id = table.Column<string>(type: "TEXT", nullable: true),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    extra_devices = table.Column<int>(type: "INTEGER", nullable: false),
                    pending_extra_devices = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_subscriptions", x => x.id);
                    table.CheckConstraint("ck_subscriptions_active_period", "status <> 'Active' OR (current_period_start IS NOT NULL AND current_period_end > current_period_start)");
                    table.CheckConstraint("ck_subscriptions_auto_debit_method", "renewal_mode = 'Manual' OR saved_payment_method_id IS NOT NULL");
                    table.CheckConstraint("ck_subscriptions_extra_devices", "extra_devices BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_subscriptions_pending_extra_devices", "pending_extra_devices IS NULL OR pending_extra_devices BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_subscriptions_renewal_mode", "renewal_mode IN ('Manual', 'AutoDebit')");
                    table.CheckConstraint("ck_subscriptions_status", "status IN ('AwaitingPayment', 'Active', 'Expired', 'Abandoned', 'Refunded')");
                    table.ForeignKey(
                        name: "fk_subscriptions_plan_prices_plan_price_id_plan_id",
                        columns: x => new { x.plan_price_id, x.plan_id },
                        principalTable: "plan_prices",
                        principalColumns: new[] { "id", "plan_id" });
                    table.ForeignKey(
                        name: "fk_subscriptions_plans_plan_id",
                        column: x => x.plan_id,
                        principalTable: "plans",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_subscriptions_saved_payment_methods_saved_payment_method_id",
                        column: x => x.saved_payment_method_id,
                        principalTable: "saved_payment_methods",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_subscriptions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "question_options",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    question_id = table.Column<long>(type: "INTEGER", nullable: false),
                    text = table.Column<string>(type: "TEXT", nullable: false),
                    is_correct = table.Column<bool>(type: "INTEGER", nullable: false),
                    sort_order = table.Column<int>(type: "INTEGER", nullable: false),
                    points = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_question_options", x => x.id);
                    table.CheckConstraint("ck_question_options_points", "points BETWEEN 0 AND 5");
                    table.ForeignKey(
                        name: "fk_question_options_questions_question_id",
                        column: x => x.question_id,
                        principalTable: "questions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "question_stats",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    question_id = table.Column<long>(type: "INTEGER", nullable: false),
                    correct_count = table.Column<int>(type: "INTEGER", nullable: false),
                    wrong_count = table.Column<int>(type: "INTEGER", nullable: false),
                    marked_count = table.Column<int>(type: "INTEGER", nullable: false),
                    updated_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_question_stats", x => x.id);
                    table.CheckConstraint("ck_question_stats_correct_count", "correct_count >= 0");
                    table.CheckConstraint("ck_question_stats_marked_count", "marked_count >= 0");
                    table.CheckConstraint("ck_question_stats_wrong_count", "wrong_count >= 0");
                    table.ForeignKey(
                        name: "fk_question_stats_questions_question_id",
                        column: x => x.question_id,
                        principalTable: "questions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "review_cards",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    question_id = table.Column<long>(type: "INTEGER", nullable: false),
                    state = table.Column<string>(type: "TEXT", nullable: false),
                    due_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    interval_days = table.Column<double>(type: "REAL", nullable: false),
                    ease_factor = table.Column<double>(type: "REAL", nullable: false),
                    repetitions = table.Column<int>(type: "INTEGER", nullable: false),
                    lapses = table.Column<int>(type: "INTEGER", nullable: false),
                    last_reviewed_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    is_bookmarked = table.Column<bool>(type: "INTEGER", nullable: false),
                    note = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_review_cards", x => x.id);
                    table.CheckConstraint("ck_review_cards_ease_factor", "ease_factor > 0");
                    table.CheckConstraint("ck_review_cards_interval_days", "interval_days >= 0");
                    table.CheckConstraint("ck_review_cards_lapses", "lapses >= 0");
                    table.CheckConstraint("ck_review_cards_repetitions", "repetitions >= 0");
                    table.CheckConstraint("ck_review_cards_state", "state IN ('New', 'Learning', 'Review', 'Memorized')");
                    table.ForeignKey(
                        name: "fk_review_cards_questions_question_id",
                        column: x => x.question_id,
                        principalTable: "questions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_review_cards_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "class_assignments",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    classroom_id = table.Column<long>(type: "INTEGER", nullable: false),
                    exam_id = table.Column<long>(type: "INTEGER", nullable: false),
                    rule_preset_id = table.Column<long>(type: "INTEGER", nullable: false),
                    opens_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    closes_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_class_assignments", x => x.id);
                    table.CheckConstraint("ck_class_assignments_window", "closes_at > opens_at");
                    table.ForeignKey(
                        name: "fk_class_assignments_classrooms_classroom_id",
                        column: x => x.classroom_id,
                        principalTable: "classrooms",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_class_assignments_exams_exam_id",
                        column: x => x.exam_id,
                        principalTable: "exams",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_class_assignments_rule_presets_rule_preset_id",
                        column: x => x.rule_preset_id,
                        principalTable: "rule_presets",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "content_reports",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    reporter_user_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    question_id = table.Column<long>(type: "INTEGER", nullable: true),
                    exam_id = table.Column<long>(type: "INTEGER", nullable: true),
                    reason = table.Column<string>(type: "TEXT", nullable: false),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    resolved_by_user_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    resolved_at = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_content_reports", x => x.id);
                    table.CheckConstraint("ck_content_reports_status", "status IN ('Open', 'Fixed', 'TakenDown', 'Rejected')");
                    table.CheckConstraint("ck_content_reports_target", "(question_id IS NOT NULL) + (exam_id IS NOT NULL) >= 1");
                    table.ForeignKey(
                        name: "fk_content_reports_exams_exam_id",
                        column: x => x.exam_id,
                        principalTable: "exams",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_content_reports_questions_question_id",
                        column: x => x.question_id,
                        principalTable: "questions",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_content_reports_users_reporter_user_id",
                        column: x => x.reporter_user_id,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_content_reports_users_resolved_by_user_id",
                        column: x => x.resolved_by_user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "exam_purchases",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    exam_id = table.Column<long>(type: "INTEGER", nullable: false),
                    price_paid_idr = table.Column<long>(type: "INTEGER", nullable: false),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    purchased_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    access_expires_at = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_exam_purchases", x => x.id);
                    table.CheckConstraint("ck_exam_purchases_active_paid", "status <> 'Active' OR (purchased_at IS NOT NULL AND access_expires_at IS NOT NULL)");
                    table.CheckConstraint("ck_exam_purchases_price_paid_idr", "price_paid_idr >= 0");
                    table.CheckConstraint("ck_exam_purchases_status", "status IN ('AwaitingPayment', 'Active', 'Expired', 'Abandoned', 'Refunded')");
                    table.ForeignKey(
                        name: "fk_exam_purchases_exams_exam_id",
                        column: x => x.exam_id,
                        principalTable: "exams",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_exam_purchases_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "exam_questions",
                columns: table => new
                {
                    exam_id = table.Column<long>(type: "INTEGER", nullable: false),
                    question_id = table.Column<long>(type: "INTEGER", nullable: false),
                    sort_order = table.Column<int>(type: "INTEGER", nullable: false),
                    is_trial = table.Column<bool>(type: "INTEGER", nullable: false),
                    tryout_set = table.Column<short>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_exam_questions", x => new { x.exam_id, x.question_id });
                    table.CheckConstraint("ck_exam_questions_tryout_set", "tryout_set BETWEEN 1 AND 10");
                    table.ForeignKey(
                        name: "fk_exam_questions_exams_exam_id",
                        column: x => x.exam_id,
                        principalTable: "exams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_exam_questions_questions_question_id",
                        column: x => x.question_id,
                        principalTable: "questions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "leaderboard_settings",
                columns: table => new
                {
                    exam_id = table.Column<long>(type: "INTEGER", nullable: false),
                    enabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    weekly_reset = table.Column<bool>(type: "INTEGER", nullable: false),
                    award_rank1 = table.Column<bool>(type: "INTEGER", nullable: false),
                    award_top3 = table.Column<bool>(type: "INTEGER", nullable: false),
                    award_top10 = table.Column<bool>(type: "INTEGER", nullable: false),
                    min_score_percent = table.Column<int>(type: "INTEGER", nullable: true),
                    min_participants = table.Column<int>(type: "INTEGER", nullable: true),
                    counts_since = table.Column<DateTime>(type: "TEXT", nullable: true),
                    weekly_awarded_through = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    updated_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    updated_by_user_id = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_leaderboard_settings", x => x.exam_id);
                    table.CheckConstraint("ck_leaderboard_settings_min_participants", "min_participants IS NULL OR min_participants >= 1");
                    table.CheckConstraint("ck_leaderboard_settings_min_score", "min_score_percent IS NULL OR min_score_percent BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "fk_leaderboard_settings_asp_net_users_updated_by_user_id",
                        column: x => x.updated_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_leaderboard_settings_exams_exam_id",
                        column: x => x.exam_id,
                        principalTable: "exams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "study_goals",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    exam_id = table.Column<long>(type: "INTEGER", nullable: false),
                    exam_date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    updated_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    archived_at = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_study_goals", x => x.id);
                    table.ForeignKey(
                        name: "fk_study_goals_exams_exam_id",
                        column: x => x.exam_id,
                        principalTable: "exams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_study_goals_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "upcoming_tests",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    slug = table.Column<string>(type: "TEXT", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    organizer = table.Column<string>(type: "TEXT", nullable: false),
                    category = table.Column<string>(type: "TEXT", nullable: false),
                    summary = table.Column<string>(type: "TEXT", nullable: true),
                    registration_opens_on = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    test_starts_on = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    schedule_status = table.Column<string>(type: "TEXT", nullable: false),
                    schedule_note = table.Column<string>(type: "TEXT", nullable: true),
                    outline = table.Column<string>(type: "TEXT", nullable: true),
                    source_url = table.Column<string>(type: "TEXT", nullable: true),
                    exam_id = table.Column<long>(type: "INTEGER", nullable: true),
                    is_published = table.Column<bool>(type: "INTEGER", nullable: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    updated_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_upcoming_tests", x => x.id);
                    table.CheckConstraint("ck_upcoming_tests_category", "category IN ('Cpns', 'Pppk', 'Kedinasan', 'Bumn', 'TniPolri', 'Banking', 'Other')");
                    table.CheckConstraint("ck_upcoming_tests_schedule_status", "schedule_status IN ('Official', 'Estimated', 'NotAnnounced')");
                    table.ForeignKey(
                        name: "fk_upcoming_tests_exams_exam_id",
                        column: x => x.exam_id,
                        principalTable: "exams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "user_badges",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    code = table.Column<string>(type: "TEXT", nullable: false),
                    exam_id = table.Column<long>(type: "INTEGER", nullable: true),
                    week_start = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    awarded_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_badges", x => x.id);
                    table.CheckConstraint("ck_user_badges_code", "code IN ('Rank1', 'Top3', 'Top10', 'FirstSteps', 'Questions100', 'Questions500', 'Questions1000', 'Sharpshooter', 'PassedSimulation', 'Streak3', 'Streak7', 'Streak30', 'Flashcards50', 'Flashcards250', 'ClassJoined', 'DailyGoal7', 'DailyGoal30')");
                    table.ForeignKey(
                        name: "fk_user_badges_exams_exam_id",
                        column: x => x.exam_id,
                        principalTable: "exams",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_user_badges_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "review_logs",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    review_card_id = table.Column<long>(type: "INTEGER", nullable: false),
                    rating = table.Column<string>(type: "TEXT", nullable: false),
                    interval_before_days = table.Column<double>(type: "REAL", nullable: false),
                    interval_after_days = table.Column<double>(type: "REAL", nullable: false),
                    reviewed_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_review_logs", x => x.id);
                    table.CheckConstraint("ck_review_logs_rating", "rating IN ('Forgot', 'Hard', 'Good', 'Easy')");
                    table.ForeignKey(
                        name: "fk_review_logs_review_cards_review_card_id",
                        column: x => x.review_card_id,
                        principalTable: "review_cards",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "attempts",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    guest_name = table.Column<string>(type: "TEXT", nullable: true),
                    guest_token = table.Column<Guid>(type: "TEXT", nullable: true),
                    exam_id = table.Column<long>(type: "INTEGER", nullable: true),
                    class_assignment_id = table.Column<long>(type: "INTEGER", nullable: true),
                    source = table.Column<string>(type: "TEXT", nullable: false),
                    mode = table.Column<string>(type: "TEXT", nullable: false),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    rules_snapshot = table.Column<string>(type: "TEXT", nullable: false),
                    started_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    last_saved_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    submitted_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    time_spent_seconds = table.Column<int>(type: "INTEGER", nullable: false),
                    correct_count = table.Column<int>(type: "INTEGER", nullable: false),
                    total_count = table.Column<int>(type: "INTEGER", nullable: false),
                    score_percent = table.Column<double>(type: "REAL", nullable: true),
                    passed = table.Column<bool>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_attempts", x => x.id);
                    table.CheckConstraint("ck_attempts_correct_count", "correct_count >= 0");
                    table.CheckConstraint("ck_attempts_correct_within_total", "correct_count <= total_count");
                    table.CheckConstraint("ck_attempts_exam_required", "source NOT IN ('Exam', 'Trial', 'Shared') OR exam_id IS NOT NULL");
                    table.CheckConstraint("ck_attempts_mode", "mode IN ('Practice', 'Simulation', 'Flashcard')");
                    table.CheckConstraint("ck_attempts_score_percent", "score_percent BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_attempts_source", "source IN ('Exam', 'Trial', 'Shared', 'WrongOnly', 'Review', 'CustomMix', 'DailyDrill', 'StudyPlan')");
                    table.CheckConstraint("ck_attempts_status", "status IN ('InProgress', 'Submitted', 'Expired')");
                    table.CheckConstraint("ck_attempts_submitted_at", "status <> 'Submitted' OR submitted_at IS NOT NULL");
                    table.CheckConstraint("ck_attempts_taker", "user_id IS NOT NULL OR source = 'Trial' OR (source = 'Shared' AND guest_name IS NOT NULL)");
                    table.CheckConstraint("ck_attempts_time_spent_seconds", "time_spent_seconds >= 0");
                    table.CheckConstraint("ck_attempts_total_count", "total_count >= 0");
                    table.ForeignKey(
                        name: "fk_attempts_class_assignments_class_assignment_id",
                        column: x => x.class_assignment_id,
                        principalTable: "class_assignments",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_attempts_exams_exam_id",
                        column: x => x.exam_id,
                        principalTable: "exams",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_attempts_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "payments",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    order_number = table.Column<string>(type: "TEXT", nullable: false),
                    user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    subscription_id = table.Column<long>(type: "INTEGER", nullable: true),
                    exam_purchase_id = table.Column<long>(type: "INTEGER", nullable: true),
                    promo_code_id = table.Column<long>(type: "INTEGER", nullable: true),
                    saved_payment_method_id = table.Column<long>(type: "INTEGER", nullable: true),
                    amount_idr = table.Column<long>(type: "INTEGER", nullable: false),
                    discount_idr = table.Column<long>(type: "INTEGER", nullable: false),
                    tax_idr = table.Column<long>(type: "INTEGER", nullable: false),
                    gateway_fee_idr = table.Column<long>(type: "INTEGER", nullable: true),
                    gateway = table.Column<string>(type: "TEXT", nullable: false),
                    method = table.Column<string>(type: "TEXT", nullable: false),
                    channel = table.Column<string>(type: "TEXT", nullable: true),
                    va_number = table.Column<string>(type: "TEXT", nullable: true),
                    qr_string = table.Column<string>(type: "TEXT", nullable: true),
                    deeplink_url = table.Column<string>(type: "TEXT", nullable: true),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    expires_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    invoice_number = table.Column<string>(type: "TEXT", nullable: false),
                    gateway_request_id = table.Column<string>(type: "TEXT", nullable: true),
                    is_late_payment = table.Column<bool>(type: "INTEGER", nullable: false),
                    failure_reason = table.Column<string>(type: "TEXT", nullable: true),
                    retry_count = table.Column<int>(type: "INTEGER", nullable: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    paid_at = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payments", x => x.id);
                    table.CheckConstraint("ck_payments_amount_idr", "amount_idr >= 0");
                    table.CheckConstraint("ck_payments_discount_idr", "discount_idr >= 0");
                    table.CheckConstraint("ck_payments_gateway", "gateway = 'DOKU'");
                    table.CheckConstraint("ck_payments_gateway_fee_idr", "gateway_fee_idr >= 0");
                    table.CheckConstraint("ck_payments_method", "method IN ('QRIS', 'VirtualAccount', 'EWallet', 'CreditCard')");
                    table.CheckConstraint("ck_payments_one_item", "(subscription_id IS NOT NULL) + (exam_purchase_id IS NOT NULL) = 1");
                    table.CheckConstraint("ck_payments_paid_at", "status NOT IN ('Paid', 'Refunded') OR paid_at IS NOT NULL");
                    table.CheckConstraint("ck_payments_qr_string", "method <> 'QRIS' OR status <> 'Pending' OR qr_string IS NOT NULL");
                    table.CheckConstraint("ck_payments_retry_count", "retry_count >= 0");
                    table.CheckConstraint("ck_payments_status", "status IN ('Pending', 'Paid', 'Expired', 'Canceled', 'Failed', 'Refunded')");
                    table.CheckConstraint("ck_payments_tax_idr", "tax_idr >= 0");
                    table.CheckConstraint("ck_payments_va_number", "method <> 'VirtualAccount' OR status <> 'Pending' OR va_number IS NOT NULL");
                    table.ForeignKey(
                        name: "fk_payments_exam_purchases_exam_purchase_id",
                        column: x => x.exam_purchase_id,
                        principalTable: "exam_purchases",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_payments_promo_codes_promo_code_id",
                        column: x => x.promo_code_id,
                        principalTable: "promo_codes",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_payments_saved_payment_methods_saved_payment_method_id",
                        column: x => x.saved_payment_method_id,
                        principalTable: "saved_payment_methods",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_payments_subscriptions_subscription_id",
                        column: x => x.subscription_id,
                        principalTable: "subscriptions",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_payments_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "attempt_items",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    attempt_id = table.Column<long>(type: "INTEGER", nullable: false),
                    question_id = table.Column<long>(type: "INTEGER", nullable: false),
                    position = table.Column<int>(type: "INTEGER", nullable: false),
                    option_order = table.Column<string>(type: "TEXT", nullable: true),
                    is_answered = table.Column<bool>(type: "INTEGER", nullable: false),
                    is_correct = table.Column<bool>(type: "INTEGER", nullable: false),
                    is_flagged = table.Column<bool>(type: "INTEGER", nullable: false),
                    was_flagged = table.Column<bool>(type: "INTEGER", nullable: false),
                    hint_used = table.Column<bool>(type: "INTEGER", nullable: false),
                    time_spent_seconds = table.Column<int>(type: "INTEGER", nullable: false),
                    answered_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    checked_at = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_attempt_items", x => x.id);
                    table.CheckConstraint("ck_attempt_items_time_spent_seconds", "time_spent_seconds >= 0");
                    table.ForeignKey(
                        name: "fk_attempt_items_attempts_attempt_id",
                        column: x => x.attempt_id,
                        principalTable: "attempts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_attempt_items_questions_question_id",
                        column: x => x.question_id,
                        principalTable: "questions",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "payment_webhook_events",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    gateway = table.Column<string>(type: "TEXT", nullable: false),
                    gateway_event_id = table.Column<string>(type: "TEXT", nullable: false),
                    payment_id = table.Column<long>(type: "INTEGER", nullable: true),
                    payload = table.Column<string>(type: "TEXT", nullable: false),
                    signature_valid = table.Column<bool>(type: "INTEGER", nullable: false),
                    received_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    processed_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    processing_error = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_webhook_events", x => x.id);
                    table.CheckConstraint("ck_payment_webhook_events_gateway", "gateway = 'DOKU'");
                    table.ForeignKey(
                        name: "fk_payment_webhook_events_payments_payment_id",
                        column: x => x.payment_id,
                        principalTable: "payments",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "refunds",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    payment_id = table.Column<long>(type: "INTEGER", nullable: false),
                    amount_idr = table.Column<long>(type: "INTEGER", nullable: false),
                    reason = table.Column<string>(type: "TEXT", nullable: false),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    is_auto_approved = table.Column<bool>(type: "INTEGER", nullable: false),
                    refund_route = table.Column<string>(type: "TEXT", nullable: true),
                    refund_link_url = table.Column<string>(type: "TEXT", nullable: true),
                    refund_link_expires_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    attempt_count = table.Column<int>(type: "INTEGER", nullable: false),
                    requested_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    decided_by_user_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    decided_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    gateway_refund_id = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_refunds", x => x.id);
                    table.CheckConstraint("ck_refunds_amount_idr", "amount_idr > 0");
                    table.CheckConstraint("ck_refunds_attempt_count", "attempt_count >= 0");
                    table.CheckConstraint("ck_refunds_link_required", "status <> 'AwaitingDetails' OR refund_link_url IS NOT NULL");
                    table.CheckConstraint("ck_refunds_refund_route", "refund_route IN ('DirectToPayerApp', 'RefundLink')");
                    table.CheckConstraint("ck_refunds_route_required", "status IN ('Requested', 'Rejected') OR refund_route IS NOT NULL");
                    table.CheckConstraint("ck_refunds_status", "status IN ('Requested', 'Approved', 'Rejected', 'AwaitingDetails', 'SentToDoku', 'Completed', 'Failed')");
                    table.ForeignKey(
                        name: "fk_refunds_payments_payment_id",
                        column: x => x.payment_id,
                        principalTable: "payments",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_refunds_users_decided_by_user_id",
                        column: x => x.decided_by_user_id,
                        principalTable: "users",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "attempt_item_options",
                columns: table => new
                {
                    attempt_item_id = table.Column<long>(type: "INTEGER", nullable: false),
                    question_option_id = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_attempt_item_options", x => new { x.attempt_item_id, x.question_option_id });
                    table.ForeignKey(
                        name: "fk_attempt_item_options_attempt_items_attempt_item_id",
                        column: x => x.attempt_item_id,
                        principalTable: "attempt_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_attempt_item_options_question_options_question_option_id",
                        column: x => x.question_option_id,
                        principalTable: "question_options",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_attempt_item_options_question_option_id",
                table: "attempt_item_options",
                column: "question_option_id");

            migrationBuilder.CreateIndex(
                name: "ix_attempt_items_attempt_id_position",
                table: "attempt_items",
                columns: new[] { "attempt_id", "position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_attempt_items_attempt_id_question_id",
                table: "attempt_items",
                columns: new[] { "attempt_id", "question_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_attempt_items_question_id",
                table: "attempt_items",
                column: "question_id");

            migrationBuilder.CreateIndex(
                name: "ix_attempts_class_assignment_id",
                table: "attempts",
                column: "class_assignment_id");

            migrationBuilder.CreateIndex(
                name: "ix_attempts_exam_id",
                table: "attempts",
                column: "exam_id");

            migrationBuilder.CreateIndex(
                name: "ix_attempts_guest_token",
                table: "attempts",
                column: "guest_token",
                filter: "guest_token IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_attempts_user",
                table: "attempts",
                columns: new[] { "user_id", "started_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_actor",
                table: "audit_logs",
                columns: new[] { "actor_user_id", "created_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_entity",
                table: "audit_logs",
                columns: new[] { "entity_name", "entity_id", "created_at" },
                descending: new[] { false, false, true });

            migrationBuilder.CreateIndex(
                name: "ix_class_assignments_classroom",
                table: "class_assignments",
                column: "classroom_id");

            migrationBuilder.CreateIndex(
                name: "ix_class_assignments_exam",
                table: "class_assignments",
                column: "exam_id");

            migrationBuilder.CreateIndex(
                name: "ix_class_assignments_rule_preset",
                table: "class_assignments",
                column: "rule_preset_id");

            migrationBuilder.CreateIndex(
                name: "ix_class_members_user",
                table: "class_members",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_classrooms_invite_code",
                table: "classrooms",
                column: "invite_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_classrooms_teacher",
                table: "classrooms",
                column: "teacher_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_content_reports_exam_id",
                table: "content_reports",
                column: "exam_id");

            migrationBuilder.CreateIndex(
                name: "ix_content_reports_open",
                table: "content_reports",
                column: "created_at",
                filter: "status = 'Open'");

            migrationBuilder.CreateIndex(
                name: "ix_content_reports_question_id",
                table: "content_reports",
                column: "question_id");

            migrationBuilder.CreateIndex(
                name: "ix_content_reports_reporter_user_id",
                table: "content_reports",
                column: "reporter_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_content_reports_resolved_by_user_id",
                table: "content_reports",
                column: "resolved_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_exam_purchases_exam_id",
                table: "exam_purchases",
                column: "exam_id");

            migrationBuilder.CreateIndex(
                name: "ux_exam_purchases_one_per_exam",
                table: "exam_purchases",
                columns: new[] { "user_id", "exam_id" },
                unique: true,
                filter: "status NOT IN ('Abandoned', 'Refunded')");

            migrationBuilder.CreateIndex(
                name: "ix_exam_questions_question_id",
                table: "exam_questions",
                column: "question_id");

            migrationBuilder.CreateIndex(
                name: "ix_exam_questions_trial",
                table: "exam_questions",
                column: "exam_id",
                filter: "is_trial");

            migrationBuilder.CreateIndex(
                name: "ix_exams_catalog",
                table: "exams",
                columns: new[] { "status", "subject_id" },
                filter: "owner_kind = 'App'");

            migrationBuilder.CreateIndex(
                name: "ix_exams_owner_user_id",
                table: "exams",
                column: "owner_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_exams_rule_preset_id",
                table: "exams",
                column: "rule_preset_id");

            migrationBuilder.CreateIndex(
                name: "ix_exams_share_token",
                table: "exams",
                column: "share_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_exams_subject_id",
                table: "exams",
                column: "subject_id");

            migrationBuilder.CreateIndex(
                name: "ix_leaderboard_settings_updated_by_user_id",
                table: "leaderboard_settings",
                column: "updated_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_notifications_queue",
                table: "notifications",
                column: "scheduled_at",
                filter: "status = 'Queued'");

            migrationBuilder.CreateIndex(
                name: "ix_notifications_user",
                table: "notifications",
                columns: new[] { "user_id", "scheduled_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_payment_webhook_events_gateway_gateway_event_id",
                table: "payment_webhook_events",
                columns: new[] { "gateway", "gateway_event_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_webhook_events_payment",
                table: "payment_webhook_events",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_invoice_number",
                table: "payments",
                column: "invoice_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payments_order_number",
                table: "payments",
                column: "order_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payments_pending_deadline",
                table: "payments",
                column: "expires_at",
                filter: "status = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "ix_payments_promo",
                table: "payments",
                column: "promo_code_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_saved_method",
                table: "payments",
                column: "saved_payment_method_id");

            migrationBuilder.CreateIndex(
                name: "ix_payments_user",
                table: "payments",
                columns: new[] { "user_id", "created_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ux_payments_one_pending_exam_purchase",
                table: "payments",
                column: "exam_purchase_id",
                unique: true,
                filter: "status = 'Pending' AND exam_purchase_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_payments_one_pending_subscription",
                table: "payments",
                column: "subscription_id",
                unique: true,
                filter: "status = 'Pending' AND subscription_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_plan_prices_plan_id_duration_months",
                table: "plan_prices",
                columns: new[] { "plan_id", "duration_months" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_plans_code",
                table: "plans",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_question_options_question_id",
                table: "question_options",
                column: "question_id");

            migrationBuilder.CreateIndex(
                name: "ix_question_stats_question_id",
                table: "question_stats",
                column: "question_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_questions_owner_user_id",
                table: "questions",
                column: "owner_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_questions_topic_id",
                table: "questions",
                column: "topic_id");

            migrationBuilder.CreateIndex(
                name: "ix_questions_variant_group_id",
                table: "questions",
                column: "variant_group_id",
                filter: "variant_group_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_refunds_decided_by",
                table: "refunds",
                column: "decided_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_refunds_open",
                table: "refunds",
                column: "status",
                filter: "status IN ('Requested', 'AwaitingDetails', 'Failed')");

            migrationBuilder.CreateIndex(
                name: "ix_refunds_payment",
                table: "refunds",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "ix_review_cards_due",
                table: "review_cards",
                columns: new[] { "user_id", "due_at" });

            migrationBuilder.CreateIndex(
                name: "ix_review_cards_question_id",
                table: "review_cards",
                column: "question_id");

            migrationBuilder.CreateIndex(
                name: "ix_review_cards_user_id_question_id",
                table: "review_cards",
                columns: new[] { "user_id", "question_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_review_logs_card",
                table: "review_logs",
                columns: new[] { "review_card_id", "reviewed_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_role_claims_role_id",
                table: "role_claims",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ix_roles_name",
                table: "roles",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "roles",
                column: "normalized_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_rule_presets_owner_user_id",
                table: "rule_presets",
                column: "owner_user_id");

            migrationBuilder.CreateIndex(
                name: "ux_rule_presets_one_system_default",
                table: "rule_presets",
                column: "is_default",
                unique: true,
                filter: "is_default AND owner_user_id IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_saved_payment_methods_user",
                table: "saved_payment_methods",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_study_goals_exam_id",
                table: "study_goals",
                column: "exam_id");

            migrationBuilder.CreateIndex(
                name: "ux_study_goals_active",
                table: "study_goals",
                columns: new[] { "user_id", "exam_id" },
                unique: true,
                filter: "archived_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_subjects_name",
                table: "subjects",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_subscriptions_period_end",
                table: "subscriptions",
                column: "current_period_end",
                filter: "status = 'Active'");

            migrationBuilder.CreateIndex(
                name: "ix_subscriptions_plan_id",
                table: "subscriptions",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_subscriptions_plan_price_id_plan_id",
                table: "subscriptions",
                columns: new[] { "plan_price_id", "plan_id" });

            migrationBuilder.CreateIndex(
                name: "ix_subscriptions_saved_payment_method_id",
                table: "subscriptions",
                column: "saved_payment_method_id");

            migrationBuilder.CreateIndex(
                name: "ux_subscriptions_one_per_plan",
                table: "subscriptions",
                columns: new[] { "user_id", "plan_id" },
                unique: true,
                filter: "status NOT IN ('Abandoned', 'Refunded')");

            migrationBuilder.CreateIndex(
                name: "ix_topics_subject_id_name",
                table: "topics",
                columns: new[] { "subject_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_upcoming_tests_exam_id",
                table: "upcoming_tests",
                column: "exam_id");

            migrationBuilder.CreateIndex(
                name: "ix_upcoming_tests_is_published_test_starts_on",
                table: "upcoming_tests",
                columns: new[] { "is_published", "test_starts_on" });

            migrationBuilder.CreateIndex(
                name: "ix_upcoming_tests_slug",
                table: "upcoming_tests",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_badges_exam_id",
                table: "user_badges",
                column: "exam_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_badges_user_id_code_exam_id_week_start",
                table: "user_badges",
                columns: new[] { "user_id", "code", "exam_id", "week_start" });

            migrationBuilder.CreateIndex(
                name: "ix_user_claims_user_id",
                table: "user_claims",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_devices_user_id_device_key",
                table: "user_devices",
                columns: new[] { "user_id", "device_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_logins_user_id",
                table: "user_logins",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_role_id",
                table: "user_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "users",
                column: "normalized_email");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "users",
                column: "normalized_user_name",
                unique: true);

            // Indexes EF can't describe (CF-01, D-146): one account per email and one promo code per code, whatever the
            // case; and each badge once per user, exam and week, where a missing exam or week counts as one value.
            migrationBuilder.Sql("CREATE UNIQUE INDEX ux_users_email ON users (lower(email));");
            migrationBuilder.Sql("CREATE UNIQUE INDEX ux_promo_codes_code ON promo_codes (upper(code));");
            migrationBuilder.Sql("CREATE UNIQUE INDEX ux_user_badges_once ON user_badges (user_id, code, coalesce(exam_id, 0), coalesce(week_start, ''));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_user_badges_once;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_promo_codes_code;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_users_email;");

            migrationBuilder.DropTable(
                name: "attempt_item_options");

            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "class_members");

            migrationBuilder.DropTable(
                name: "content_reports");

            migrationBuilder.DropTable(
                name: "exam_questions");

            migrationBuilder.DropTable(
                name: "leaderboard_settings");

            migrationBuilder.DropTable(
                name: "notifications");

            migrationBuilder.DropTable(
                name: "payment_webhook_events");

            migrationBuilder.DropTable(
                name: "question_stats");

            migrationBuilder.DropTable(
                name: "refunds");

            migrationBuilder.DropTable(
                name: "review_logs");

            migrationBuilder.DropTable(
                name: "role_claims");

            migrationBuilder.DropTable(
                name: "study_goals");

            migrationBuilder.DropTable(
                name: "upcoming_tests");

            migrationBuilder.DropTable(
                name: "user_badges");

            migrationBuilder.DropTable(
                name: "user_claims");

            migrationBuilder.DropTable(
                name: "user_devices");

            migrationBuilder.DropTable(
                name: "user_logins");

            migrationBuilder.DropTable(
                name: "user_roles");

            migrationBuilder.DropTable(
                name: "user_tokens");

            migrationBuilder.DropTable(
                name: "attempt_items");

            migrationBuilder.DropTable(
                name: "question_options");

            migrationBuilder.DropTable(
                name: "payments");

            migrationBuilder.DropTable(
                name: "review_cards");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "attempts");

            migrationBuilder.DropTable(
                name: "exam_purchases");

            migrationBuilder.DropTable(
                name: "promo_codes");

            migrationBuilder.DropTable(
                name: "subscriptions");

            migrationBuilder.DropTable(
                name: "questions");

            migrationBuilder.DropTable(
                name: "class_assignments");

            migrationBuilder.DropTable(
                name: "plan_prices");

            migrationBuilder.DropTable(
                name: "saved_payment_methods");

            migrationBuilder.DropTable(
                name: "topics");

            migrationBuilder.DropTable(
                name: "classrooms");

            migrationBuilder.DropTable(
                name: "exams");

            migrationBuilder.DropTable(
                name: "plans");

            migrationBuilder.DropTable(
                name: "rule_presets");

            migrationBuilder.DropTable(
                name: "subjects");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
