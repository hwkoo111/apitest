using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using Intown.RCA.Api.Data;
using Intown.RCA.Api.Models;
using Intown.RCA.Api.Dto;



var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDb>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/ping", () => new { message = "pong" })
   .WithName("Ping")
   .WithOpenApi();

app.MapGet("/", () => Results.Redirect("/swagger"));

app.MapGet("/machines", async (AppDb db) => await db.Machines.AsNoTracking().ToListAsync());
app.MapPost("/machines", async (AppDb db, Machine m) => { db.Machines.Add(m); await db.SaveChangesAsync(); return Results.Created($"/machines/{m.Id}", m); });

app.MapGet("/rca-lite/query", async (AppDb db, int defectId, int winBeforeSec, int winAfterSec, int topN = 5) =>
{
  if (winBeforeSec <= 0 || winAfterSec < 0) return Results.BadRequest("Invalid window");
  var sql = @"
DECLARE @DefectId INT = @p0;
DECLARE @WinBeforeSec INT = @p1;
DECLARE @WinAfterSec  INT = @p2;
WITH Defect AS (
  SELECT q.Id, q.Ts, o.MachineId, o.Recipe
  FROM QualityDefects q JOIN Operations o ON o.Id = q.OperationId
  WHERE q.Id = @DefectId
),
WindowEvents AS (
  SELECT e.Id AS EventId, e.Type, e.Severity, e.TsStart, e.TsEnd, e.MachineId, d.Ts AS DefectTs
  FROM Events e JOIN Defect d ON d.MachineId = e.MachineId
  WHERE e.TsStart BETWEEN DATEADD(SECOND, -@WinBeforeSec, d.Ts) AND DATEADD(SECOND, @WinAfterSec, d.Ts)
),
Universe AS (
  SELECT e.Type, COUNT(*) AS TotalCnt FROM Events e JOIN Operations o ON o.MachineId = e.MachineId GROUP BY e.Type
),
CoOccur AS (
  SELECT we.Type, COUNT(*) AS CoCnt,
         SUM(CASE WHEN we.TsStart <= we.DefectTs THEN 1 ELSE 0 END) AS PrecedeCnt,
         AVG(DATEDIFF(SECOND, we.TsStart, we.DefectTs)*1.0) AS AvgLagSec
  FROM WindowEvents we GROUP BY we.Type
)
SELECT TOP (@p3)
       c.Type AS EventType, c.CoCnt, u.TotalCnt,
       CAST(c.CoCnt * 1.0 / NULLIF(u.TotalCnt,0) AS FLOAT) AS support,
       CAST((c.CoCnt * 1.0 / NULLIF(u.TotalCnt,0)) / NULLIF((SELECT COUNT(*) FROM WindowEvents)*1.0 / (SELECT SUM(TotalCnt) FROM Universe),0) AS FLOAT) AS lift,
       c.PrecedeCnt, ISNULL(c.AvgLagSec, 9999) AS AvgLagSec,
       EXP(-DATEDIFF(DAY,(SELECT MAX(TsStart) FROM Events e WHERE e.Type = c.Type),SYSUTCDATETIME())/30.0) AS freshness
FROM CoOccur c JOIN Universe u ON u.Type = c.Type
ORDER BY (0.6 * CAST((c.CoCnt * 1.0 / NULLIF(u.TotalCnt,0)) / NULLIF((SELECT COUNT(*) FROM WindowEvents)*1.0 / (SELECT SUM(TotalCnt) FROM Universe),0) AS FLOAT)
        + 0.3 * CAST(c.CoCnt * 1.0 / NULLIF(u.TotalCnt,0) AS FLOAT)
        + 0.1 * EXP(-ISNULL(c.AvgLagSec,7200)/600.0)
        + 0.1 * EXP(-DATEDIFF(DAY,(SELECT MAX(TsStart) FROM Events e WHERE e.Type = c.Type), SYSUTCDATETIME())/30.0)) DESC;";
  var results = new List<RcaLiteResult>();
  using var conn = db.Database.GetDbConnection();
  await conn.OpenAsync();
  using var cmd = conn.CreateCommand();
  cmd.CommandText = sql;
  var p0 = cmd.CreateParameter(); p0.ParameterName = "@p0"; p0.Value = defectId; cmd.Parameters.Add(p0);
  var p1 = cmd.CreateParameter(); p1.ParameterName = "@p1"; p1.Value = winBeforeSec; cmd.Parameters.Add(p1);
  var p2 = cmd.CreateParameter(); p2.ParameterName = "@p2"; p2.Value = winAfterSec; cmd.Parameters.Add(p2);
  var p3 = cmd.CreateParameter(); p3.ParameterName = "@p3"; p3.Value = topN; cmd.Parameters.Add(p3);
  using var reader = await cmd.ExecuteReaderAsync();
  while (await reader.ReadAsync())
  {
    results.Add(new RcaLiteResult
    {
      EventType = reader.GetString(0),
      CoCnt = reader.IsDBNull(1) ? 0 : reader.GetInt32(1),
      TotalCnt = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
      Support = reader.IsDBNull(3) ? 0 : Convert.ToDouble(reader.GetValue(3)),
      Lift = reader.IsDBNull(4) ? 0 : Convert.ToDouble(reader.GetValue(4)),
      PrecedeCnt = reader.IsDBNull(5) ? 0 : reader.GetInt32(5),
      AvgLagSec = reader.IsDBNull(6) ? 0 : Convert.ToDouble(reader.GetValue(6)),
      Freshness = reader.IsDBNull(7) ? 0 : Convert.ToDouble(reader.GetValue(7))
    });
  }
  return Results.Ok(results);
}).WithOpenApi(o => { o.Summary = "RCA-Lite Top-N"; return o; });

app.Run();
