using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using SaudeInsumos.Api.Data;
using SaudeInsumos.Api.Infrastructure;
using SaudeInsumos.Api.Repositories;
using SaudeInsumos.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Banco de dados
// A string de conexão NÃO fica no código nem no repositório. Em desenvolvimento
// ela vem do user-secrets; em outros ambientes, da variável ConnectionStrings__Default.
// ---------------------------------------------------------------------------
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "String de conexão 'Default' não configurada. Veja a seção 'API' do README: " +
        "dotnet user-secrets set \"ConnectionStrings:Default\" \"Host=localhost;Port=5432;Database=saude_insumos;Username=postgres;Password=SUA_SENHA\"");

builder.Services.AddDbContext<AppDbContext>(options => options
    .UseNpgsql(connectionString)
    .UseSnakeCaseNamingConvention());

// ---------------------------------------------------------------------------
// Camadas: Controller -> Service -> Repository -> AppDbContext
// ---------------------------------------------------------------------------
builder.Services.AddScoped<IUnidadeRepository, UnidadeRepository>();
builder.Services.AddScoped<IItemRepository, ItemRepository>();
builder.Services.AddScoped<IUnidadeService, UnidadeService>();
builder.Services.AddScoped<IItemService, ItemService>();

// ---------------------------------------------------------------------------
// Controllers, JSON e tratamento de erros
// Enums trafegam como texto (ex.: "POSTO_SAUDE"), iguais aos valores do banco.
// ---------------------------------------------------------------------------
builder.Services.AddControllers(o =>
    {
        o.ModelBinderProviders.Insert(0, new SnakeCaseEnumModelBinderProvider());
        // Erros de validação usam o nome do campo como no JSON ("nome", não "Nome")
        o.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
    })
    .AddJsonOptions(o =>
    {
        // allowIntegerValues: false recusa números ("tipo": 1), como já acontece na query string
        o.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper, allowIntegerValues: false));
        // Não devolve ao cliente as mensagens internas do desserializador (tipos .NET, posição no texto)
        o.AllowInputFormatterExceptionMessages = false;
    })
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = RespostaDeValidacao.Criar);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<TratadorDeExcecoes>();

// ---------------------------------------------------------------------------
// Documentação (Swagger)
// ---------------------------------------------------------------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Saúde & Insumos API",
        Version = "v1",
        Description = "Consulta de disponibilidade de medicamentos e cestas básicas em postos de saúde " +
                      "e ONGs, com monitoramento de temperatura e umidade do estoque. " +
                      "FIAP · Global Solution 2026/2 · CitizenTech."
    });

    var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    c.IncludeXmlComments(xml);
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// Swagger só em desenvolvimento: em produção a documentação não fica exposta.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.DocumentTitle = "Saúde & Insumos API");
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

app.MapControllers();

app.Run();

// Permite que o projeto de testes (Sprint 3) suba a API em memória com WebApplicationFactory.
public partial class Program;
