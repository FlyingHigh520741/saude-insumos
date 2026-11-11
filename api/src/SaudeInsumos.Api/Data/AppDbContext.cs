using Microsoft.EntityFrameworkCore;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Data;

/// <summary>
/// Mapeamento do EF Core sobre as tabelas criadas pelo database/schema.sql.
/// Não usamos migrations: o script SQL é a fonte da verdade do modelo.
/// Os nomes de colunas seguem snake_case (UseSnakeCaseNamingConvention no Program.cs).
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Unidade> Unidades => Set<Unidade>();
    public DbSet<Item> Itens => Set<Item>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Estoque> Estoques => Set<Estoque>();
    public DbSet<Sensor> Sensores => Set<Sensor>();
    public DbSet<Leitura> Leituras => Set<Leitura>();
    public DbSet<Alerta> Alertas => Set<Alerta>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<TipoUnidade>().HaveConversion<SnakeCaseEnumConverter<TipoUnidade>>();
        builder.Properties<CategoriaItem>().HaveConversion<SnakeCaseEnumConverter<CategoriaItem>>();
        builder.Properties<PerfilUsuario>().HaveConversion<SnakeCaseEnumConverter<PerfilUsuario>>();
        builder.Properties<TipoSensor>().HaveConversion<SnakeCaseEnumConverter<TipoSensor>>();
        builder.Properties<TipoAlerta>().HaveConversion<SnakeCaseEnumConverter<TipoAlerta>>();
        builder.Properties<StatusAlerta>().HaveConversion<SnakeCaseEnumConverter<StatusAlerta>>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Unidade>(e =>
        {
            e.ToTable("unidade");
            e.HasIndex(u => new { u.Nome, u.Cidade }).IsUnique();
            e.Property(u => u.Uf).HasMaxLength(2).IsFixedLength();
        });

        modelBuilder.Entity<Item>(e =>
        {
            e.ToTable("item");
            e.HasIndex(i => i.Nome).IsUnique();
        });

        modelBuilder.Entity<Usuario>(e =>
        {
            e.ToTable("usuario");
            e.HasIndex(u => u.Email).IsUnique();
            e.HasOne(u => u.Unidade)
                .WithMany(un => un.Gestores)
                .HasForeignKey(u => u.UnidadeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Estoque>(e =>
        {
            e.ToTable("estoque");
            e.HasIndex(x => new { x.UnidadeId, x.ItemId }).IsUnique();
            e.HasOne(x => x.Unidade)
                .WithMany(u => u.Estoques)
                .HasForeignKey(x => x.UnidadeId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Item)
                .WithMany(i => i.Estoques)
                .HasForeignKey(x => x.ItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Sensor>(e =>
        {
            e.ToTable("sensor");
            e.HasIndex(s => s.Codigo).IsUnique();
            e.Property(s => s.LimiteMinimo).HasPrecision(6, 2);
            e.Property(s => s.LimiteMaximo).HasPrecision(6, 2);
            e.Property(s => s.ChaveApiHash).HasMaxLength(64).IsFixedLength();
            e.HasOne(s => s.Unidade)
                .WithMany(u => u.Sensores)
                .HasForeignKey(s => s.UnidadeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Leitura>(e =>
        {
            e.ToTable("leitura");
            e.Property(l => l.Valor).HasPrecision(6, 2);
            e.HasOne(l => l.Sensor)
                .WithMany(s => s.Leituras)
                .HasForeignKey(l => l.SensorId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Alerta>(e =>
        {
            e.ToTable("alerta");
            e.Property(a => a.ResolvidoPorId).HasColumnName("resolvido_por");
            e.HasOne(a => a.Sensor)
                .WithMany(s => s.Alertas)
                .HasForeignKey(a => a.SensorId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.Leitura)
                .WithOne(l => l.Alerta)
                .HasForeignKey<Alerta>(a => a.LeituraId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.ResolvidoPor)
                .WithMany()
                .HasForeignKey(a => a.ResolvidoPorId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
