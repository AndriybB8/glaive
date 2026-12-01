using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudyPlanner.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskCompletionAndPomodoroSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "completed_at",
                table: "tasks",
                type: "timestamp with time zone",
                nullable: true);

            // Zadania ukończone przed tą migracją nie mają daty ukończenia. Najbliższa znana to ostatnia zmiana –
            // bez tego ck_tasks_completed_at (niżej) odrzuciłby istniejące ukończone zadania.
            migrationBuilder.Sql("UPDATE tasks SET completed_at = updated_at WHERE status = 'Done';");

            migrationBuilder.CreateTable(
                name: "pomodoro_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ended_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    duration_seconds = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pomodoro_sessions", x => x.id);
                    table.CheckConstraint("ck_pomodoro_sessions_duration_seconds", "duration_seconds BETWEEN 1 AND 7200");
                    table.ForeignKey(
                        name: "fk_pomodoro_sessions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_tasks_schedule_id_completed_at",
                table: "tasks",
                columns: new[] { "schedule_id", "completed_at" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_tasks_completed_at",
                table: "tasks",
                sql: "(status = 'Done') = (completed_at IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "ux_pomodoro_sessions_user_id_ended_at",
                table: "pomodoro_sessions",
                columns: new[] { "user_id", "ended_at" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pomodoro_sessions");

            migrationBuilder.DropIndex(
                name: "ix_tasks_schedule_id_completed_at",
                table: "tasks");

            migrationBuilder.DropCheckConstraint(
                name: "ck_tasks_completed_at",
                table: "tasks");

            migrationBuilder.DropColumn(
                name: "completed_at",
                table: "tasks");
        }
    }
}
