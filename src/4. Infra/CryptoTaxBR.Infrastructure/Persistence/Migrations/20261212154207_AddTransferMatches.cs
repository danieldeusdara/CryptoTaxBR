using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CryptoTaxBR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTransferMatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TransferMatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    OutgoingTransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    IncomingTransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    MatchMethod = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ConfidenceScore = table.Column<decimal>(type: "numeric(38,18)", precision: 38, scale: 18, nullable: true),
                    EvidenceJson = table.Column<string>(type: "text", nullable: true),
                    MatchedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewerNotes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferMatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransferMatches_OwnerProfiles_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "OwnerProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferMatches_Transactions_IncomingTransactionId",
                        column: x => x.IncomingTransactionId,
                        principalTable: "Transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferMatches_Transactions_OutgoingTransactionId",
                        column: x => x.OutgoingTransactionId,
                        principalTable: "Transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TransferMatches_IncomingTransactionId",
                table: "TransferMatches",
                column: "IncomingTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferMatches_OutgoingTransactionId",
                table: "TransferMatches",
                column: "OutgoingTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferMatches_OwnerId",
                table: "TransferMatches",
                column: "OwnerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TransferMatches");
        }
    }
}
