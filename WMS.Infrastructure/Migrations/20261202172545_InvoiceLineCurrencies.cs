using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InvoiceLineCurrencies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ExchangeRateIsManual",
                table: "SalesInvoices",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "ExchangeRate",
                table: "SalesInvoiceItems",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "LineCurrencyCode",
                table: "SalesInvoiceItems",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "LineTotal",
                table: "SalesInvoiceItems",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LineUnitPrice",
                table: "SalesInvoiceItems",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ProductCurrencyCode",
                table: "SalesInvoiceItems",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ProductPrice",
                table: "SalesInvoiceItems",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ExchangeRateIsManual",
                table: "PurchaseInvoices",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "ExchangeRate",
                table: "PurchaseInvoiceItems",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "LineCurrencyCode",
                table: "PurchaseInvoiceItems",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "LineTotal",
                table: "PurchaseInvoiceItems",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LineUnitPrice",
                table: "PurchaseInvoiceItems",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ProductCurrencyCode",
                table: "PurchaseInvoiceItems",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ProductPrice",
                table: "PurchaseInvoiceItems",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            // Existing lines were priced in their invoice's currency, at the
            // invoice's rate; their amounts stay exactly as they were.
            foreach (var (items, invoices, key) in new[]
            {
                ("SalesInvoiceItems", "SalesInvoices", "SalesInvoiceId"),
                ("PurchaseInvoiceItems", "PurchaseInvoices", "PurchaseInvoiceId")
            })
            {
                // EXEC compiles the update after the new columns exist, even
                // when the migration is run as one SQL script.
                migrationBuilder.Sql($@"
EXEC(N'
UPDATE item
SET item.LineCurrencyCode = UPPER(LTRIM(RTRIM(currency.CurrencyCode))),
    item.LineUnitPrice = item.UnitPrice,
    item.LineTotal = item.TotalPrice,
    item.ExchangeRate = invoice.ExchangeRate
FROM {items} AS item
INNER JOIN {invoices} AS invoice ON invoice.{key} = item.{key}
INNER JOIN Currencies AS currency ON currency.CurrencyId = invoice.CurrencyId
WHERE item.LineCurrencyCode = N'''';
');");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExchangeRateIsManual",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "ExchangeRate",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "LineCurrencyCode",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "LineTotal",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "LineUnitPrice",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "ProductCurrencyCode",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "ProductPrice",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "ExchangeRateIsManual",
                table: "PurchaseInvoices");

            migrationBuilder.DropColumn(
                name: "ExchangeRate",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "LineCurrencyCode",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "LineTotal",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "LineUnitPrice",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "ProductCurrencyCode",
                table: "PurchaseInvoiceItems");

            migrationBuilder.DropColumn(
                name: "ProductPrice",
                table: "PurchaseInvoiceItems");
        }
    }
}
