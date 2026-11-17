using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDualCurrencySalesInvoices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ExchangeRate",
                table: "SalesInvoices",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExchangeRateDate",
                table: "SalesInvoices",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<decimal>(
                name: "PaidAmountAfn",
                table: "SalesInvoices",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PaidAmountUsd",
                table: "SalesInvoices",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalAmountAfn",
                table: "SalesInvoices",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalAmountUsd",
                table: "SalesInvoices",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalPriceAfn",
                table: "SalesInvoiceItems",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalPriceUsd",
                table: "SalesInvoiceItems",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitPriceAfn",
                table: "SalesInvoiceItems",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitPriceUsd",
                table: "SalesInvoiceItems",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            // Backfill existing invoices using the USD rate effective on each invoice date.
            // If no rate exists, the migration keeps 1.00 as an explicit fallback that
            // must be reviewed before relying on old cross-currency invoices.
            migrationBuilder.Sql(@"
                ;WITH InvoiceRates AS
                (
                    SELECT
                        si.SalesInvoiceId,
                        COALESCE(
                            (
                                SELECT TOP (1) er.Rate
                                FROM ExchangeRates er
                                INNER JOIN Currencies c ON c.CurrencyId = er.CurrencyId
                                WHERE c.CurrencyCode = 'USD'
                                  AND c.IsActive = 1
                                  AND er.EffectiveDate <= si.InvoiceDate
                                  AND er.Rate > 0
                                ORDER BY er.EffectiveDate DESC, er.CreatedAt DESC
                            ),
                            1.000000
                        ) AS FrozenRate,
                        COALESCE(
                            (
                                SELECT TOP (1) er.EffectiveDate
                                FROM ExchangeRates er
                                INNER JOIN Currencies c ON c.CurrencyId = er.CurrencyId
                                WHERE c.CurrencyCode = 'USD'
                                  AND c.IsActive = 1
                                  AND er.EffectiveDate <= si.InvoiceDate
                                  AND er.Rate > 0
                                ORDER BY er.EffectiveDate DESC, er.CreatedAt DESC
                            ),
                            si.InvoiceDate
                        ) AS FrozenRateDate
                    FROM SalesInvoices si
                )
                UPDATE si
                SET ExchangeRate = ir.FrozenRate,
                    ExchangeRateDate = ir.FrozenRateDate
                FROM SalesInvoices si
                INNER JOIN InvoiceRates ir ON ir.SalesInvoiceId = si.SalesInvoiceId;

                UPDATE si
                SET
                    TotalAmountUsd = CASE
                        WHEN c.CurrencyCode = 'USD' THEN si.TotalAmount
                        ELSE ROUND(si.TotalAmount / si.ExchangeRate, 2)
                    END,
                    TotalAmountAfn = CASE
                        WHEN c.CurrencyCode = 'AFN' THEN si.TotalAmount
                        ELSE ROUND(si.TotalAmount * si.ExchangeRate, 2)
                    END,
                    PaidAmountUsd = CASE
                        WHEN c.CurrencyCode = 'USD' THEN si.PaidAmount
                        ELSE ROUND(si.PaidAmount / si.ExchangeRate, 2)
                    END,
                    PaidAmountAfn = CASE
                        WHEN c.CurrencyCode = 'AFN' THEN si.PaidAmount
                        ELSE ROUND(si.PaidAmount * si.ExchangeRate, 2)
                    END
                FROM SalesInvoices si
                INNER JOIN Currencies c ON c.CurrencyId = si.CurrencyId;

                UPDATE i
                SET
                    UnitPriceUsd = CASE
                        WHEN c.CurrencyCode = 'USD' THEN i.UnitPrice
                        ELSE ROUND(i.UnitPrice / si.ExchangeRate, 2)
                    END,
                    UnitPriceAfn = CASE
                        WHEN c.CurrencyCode = 'AFN' THEN i.UnitPrice
                        ELSE ROUND(i.UnitPrice * si.ExchangeRate, 2)
                    END,
                    TotalPriceUsd = CASE
                        WHEN c.CurrencyCode = 'USD' THEN i.TotalPrice
                        ELSE ROUND(i.TotalPrice / si.ExchangeRate, 2)
                    END,
                    TotalPriceAfn = CASE
                        WHEN c.CurrencyCode = 'AFN' THEN i.TotalPrice
                        ELSE ROUND(i.TotalPrice * si.ExchangeRate, 2)
                    END
                FROM SalesInvoiceItems i
                INNER JOIN SalesInvoices si ON si.SalesInvoiceId = i.SalesInvoiceId
                INNER JOIN Currencies c ON c.CurrencyId = si.CurrencyId;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExchangeRate",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "ExchangeRateDate",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "PaidAmountAfn",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "PaidAmountUsd",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "TotalAmountAfn",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "TotalAmountUsd",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "TotalPriceAfn",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "TotalPriceUsd",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "UnitPriceAfn",
                table: "SalesInvoiceItems");

            migrationBuilder.DropColumn(
                name: "UnitPriceUsd",
                table: "SalesInvoiceItems");
        }
    }
}
