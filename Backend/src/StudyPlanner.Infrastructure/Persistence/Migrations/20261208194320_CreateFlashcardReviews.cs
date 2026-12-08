using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudyPlanner.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreateFlashcardReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "flashcard_review_states",
                columns: table => new
                {
                    flashcard_id = table.Column<Guid>(type: "uuid", nullable: false),
                    repetitions = table.Column<int>(type: "integer", nullable: false),
                    interval_days = table.Column<int>(type: "integer", nullable: false),
                    ease_factor = table.Column<double>(type: "double precision", nullable: false),
                    due_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_reviewed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_flashcard_review_states", x => x.flashcard_id);
                    table.CheckConstraint("ck_flashcard_review_states_due_at", "due_at >= last_reviewed_at");
                    table.CheckConstraint("ck_flashcard_review_states_ease_factor", "ease_factor >= 1.3");
                    table.CheckConstraint("ck_flashcard_review_states_interval_days", "interval_days BETWEEN 0 AND 3650");
                    table.CheckConstraint("ck_flashcard_review_states_repetitions", "repetitions >= 0");
                    table.ForeignKey(
                        name: "fk_flashcard_review_states_flashcards_flashcard_id",
                        column: x => x.flashcard_id,
                        principalTable: "flashcards",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "flashcard_reviews",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    flashcard_id = table.Column<Guid>(type: "uuid", nullable: false),
                    known = table.Column<bool>(type: "boolean", nullable: false),
                    reviewed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    interval_days = table.Column<int>(type: "integer", nullable: false),
                    ease_factor = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_flashcard_reviews", x => x.id);
                    table.CheckConstraint("ck_flashcard_reviews_ease_factor", "ease_factor >= 1.3");
                    table.CheckConstraint("ck_flashcard_reviews_interval_days", "interval_days BETWEEN 0 AND 3650");
                    table.ForeignKey(
                        name: "fk_flashcard_reviews_flashcards_flashcard_id",
                        column: x => x.flashcard_id,
                        principalTable: "flashcards",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_flashcard_reviews_flashcard_id_reviewed_at",
                table: "flashcard_reviews",
                columns: new[] { "flashcard_id", "reviewed_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "flashcard_review_states");

            migrationBuilder.DropTable(
                name: "flashcard_reviews");
        }
    }
}
