using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(AppDbContext))]
    [Migration("20260709231500_AddPaymentMethodToSale")]
    public partial class AddPaymentMethodToSale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // IF NOT EXISTS: hay bases creadas a mano que ya tienen estas columnas.
            migrationBuilder.Sql("""
                ALTER TABLE sale
                    ADD COLUMN IF NOT EXISTS payment_method character varying(50) NOT NULL DEFAULT 'Efectivo';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "payment_method",
                table: "sale");
        }
    }
}
