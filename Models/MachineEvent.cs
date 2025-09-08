namespace Intown.RCA.Api.Models {
  public class MachineEvent {
    public int Id { get; set; }
    public string Type { get; set; } = default!;
    public int MachineId { get; set; }
    public byte Severity { get; set; } = 1;
    public DateTime TsStart { get; set; }
    public DateTime? TsEnd { get; set; }
    public string? Meta { get; set; }
  }
}
