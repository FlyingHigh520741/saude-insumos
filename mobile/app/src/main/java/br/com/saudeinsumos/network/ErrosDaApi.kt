package br.com.saudeinsumos.network

import com.google.gson.JsonParser
import java.io.IOException
import retrofit2.HttpException

/**
 * Mensagem para mostrar ao usuário quando uma chamada falha.
 *
 * A API explica o motivo no corpo do erro: "detail" traz a frase pronta (ex.: "E-mail ou senha
 * inválidos.") e "errors" traz as mensagens de validação de cada campo. Quando o servidor nem
 * responde, o problema é de conexão. Em qualquer outro caso vale a mensagem padrão da tela.
 */
fun Throwable.mensagemParaUsuario(padrao: String): String = when (this) {
    is HttpException -> motivoInformadoPelaApi() ?: padrao
    is IOException -> "Sem conexão com o servidor. Verifique a internet e tente novamente."
    else -> padrao
}

private fun HttpException.motivoInformadoPelaApi(): String? = try {
    val corpo = response()?.errorBody()?.string().orEmpty()
    val json = JsonParser.parseString(corpo).asJsonObject
    val validacao = json.getAsJsonObject("errors")
        ?.entrySet()
        ?.flatMap { campo -> campo.value.asJsonArray.map { it.asString } }
    when {
        !validacao.isNullOrEmpty() -> validacao.joinToString("\n")
        json.has("detail") -> json.get("detail").asString
        else -> null
    }
} catch (_: Exception) {
    null // corpo vazio ou fora do formato esperado: fica a mensagem padrão
}
