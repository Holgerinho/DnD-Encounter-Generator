using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dnd_Encounter_Generator.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EnvironmentTags",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnvironmentTags", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LootItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Value = table.Column<int>(type: "int", nullable: false),
                    Rarity = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LootItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Monsters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    XP = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Monsters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MonsterTypeTags",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonsterTypeTags", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MonsterEnvironmentJTs",
                columns: table => new
                {
                    MonsterId = table.Column<int>(type: "int", nullable: false),
                    EnvironmentTagId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonsterEnvironmentJTs", x => new { x.MonsterId, x.EnvironmentTagId });
                    table.ForeignKey(
                        name: "FK_MonsterEnvironmentJTs_EnvironmentTags_EnvironmentTagId",
                        column: x => x.EnvironmentTagId,
                        principalTable: "EnvironmentTags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MonsterEnvironmentJTs_Monsters_MonsterId",
                        column: x => x.MonsterId,
                        principalTable: "Monsters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MonsterTypeJTs",
                columns: table => new
                {
                    MonsterId = table.Column<int>(type: "int", nullable: false),
                    MonsterTypeTagId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonsterTypeJTs", x => new { x.MonsterId, x.MonsterTypeTagId });
                    table.ForeignKey(
                        name: "FK_MonsterTypeJTs_MonsterTypeTags_MonsterTypeTagId",
                        column: x => x.MonsterTypeTagId,
                        principalTable: "MonsterTypeTags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MonsterTypeJTs_Monsters_MonsterId",
                        column: x => x.MonsterId,
                        principalTable: "Monsters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EnvironmentTags_Name",
                table: "EnvironmentTags",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MonsterEnvironmentJTs_EnvironmentTagId",
                table: "MonsterEnvironmentJTs",
                column: "EnvironmentTagId");

            migrationBuilder.CreateIndex(
                name: "IX_MonsterTypeJTs_MonsterTypeTagId",
                table: "MonsterTypeJTs",
                column: "MonsterTypeTagId");

            migrationBuilder.CreateIndex(
                name: "IX_MonsterTypeTags_Name",
                table: "MonsterTypeTags",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LootItems");

            migrationBuilder.DropTable(
                name: "MonsterEnvironmentJTs");

            migrationBuilder.DropTable(
                name: "MonsterTypeJTs");

            migrationBuilder.DropTable(
                name: "EnvironmentTags");

            migrationBuilder.DropTable(
                name: "MonsterTypeTags");

            migrationBuilder.DropTable(
                name: "Monsters");
        }
    }
}
