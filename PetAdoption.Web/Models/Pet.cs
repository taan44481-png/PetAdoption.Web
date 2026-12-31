using System.ComponentModel.DataAnnotations.Schema;

namespace PetAdoption.Web.Models;

public class Pet
{
    public int PetId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public int AgeMonths { get; set; }
    public string District { get; set; } = string.Empty;
    public string Status { get; set; } = "Available";
    public int? ShelterId { get; set; }
    public int PostedByUserId { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? Description { get; set; }
    public string Gender { get; set; } = "Chưa rõ";
    [NotMapped]
    public string StatusText => Status switch
    {
        "Available" => "Sẵn sàng nhận nuôi",
        "Pending" => "Đang chờ duyệt",
        "Adopted" => "Đã có chủ",
        _ => Status
    };
}