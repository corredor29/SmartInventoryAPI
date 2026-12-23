using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(AppDbContext))]
    [Migration("20260710021500_AddDeliveryFieldsToSale")]
    public partial class AddDeliveryFieldsToSale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // IF NOT EXISTS: hay bases creadas a mano que ya tienen estas columnas.
            migrationBuilder.Sql("""
                ALTER TABLE sale
                    ADD COLUMN IF NOT EXISTS delivery_address character varying(500),
                    ADD COLUMN IF NOT EXISTS delivery_lat numeric(10,7),
                    ADD COLUMN IF NOT EXISTS delivery_lng numeric(10,7),
                    ADD COLUMN IF NOT EXISTS contact_phone character varying(30),
                    ADD COLUMN IF NOT EXISTS contact_document character varying(50);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "delivery_address", table: "sale");
            migrationBuilder.DropColumn(name: "delivery_lat", table: "sale");
            migrationBuilder.DropColumn(name: "delivery_lng", table: "sale");
            migrationBuilder.DropColumn(name: "contact_phone", table: "sale");
            migrationBuilder.DropColumn(name: "contact_document", table: "sale");
        }
    }
}
