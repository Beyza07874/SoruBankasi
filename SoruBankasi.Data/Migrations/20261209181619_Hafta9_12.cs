using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoruBankasi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Hafta9_12 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Cevaplar_SonucId",
                table: "Cevaplar");

            migrationBuilder.AddColumn<int>(
                name: "AiZorlukTahmini",
                table: "Sorular",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "AyirtEdicilikIndeksi",
                table: "Sorular",
                type: "decimal(4,2)",
                precision: 4,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "GuclukIndeksi",
                table: "Sorular",
                type: "decimal(4,2)",
                precision: 4,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TahminiZorluk",
                table: "Sorular",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ZorlukTahminGerekcesi",
                table: "Sorular",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ZorlukTahminKaynagi",
                table: "Sorular",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ZorlukTahminTarihi",
                table: "Sorular",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ZorlukVeriSayisi",
                table: "Sorular",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "BaslangicTarihi",
                table: "Sonuclar",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Durum",
                table: "Sonuclar",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "TeslimTarihi",
                table: "Sonuclar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "VerilenCevap",
                table: "Cevaplar",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "AiGeriBildirim",
                table: "Cevaplar",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AiKarsilananNoktalar",
                table: "Cevaplar",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AiKaynak",
                table: "Cevaplar",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "AiKuralPuani",
                table: "Cevaplar",
                type: "decimal(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AiTarihi",
                table: "Cevaplar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AiUyari",
                table: "Cevaplar",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OgretmenNotu",
                table: "Cevaplar",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "OgretmenOnayladi",
                table: "Cevaplar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "OnayTarihi",
                table: "Cevaplar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TopluOnay",
                table: "Cevaplar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "AiKullanimKayitlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Islem = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Istem = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Yanit = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Basarili = table.Column<bool>(type: "bit", nullable: false),
                    HataMesaji = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SureMs = table.Column<int>(type: "int", nullable: false),
                    CevapId = table.Column<int>(type: "int", nullable: true),
                    SoruId = table.Column<int>(type: "int", nullable: true),
                    OgretmenId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiKullanimKayitlari", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cevaplar_SonucId_SoruId",
                table: "Cevaplar",
                columns: new[] { "SonucId", "SoruId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AiKullanimKayitlari_OgretmenId",
                table: "AiKullanimKayitlari",
                column: "OgretmenId");

            migrationBuilder.CreateIndex(
                name: "IX_AiKullanimKayitlari_Tarih",
                table: "AiKullanimKayitlari",
                column: "Tarih");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiKullanimKayitlari");

            migrationBuilder.DropIndex(
                name: "IX_Cevaplar_SonucId_SoruId",
                table: "Cevaplar");

            migrationBuilder.DropColumn(
                name: "AiZorlukTahmini",
                table: "Sorular");

            migrationBuilder.DropColumn(
                name: "AyirtEdicilikIndeksi",
                table: "Sorular");

            migrationBuilder.DropColumn(
                name: "GuclukIndeksi",
                table: "Sorular");

            migrationBuilder.DropColumn(
                name: "TahminiZorluk",
                table: "Sorular");

            migrationBuilder.DropColumn(
                name: "ZorlukTahminGerekcesi",
                table: "Sorular");

            migrationBuilder.DropColumn(
                name: "ZorlukTahminKaynagi",
                table: "Sorular");

            migrationBuilder.DropColumn(
                name: "ZorlukTahminTarihi",
                table: "Sorular");

            migrationBuilder.DropColumn(
                name: "ZorlukVeriSayisi",
                table: "Sorular");

            migrationBuilder.DropColumn(
                name: "BaslangicTarihi",
                table: "Sonuclar");

            migrationBuilder.DropColumn(
                name: "Durum",
                table: "Sonuclar");

            migrationBuilder.DropColumn(
                name: "TeslimTarihi",
                table: "Sonuclar");

            migrationBuilder.DropColumn(
                name: "AiGeriBildirim",
                table: "Cevaplar");

            migrationBuilder.DropColumn(
                name: "AiKarsilananNoktalar",
                table: "Cevaplar");

            migrationBuilder.DropColumn(
                name: "AiKaynak",
                table: "Cevaplar");

            migrationBuilder.DropColumn(
                name: "AiKuralPuani",
                table: "Cevaplar");

            migrationBuilder.DropColumn(
                name: "AiTarihi",
                table: "Cevaplar");

            migrationBuilder.DropColumn(
                name: "AiUyari",
                table: "Cevaplar");

            migrationBuilder.DropColumn(
                name: "OgretmenNotu",
                table: "Cevaplar");

            migrationBuilder.DropColumn(
                name: "OgretmenOnayladi",
                table: "Cevaplar");

            migrationBuilder.DropColumn(
                name: "OnayTarihi",
                table: "Cevaplar");

            migrationBuilder.DropColumn(
                name: "TopluOnay",
                table: "Cevaplar");

            migrationBuilder.AlterColumn<string>(
                name: "VerilenCevap",
                table: "Cevaplar",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000);

            migrationBuilder.CreateIndex(
                name: "IX_Cevaplar_SonucId",
                table: "Cevaplar",
                column: "SonucId");
        }
    }
}
