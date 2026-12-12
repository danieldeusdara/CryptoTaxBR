using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CryptoTaxBR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWalletTaxCustodyScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TaxCustodyScope",
                table: "Wallets",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "National");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TaxCustodyScope",
                table: "Wallets");
        }
    }
}
