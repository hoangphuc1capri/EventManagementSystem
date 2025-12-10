using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventManagementSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketTypeTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Registrations_TicketType_TicketTypeId",
                table: "Registrations");

            migrationBuilder.DropForeignKey(
                name: "FK_TicketType_Events_EventId",
                table: "TicketType");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TicketType",
                table: "TicketType");

            migrationBuilder.RenameTable(
                name: "TicketType",
                newName: "TicketTypes");

            migrationBuilder.RenameIndex(
                name: "IX_TicketType_EventId",
                table: "TicketTypes",
                newName: "IX_TicketTypes_EventId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TicketTypes",
                table: "TicketTypes",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Registrations_TicketTypes_TicketTypeId",
                table: "Registrations",
                column: "TicketTypeId",
                principalTable: "TicketTypes",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_TicketTypes_Events_EventId",
                table: "TicketTypes",
                column: "EventId",
                principalTable: "Events",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Registrations_TicketTypes_TicketTypeId",
                table: "Registrations");

            migrationBuilder.DropForeignKey(
                name: "FK_TicketTypes_Events_EventId",
                table: "TicketTypes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TicketTypes",
                table: "TicketTypes");

            migrationBuilder.RenameTable(
                name: "TicketTypes",
                newName: "TicketType");

            migrationBuilder.RenameIndex(
                name: "IX_TicketTypes_EventId",
                table: "TicketType",
                newName: "IX_TicketType_EventId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TicketType",
                table: "TicketType",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Registrations_TicketType_TicketTypeId",
                table: "Registrations",
                column: "TicketTypeId",
                principalTable: "TicketType",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_TicketType_Events_EventId",
                table: "TicketType",
                column: "EventId",
                principalTable: "Events",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
