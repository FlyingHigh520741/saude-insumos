using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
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
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IEstoqueRepository, EstoqueRepository>();
builder.Services.AddScoped<IEstoqueService, EstoqueService>();
builder.Services.AddScoped<ILeituraRepository, LeituraRepository>();
builder.Services.AddScoped<IAlertaRepository, AlertaRepository>();
builder.Services.AddScoped<ILeituraService, LeituraService>();
builder.Services.AddScoped<IAlertaService, AlertaService>();
builder.Services.AddSingleton<IGeradorDeToken, GeradorDeToken>();

// ---------------------------------------------------------------------------
// Autenticação com JWT
// A chave que assina os tokens é segredo: vem do user-secrets, como a senha do banco.
// ---------------------------------------------------------------------------
var jwt = builder.Configuration.GetSection(ConfiguracaoJwt.Secao).Get<ConfiguracaoJwt>() ?? new ConfiguracaoJwt();
if (Encoding.UTF8.GetByteCount(jwt.Chave) < 32)
    throw new InvalidOperationException(
        "Chave do JWT não configurada ou com menos de 32 caracteres. Veja a seção 'API' do README: " +
        "dotnet user-secrets set \"Jwt:Chave\" \"UMA_FRASE_SECRETA_COM_PELO_MENOS_32_CARACTERES\"");
builder.Services.AddSingleton(jwt);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        // Mantém os nomes curtos das claims ("sub", "role") em vez de convertê-los para URLs
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Emissor,
            ValidateAudience = true,
            ValidAudience = jwt.Publico,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Chave)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = JwtRegisteredClaimNames.Name,
            RoleClaimType = ClaimsDoToken.Perfil
        };
        // 401 e 403 em português, no mesmo formato dos outros erros
        o.Events = RespostasDeAutenticacao.Eventos();
    });

// Seguro por padrão: todo endpoint exige login, a menos que tenha [AllowAnonymous].
// Um endpoint novo esquecido sem [Authorize] já nasce protegido.
builder.Services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder()
    .RequireAuthenticatedUser()
    .Build());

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

// Limite de tentativas no login e no cadastro (força bruta): 5 por minuto por IP
builder.Services.AddLimiteDeTentativas();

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

    // Botão "Authorize" do Swagger: cola o token e as próximas chamadas vão autenticadas
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Faça login em POST /api/auth/login e cole aqui só o token (sem a palavra Bearer)."
    });
    // Cadeado só nas rotas que exigem token
    c.OperationFilter<SegurancaNoSwagger>();
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// Cabeçalhos de segurança em todas as respostas
app.Use(async (context, next) =>
{
    var cabecalhos = context.Response.Headers;
    cabecalhos.XContentTypeOptions = "nosniff";     // o navegador não "adivinha" o tipo: JSON nunca vira HTML/script
    cabecalhos.XFrameOptions = "DENY";              // a API não pode ser embutida em outra página (clickjacking)
    cabecalhos["Referrer-Policy"] = "no-referrer";  // não vaza a URL da API para outros sites
    await next();
});

// Fora do desenvolvimento, só HTTPS: senha e token nunca trafegam em texto aberto
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Swagger só em desenvolvimento: em produção a documentação não fica exposta.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.DocumentTitle = "Saúde & Insumos API");
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription().AllowAnonymous();
}

app.UseRateLimiter();

// Primeiro descobre quem é o usuário (token), depois confere se ele pode acessar
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Permite que o projeto de testes (Sprint 3) suba a API em memória com WebApplicationFactory.
public partial class Program;
