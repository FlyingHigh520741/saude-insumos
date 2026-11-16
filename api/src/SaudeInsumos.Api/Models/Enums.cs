namespace SaudeInsumos.Api.Models;

// Os enums são gravados no banco e trafegam no JSON em MAIÚSCULAS_COM_UNDERLINE
// (ex.: PostoSaude <-> "POSTO_SAUDE"), os mesmos valores dos CHECKs do schema.sql.

public enum TipoUnidade { PostoSaude, Ong }

public enum CategoriaItem { Medicamento, CestaBasica, Alimento, Higiene }

public enum PerfilUsuario { Cidadao, Gestor, Admin }

public enum TipoSensor { Temperatura, Umidade }

public enum TipoAlerta { AcimaDoLimite, AbaixoDoLimite }

public enum StatusAlerta { Aberto, Resolvido }

// Não é gravado no banco: calculado a partir da quantidade e do mínimo (Estoque.Situacao()).
public enum SituacaoEstoque { Disponivel, Baixo, EmFalta }
