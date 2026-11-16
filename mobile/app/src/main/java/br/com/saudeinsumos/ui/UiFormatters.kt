package br.com.saudeinsumos.ui

import java.time.Duration
import java.time.Instant
import java.time.format.DateTimeFormatter
import java.time.format.DateTimeParseException
import java.time.ZoneId
import java.time.format.FormatStyle

fun quantidadeDisponivelTexto(quantidade: Int): String =
    if (quantidade == 1) "1 item disponível" else "$quantidade itens disponíveis"

fun atualizadoHaTexto(value: String): String {
    val instant = try {
        Instant.parse(value)
    } catch (_: DateTimeParseException) {
        return "Atualização: ${formatarData(value)}"
    }
    val minutos = Duration.between(instant, Instant.now()).toMinutes().coerceAtLeast(0)
    return when {
        minutos < 1 -> "Atualizado agora"
        minutos < 60 -> "Atualizado há $minutos min"
        minutos < 1440 -> "Atualizado há ${minutos / 60} h"
        minutos < 2880 -> "Atualizado ontem"
        else -> "Atualizado há ${minutos / 1440} dias"
    }
}

private fun formatarData(value: String): String = try {
    DateTimeFormatter.ofLocalizedDateTime(FormatStyle.SHORT)
        .withZone(ZoneId.systemDefault())
        .format(Instant.parse(value))
} catch (_: Exception) {
    value
}
