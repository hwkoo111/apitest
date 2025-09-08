namespace Intown.RCA.Api.Models {
  public class Operation {
    public int Id { get; set; }
    public string Code { get; set; } = default!;
    public int MachineId { get; set; }
    public string? Recipe { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
  }
}
