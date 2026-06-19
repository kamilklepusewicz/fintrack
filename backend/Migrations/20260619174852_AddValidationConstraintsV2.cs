using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AddValidationConstraintsV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_Transactions_CurrencyCode_Allowed",
                table: "Transactions",
                sql: "CurrencyCode IN ('PLN', 'EUR', 'USD', 'GBP', 'CHF')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Transactions_Type_Allowed",
                table: "Transactions",
                sql: "Type IN ('Przychód', 'Wydatek')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExchangeRates_CurrencyCode_Allowed",
                table: "ExchangeRates",
                sql: "CurrencyCode IN ('EUR', 'USD', 'GBP', 'CHF')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExchangeRates_Rate_Positive",
                table: "ExchangeRates",
                sql: "Rate > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Categories_Type_Allowed",
                table: "Categories",
                sql: "Type IN ('Przychód', 'Wydatek')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Accounts_CurrencyCode_Allowed",
                table: "Accounts",
                sql: "CurrencyCode IN ('PLN', 'EUR', 'USD', 'GBP', 'CHF')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Accounts_InitialBalance_NotNegative",
                table: "Accounts",
                sql: "InitialBalance >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Transactions_CurrencyCode_Allowed",
                table: "Transactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Transactions_Type_Allowed",
                table: "Transactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ExchangeRates_CurrencyCode_Allowed",
                table: "ExchangeRates");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ExchangeRates_Rate_Positive",
                table: "ExchangeRates");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Categories_Type_Allowed",
                table: "Categories");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Accounts_CurrencyCode_Allowed",
                table: "Accounts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Accounts_InitialBalance_NotNegative",
                table: "Accounts");
        }
    }
}
