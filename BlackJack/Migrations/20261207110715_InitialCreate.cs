using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlackJack.Migrations;

/// <inheritdoc />
public partial class _20261207110715_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Rounds",
            columns: table => new
            {
                ID = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                RoundNumber = table.Column<int>(type: "INTEGER", nullable: false),
                DealerBust = table.Column<bool>(type: "INTEGER", nullable: false),
                DealerVisibleCard = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Rounds", x => x.ID);
            });

        migrationBuilder.CreateTable(
            name: "PlayerHands",
            columns: table => new
            {
                ID = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                PlayerID = table.Column<int>(type: "INTEGER", nullable: false),
                GameRoundID = table.Column<int>(type: "INTEGER", nullable: false),
                Result = table.Column<string>(type: "TEXT", nullable: false),
                Bet = table.Column<int>(type: "INTEGER", nullable: false),
                Winnings = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PlayerHands", x => x.ID);
                table.ForeignKey(
                    name: "FK_PlayerHands_Rounds_GameRoundID",
                    column: x => x.GameRoundID,
                    principalTable: "Rounds",
                    principalColumn: "ID",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Cards",
            columns: table => new
            {
                ID = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Value = table.Column<int>(type: "INTEGER", nullable: false),
                Suit = table.Column<string>(type: "TEXT", nullable: false),
                GameRoundID = table.Column<int>(type: "INTEGER", nullable: false),
                PlayerHandRecordID = table.Column<int>(type: "INTEGER", nullable: true),
                PlayerID = table.Column<int>(type: "INTEGER", nullable: false),
                IsDealer = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Cards", x => x.ID);
                table.ForeignKey(
                    name: "FK_Cards_PlayerHands_PlayerHandRecordID",
                    column: x => x.PlayerHandRecordID,
                    principalTable: "PlayerHands",
                    principalColumn: "ID");
                table.ForeignKey(
                    name: "FK_Cards_Rounds_GameRoundID",
                    column: x => x.GameRoundID,
                    principalTable: "Rounds",
                    principalColumn: "ID",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Cards_GameRoundID",
            table: "Cards",
            column: "GameRoundID");

        migrationBuilder.CreateIndex(
            name: "IX_Cards_PlayerHandRecordID",
            table: "Cards",
            column: "PlayerHandRecordID");

        migrationBuilder.CreateIndex(
            name: "IX_PlayerHands_GameRoundID",
            table: "PlayerHands",
            column: "GameRoundID");

        migrationBuilder.CreateIndex(
            name: "IX_PlayerHands_PlayerID_GameRoundID",
            table: "PlayerHands",
            columns: new[] { "PlayerID", "GameRoundID" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Cards");

        migrationBuilder.DropTable(
            name: "PlayerHands");

        migrationBuilder.DropTable(
            name: "Rounds");
    }
}
