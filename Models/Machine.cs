namespace Intown.RCA.Api.Models {
  public class Machine {
    public int Id { get; set; }
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? Line { get; set; }
    public string Status { get; set; } = "IDLE";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
  }
}
