package br.com.saudeinsumos.network

import br.com.saudeinsumos.data.*
import retrofit2.http.*

interface Api {
    @POST("api/auth/login") suspend fun login(@Body request: LoginRequest): LoginResponse
    @POST("api/auth/registrar") suspend fun registrar(@Body request: RegistroRequest): Usuario
    @GET("api/auth/eu") suspend fun eu(): Usuario
    @GET("api/disponibilidade") suspend fun disponibilidade(@Query("busca") busca: String? = null): List<Disponibilidade>
    @GET("api/unidades/{id}/disponibilidade") suspend fun detalhe(@Path("id") id: Int): Detalhe
    @GET("api/alertas") suspend fun alertas(): List<Alerta>
    @PUT("api/alertas/{id}/resolver") suspend fun resolver(@Path("id") id: Int, @Body request: ResolverRequest): Alerta
    @PATCH("api/estoques/{id}") suspend fun atualizarEstoque(@Path("id") id: Int, @Body request: AtualizarEstoqueRequest): Estoque
    @POST("api/estoques") suspend fun adicionarEstoque(@Body request: AdicionarEstoqueRequest): Estoque
    @DELETE("api/estoques/{id}") suspend fun removerEstoque(@Path("id") id: Int)
    @GET("api/unidades") suspend fun unidades(@Query("incluirInativas") incluirInativas: Boolean = false): List<Unidade>
    @POST("api/unidades") suspend fun criarUnidade(@Body request: UnidadeRequest): Unidade
    @GET("api/unidades/{id}") suspend fun unidade(@Path("id") id: Int): Unidade
    @PUT("api/unidades/{id}") suspend fun atualizarUnidade(@Path("id") id: Int, @Body request: UnidadeRequest): Unidade
    @DELETE("api/unidades/{id}") suspend fun removerUnidade(@Path("id") id: Int)
    @POST("api/usuarios") suspend fun criarGestor(@Body request: NovoGestorRequest): Usuario
    @GET("api/usuarios") suspend fun usuarios(@Query("perfil") perfil: String? = null): List<Usuario>
    @DELETE("api/usuarios/{id}") suspend fun removerUsuario(@Path("id") id: Int)
    @GET("api/itens") suspend fun itens(): List<Item>
}
