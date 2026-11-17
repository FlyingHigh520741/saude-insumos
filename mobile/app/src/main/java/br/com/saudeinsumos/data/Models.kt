package br.com.saudeinsumos.data

import com.google.gson.annotations.SerializedName

data class LoginRequest(val email: String, val senha: String)
data class RegistroRequest(val nome: String, val email: String, val senha: String)
data class Usuario(
    val id: Int = 0,
    val nome: String = "",
    val email: String = "",
    @SerializedName("perfil") val perfil: String = "",
    @SerializedName("unidadeId") val unidadeId: Int? = null
)
data class LoginResponse(val token: String, val usuario: Usuario)
data class Estoque(
    val id: Int, val itemId: Int, val itemNome: String, val unidadeMedida: String,
    val quantidade: Int, val quantidadeMinima: Int, val situacao: String = "DISPONIVEL",
    val disponivel: Boolean, val atualizadoEm: String
)
data class Disponibilidade(
    val unidadeId: Int, val unidadeNome: String, val endereco: String, val bairro: String,
    val cidade: String, val uf: String, val horarioFuncionamento: String?, val itens: List<Estoque>
)
data class Unidade(
    val id: Int,
    val nome: String,
    val endereco: String,
    val bairro: String,
    val cidade: String,
    val uf: String,
    val tipo: String = "POSTO_SAUDE",
    val telefone: String? = null,
    val horarioFuncionamento: String? = null,
    val ativo: Boolean = true
)
data class Detalhe(
    val id: Int, val nome: String, val endereco: String, val bairro: String, val cidade: String,
    val uf: String, val horarioFuncionamento: String?, val ultimaAtualizacao: String, val itens: List<Estoque>
)
data class Alerta(
    val id: Int, val sensorCodigo: String, val sensorLocal: String, val sensorTipo: String,
    val valorLido: Double, val limiteMinimo: Double, val limiteMaximo: Double, val observacao: String?
)
data class ResolverRequest(val observacao: String?)
data class AtualizarEstoqueRequest(val quantidade: Int)
data class AdicionarEstoqueRequest(
    val unidadeId: Int,
    val itemId: Int,
    val quantidade: Int,
    val quantidadeMinima: Int
)
data class Item(val id: Int, val nome: String, val unidadeMedida: String)
data class UnidadeRequest(
    val nome: String,
    val tipo: String,
    val endereco: String,
    val bairro: String,
    val cidade: String,
    val uf: String,
    val telefone: String? = null,
    val horarioFuncionamento: String? = null,
    val ativo: Boolean = true
)
data class NovoGestorRequest(
    val nome: String,
    val email: String,
    val senha: String,
    val perfil: String = "GESTOR",
    val unidadeId: Int
)
