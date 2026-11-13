namespace SaudeInsumos.Api.Exceptions;

// Exceções de regra de negócio lançadas pela camada de Service.
// O TratadorDeExcecoes converte cada uma no status HTTP correspondente.

/// <summary>O recurso pedido não existe. Vira 404 Not Found.</summary>
public class NaoEncontradoException(string mensagem) : Exception(mensagem);

/// <summary>A operação conflita com o estado atual dos dados. Vira 409 Conflict.</summary>
public class ConflitoException(string mensagem) : Exception(mensagem);
