namespace Intown.RCA.Api.Dto {
  public class RcaLiteResult {
    public string EventType { get; set; } = "";
    public int CoCnt { get; set; }
    public int TotalCnt { get; set; }
    public double Support { get; set; }
    public double Lift { get; set; }
    public int PrecedeCnt { get; set; }
    public double AvgLagSec { get; set; }
    public double Freshness { get; set; }
  }
}
