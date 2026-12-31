using System.ComponentModel.DataAnnotations;

namespace PetAdoption.Web.Models;

public class AdoptionRequest
{
    [Key]
    public int RequestId { get; set; }
    public int PetId { get; set; }
    public int AdopterUserId { get; set; }
    public string? Note { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string? ContactPhone { get; set; }
    public string? StaffReply { get; set; }
}