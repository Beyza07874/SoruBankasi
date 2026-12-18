using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SoruBankasi.Data.Migrations
{
    /// <inheritdoc />
    public partial class GuncelModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SinavSorular_Sorular_SoruId",
                table: "SinavSorular");

            migrationBuilder.DropForeignKey(
                name: "FK_Sorular_Kazanimlar_KazanimId",
                table: "Sorular");

            migrationBuilder.DropIndex(
                name: "IX_Sorular_KazanimId",
                table: "Sorular");

            migrationBuilder.DropIndex(
                name: "IX_Sonuclar_SinavId",
                table: "Sonuclar");

            migrationBuilder.DropIndex(
                name: "IX_Kazanimlar_Kod",
                table: "Kazanimlar");

            migrationBuilder.DropColumn(
                name: "KazanimId",
                table: "Sorular");

            migrationBuilder.AlterColumn<string>(
                name: "Tip",
                table: "Sorular",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Metin",
                table: "Sorular",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "AnahtarNoktalar",
                table: "Sorular",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Baslik",
                table: "Sinavlar",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "Tohum",
                table: "Sinavlar",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "Metin",
                table: "Secenekler",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Rol",
                table: "Kullanicilar",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "Kullanicilar",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "AdSoyad",
                table: "Kullanicilar",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Kod",
                table: "Kazanimlar",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "Ders",
                table: "Kazanimlar",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Aciklama",
                table: "Kazanimlar",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "SecenekId",
                table: "Cevaplar",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SoruKazanimlar",
                columns: table => new
                {
                    SoruId = table.Column<int>(type: "int", nullable: false),
                    KazanimId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SoruKazanimlar", x => new { x.SoruId, x.KazanimId });
                    table.ForeignKey(
                        name: "FK_SoruKazanimlar_Kazanimlar_KazanimId",
                        column: x => x.KazanimId,
                        principalTable: "Kazanimlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SoruKazanimlar_Sorular_SoruId",
                        column: x => x.SoruId,
                        principalTable: "Sorular",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Sorular_Tip",
                table: "Sorular",
                column: "Tip");

            migrationBuilder.CreateIndex(
                name: "IX_Sorular_Zorluk",
                table: "Sorular",
                column: "Zorluk");

            migrationBuilder.CreateIndex(
                name: "IX_Sonuclar_SinavId_OgrenciId",
                table: "Sonuclar",
                columns: new[] { "SinavId", "OgrenciId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kazanimlar_Kod",
                table: "Kazanimlar",
                column: "Kod",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cevaplar_SecenekId",
                table: "Cevaplar",
                column: "SecenekId");

            migrationBuilder.CreateIndex(
                name: "IX_SoruKazanimlar_KazanimId",
                table: "SoruKazanimlar",
                column: "KazanimId");

            migrationBuilder.AddForeignKey(
                name: "FK_Cevaplar_Secenekler_SecenekId",
                table: "Cevaplar",
                column: "SecenekId",
                principalTable: "Secenekler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SinavSorular_Sorular_SoruId",
                table: "SinavSorular",
                column: "SoruId",
                principalTable: "Sorular",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cevaplar_Secenekler_SecenekId",
                table: "Cevaplar");

            migrationBuilder.DropForeignKey(
                name: "FK_SinavSorular_Sorular_SoruId",
                table: "SinavSorular");

            migrationBuilder.DropTable(
                name: "SoruKazanimlar");

            migrationBuilder.DropIndex(
                name: "IX_Sorular_Tip",
                table: "Sorular");

            migrationBuilder.DropIndex(
                name: "IX_Sorular_Zorluk",
                table: "Sorular");

            migrationBuilder.DropIndex(
                name: "IX_Sonuclar_SinavId_OgrenciId",
                table: "Sonuclar");

            migrationBuilder.DropIndex(
                name: "IX_Kazanimlar_Kod",
                table: "Kazanimlar");

            migrationBuilder.DropIndex(
                name: "IX_Cevaplar_SecenekId",
                table: "Cevaplar");

            migrationBuilder.DropColumn(
                name: "Tohum",
                table: "Sinavlar");

            migrationBuilder.DropColumn(
                name: "SecenekId",
                table: "Cevaplar");

            migrationBuilder.AlterColumn<string>(
                name: "Tip",
                table: "Sorular",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<string>(
                name: "Metin",
                table: "Sorular",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(2000)",
                oldMaxLength: 2000);

            migrationBuilder.AlterColumn<string>(
                name: "AnahtarNoktalar",
                table: "Sorular",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "KazanimId",
                table: "Sorular",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "Baslik",
                table: "Sinavlar",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "Metin",
                table: "Secenekler",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<string>(
                name: "Rol",
                table: "Kullanicilar",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "Kullanicilar",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "AdSoyad",
                table: "Kullanicilar",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Kod",
                table: "Kazanimlar",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30);

            migrationBuilder.AlterColumn<string>(
                name: "Ders",
                table: "Kazanimlar",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Aciklama",
                table: "Kazanimlar",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.CreateIndex(
                name: "IX_Sorular_KazanimId",
                table: "Sorular",
                column: "KazanimId");

            migrationBuilder.CreateIndex(
                name: "IX_Sonuclar_SinavId",
                table: "Sonuclar",
                column: "SinavId");

            migrationBuilder.CreateIndex(
                name: "IX_Kazanimlar_Kod",
                table: "Kazanimlar",
                column: "Kod");

            migrationBuilder.AddForeignKey(
                name: "FK_SinavSorular_Sorular_SoruId",
                table: "SinavSorular",
                column: "SoruId",
                principalTable: "Sorular",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Sorular_Kazanimlar_KazanimId",
                table: "Sorular",
                column: "KazanimId",
                principalTable: "Kazanimlar",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
