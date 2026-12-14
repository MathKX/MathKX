using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace MathKX.Profiles.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "applied_writes",
                columns: table => new
                {
                    profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    write_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    applied_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    result = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_applied_writes", x => new { x.profile_id, x.write_id });
                    table.ForeignKey(
                        name: "fk_applied_writes_profiles_profile_id",
                        column: x => x.profile_id,
                        principalTable: "profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "check_runs",
                columns: table => new
                {
                    profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ordinal = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    provenance = table.Column<string>(type: "text", nullable: false),
                    check_id = table.Column<string>(type: "text", nullable: false),
                    check_version = table.Column<int>(type: "integer", nullable: false),
                    skill_id = table.Column<string>(type: "text", nullable: false),
                    questions = table.Column<string>(type: "jsonb", nullable: false),
                    position = table.Column<short>(type: "smallint", nullable: false),
                    switch_at = table.Column<short>(type: "smallint", nullable: true),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    finished_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    resume = table.Column<string>(type: "jsonb", nullable: true),
                    resume_seq = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_check_runs", x => new { x.profile_id, x.id });
                    table.ForeignKey(
                        name: "fk_check_runs_profiles_profile_id",
                        column: x => x.profile_id,
                        principalTable: "profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "lesson_views",
                columns: table => new
                {
                    profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ordinal = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    provenance = table.Column<string>(type: "text", nullable: false),
                    lesson_id = table.Column<string>(type: "text", nullable: false),
                    language = table.Column<string>(type: "text", nullable: false),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lesson_views", x => new { x.profile_id, x.id });
                    table.ForeignKey(
                        name: "fk_lesson_views_profiles_profile_id",
                        column: x => x.profile_id,
                        principalTable: "profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "practice_states",
                columns: table => new
                {
                    profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    state = table.Column<string>(type: "jsonb", nullable: false),
                    seq = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_practice_states", x => x.profile_id);
                    table.ForeignKey(
                        name: "fk_practice_states_profiles_profile_id",
                        column: x => x.profile_id,
                        principalTable: "profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "deliveries",
                columns: table => new
                {
                    profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ordinal = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    purpose = table.Column<string>(type: "text", nullable: false),
                    provenance = table.Column<string>(type: "text", nullable: false),
                    check_run_id = table.Column<string>(type: "character varying(64)", nullable: true),
                    position = table.Column<short>(type: "smallint", nullable: true),
                    definition_id = table.Column<string>(type: "text", nullable: false),
                    definition_version = table.Column<int>(type: "integer", nullable: false),
                    seed = table.Column<string>(type: "text", nullable: true),
                    generator_version = table.Column<int>(type: "integer", nullable: true),
                    validator_name = table.Column<string>(type: "text", nullable: false),
                    validator_version = table.Column<int>(type: "integer", nullable: false),
                    form = table.Column<string>(type: "text", nullable: false),
                    a = table.Column<int>(type: "integer", nullable: false),
                    b = table.Column<int>(type: "integer", nullable: false),
                    c = table.Column<int>(type: "integer", nullable: true),
                    d = table.Column<int>(type: "integer", nullable: true),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    origin_lesson_id = table.Column<string>(type: "text", nullable: true),
                    repeat_of = table.Column<string>(type: "text", nullable: true),
                    repeat_reason = table.Column<string>(type: "text", nullable: true),
                    events = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_deliveries", x => new { x.profile_id, x.id });
                    table.ForeignKey(
                        name: "fk_deliveries_check_runs_profile_id_check_run_id",
                        columns: x => new { x.profile_id, x.check_run_id },
                        principalTable: "check_runs",
                        principalColumns: new[] { "profile_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_deliveries_profiles_profile_id",
                        column: x => x.profile_id,
                        principalTable: "profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_check_runs_unfinished",
                table: "check_runs",
                columns: new[] { "profile_id", "skill_id" },
                unique: true,
                filter: "finished_at IS NULL AND ended_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_deliveries_definition_id_definition_version_seed",
                table: "deliveries",
                columns: new[] { "definition_id", "definition_version", "seed" });

            migrationBuilder.CreateIndex(
                name: "ix_deliveries_profile_id_check_run_id_position",
                table: "deliveries",
                columns: new[] { "profile_id", "check_run_id", "position" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "applied_writes");

            migrationBuilder.DropTable(
                name: "deliveries");

            migrationBuilder.DropTable(
                name: "lesson_views");

            migrationBuilder.DropTable(
                name: "practice_states");

            migrationBuilder.DropTable(
                name: "check_runs");
        }
    }
}
