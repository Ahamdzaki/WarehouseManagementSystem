using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceSalaryPeriodsWithSalaryDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EmployeeSalaries_EmployeeId_SalaryMonth_SalaryYear",
                table: "EmployeeSalaries");

            migrationBuilder.AlterColumn<int>(
                name: "SalaryMonth",
                table: "EmployeeSalaries",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "SalaryYear",
                table: "EmployeeSalaries",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<DateOnly>(
                name: "SalaryDate",
                table: "EmployeeSalaries",
                type: "date",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeSalaries_EmployeeId_SalaryDate",
                table: "EmployeeSalaries",
                columns: new[] { "EmployeeId", "SalaryDate" },
                unique: true,
                filter: "[SalaryDate] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "IF EXISTS (SELECT 1 FROM [EmployeeSalaries] " +
                "WHERE [SalaryDate] IS NOT NULL OR " +
                "[SalaryMonth] IS NULL OR [SalaryYear] IS NULL) " +
                "THROW 51000, 'Cannot roll back salary dates while dates are populated or legacy period values are missing.', 1;");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeSalaries_EmployeeId_SalaryDate",
                table: "EmployeeSalaries");

            migrationBuilder.DropColumn(
                name: "SalaryDate",
                table: "EmployeeSalaries");

            migrationBuilder.AlterColumn<int>(
                name: "SalaryMonth",
                table: "EmployeeSalaries",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "SalaryYear",
                table: "EmployeeSalaries",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeSalaries_EmployeeId_SalaryMonth_SalaryYear",
                table: "EmployeeSalaries",
                columns: new[] { "EmployeeId", "SalaryMonth", "SalaryYear" },
                unique: true);
        }
    }
}
