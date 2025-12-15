using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class Seat
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty; // VD: A-01

        // Vị trí trong lưới (để vẽ UI)
        public int RowIndex { get; set; }
        public int ColIndex { get; set; }

        public int SectionId { get; set; }
        [ForeignKey("SectionId")]
        public Section? Section { get; set; }
    }
}