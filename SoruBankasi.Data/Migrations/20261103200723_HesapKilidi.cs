using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoruBankasi.Data.Migrations
{
    /// <inheritdoc />
    public partial class HesapKilidi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BasarisizGirisSayisi",
                table: "Kullanicilar",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "KilitBitis",
                table: "Kullanicilar",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BasarisizGirisSayisi",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "KilitBitis",
                table: "Kullanicilar");
        }
    }
}
