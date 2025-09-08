namespace Intown.RCA.Api.Models {
  public class QualityDefect {
    public int Id { get; set; }
    public int OperationId { get; set; }
    public string DefectCode { get; set; } = default!;
    public DateTime Ts { get; set; }
    public int Qty { get; set; } = 1;
    public string? Note { get; set; }
  }
}
