using Microsoft.EntityFrameworkCore;
using Intown.RCA.Api.Models;

namespace Intown.RCA.Api.Data {
  public class AppDb : DbContext {
    public AppDb(DbContextOptions<AppDb> options) : base(options) {}

    public DbSet<Machine> Machines => Set<Machine>();
    public DbSet<Operation> Operations => Set<Operation>();
    public DbSet<MachineEvent> Events => Set<MachineEvent>();
    public DbSet<QualityDefect> QualityDefects => Set<QualityDefect>();

    protected override void OnModelCreating(ModelBuilder b) {
      b.Entity<Machine>().ToTable("Machines");
      b.Entity<Operation>().ToTable("Operations");
      b.Entity<MachineEvent>().ToTable("Events");
      b.Entity<QualityDefect>().ToTable("QualityDefects");

      b.Entity<Machine>().HasIndex(x => x.Code).IsUnique();
      b.Entity<Operation>().HasIndex(x => new { x.MachineId, x.StartedAt }).HasDatabaseName("IX_Operations_Machine_StartedAt");
      b.Entity<MachineEvent>().HasIndex(x => new { x.MachineId, x.TsStart }).HasDatabaseName("IX_Events_Machine_TsStart");
      b.Entity<QualityDefect>().HasIndex(x => new { x.OperationId, x.Ts }).HasDatabaseName("IX_QD_Operation_Ts");
    }
  }
}
