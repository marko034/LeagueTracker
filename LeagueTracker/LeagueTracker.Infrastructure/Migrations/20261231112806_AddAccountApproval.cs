using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LeagueTracker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_PlayerId",
                table: "AspNetUsers");

            migrationBuilder.AddColumn<int>(
                name: "AccountStatus",
                table: "AspNetUsers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Postojeći nalozi ostaju odobreni; novi nalozi dobijaju podrazumevano Pending (0).
            migrationBuilder.Sql("UPDATE [AspNetUsers] SET [AccountStatus] = 1;");

            // Pre uvođenja jedinstvenog ograničenja proveravamo stare duplikate,
            // bez automatskog brisanja veza između naloga i igrača.
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1
    FROM [AspNetUsers]
    WHERE [PlayerId] IS NOT NULL
    GROUP BY [PlayerId]
    HAVING COUNT(*) > 1
)
BEGIN
    RAISERROR('Migracija AddAccountApproval je zaustavljena: u AspNetUsers postoje nalozi vezani za isti PlayerId. Ručno razrešite duplikate pre primene migracije.', 16, 1);
END;
");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_PlayerId",
                table: "AspNetUsers",
                column: "PlayerId",
                unique: true,
                filter: "[PlayerId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_PlayerId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "AccountStatus",
                table: "AspNetUsers");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_PlayerId",
                table: "AspNetUsers",
                column: "PlayerId");
        }
    }
}
