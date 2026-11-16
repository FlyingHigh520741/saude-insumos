namespace SaudeInsumos.Api.Exceptions;

// Exceções de regra de negócio lançadas pela camada de Service.
// O TratadorDeExcecoes converte cada uma no status HTTP correspondente.

/// <summary>O recurso pedido não existe. Vira 404 Not Found.</summary>
public class NaoEncontradoException(string mensagem) : Exception(mensagem);

/// <summary>A operação conflita com o estado atual dos dados. Vira 409 Conflict.</summary>
public class ConflitoException(string mensagem) : Exception(mensagem);

/// <summary>Dados que passam no formato mas quebram uma regra de negócio. Vira 400 Bad Request.</summary>
public class DadosInvalidosException(string mensagem) : Exception(mensagem);

/// <summary>Credenciais inválidas ou sessão que não vale mais. Vira 401 Unauthorized.</summary>
public class NaoAutorizadoException(string mensagem) : Exception(mensagem);

/// <summary>Usuário logado, mas sem permissão sobre este registro (ex.: gestor de outra unidade). Vira 403 Forbidden.</summary>
public class AcessoNegadoException(string mensagem) : Exception(mensagem);
