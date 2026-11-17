package br.com.saudeinsumos.network

import br.com.saudeinsumos.BuildConfig
import br.com.saudeinsumos.data.AuthStore
import android.util.Log
import okhttp3.Interceptor
import okhttp3.OkHttpClient
import okhttp3.logging.HttpLoggingInterceptor
import retrofit2.Retrofit
import retrofit2.converter.gson.GsonConverterFactory

fun createApi(store: AuthStore): Api {
    val baseUrl = BuildConfig.API_BASE_URL.trimEnd('/') + "/"
    Log.i("SaudeInsumos.Api", "API_BASE_URL=$baseUrl")

    val auth = Interceptor { chain ->
        val request = chain.request().newBuilder().apply {
            store.token()?.let { header("Authorization", "Bearer $it") }
        }.build()
        val tokenStatus = if (request.header("Authorization")?.startsWith("Bearer ") == true) "presente" else "ausente"
        Log.i("SaudeInsumos.Api", "Requisicao: ${request.method} ${request.url} | Authorization=$tokenStatus")
        val response = chain.proceed(request)
        if (response.code == 401) {
            Log.w("SaudeInsumos.Api", "Resposta 401: token ausente, expirado ou inválido; limpando sessão.")
            store.clear()
        }
        response
    }

    val logger = HttpLoggingInterceptor { message ->
        Log.d("SaudeInsumos.Http", message)
    }.apply {
        level = if (BuildConfig.DEBUG) HttpLoggingInterceptor.Level.BASIC
        else HttpLoggingInterceptor.Level.NONE
    }

    return Retrofit.Builder()
        .baseUrl(baseUrl)
        .client(OkHttpClient.Builder().addInterceptor(auth).addInterceptor(logger).build())
        .addConverterFactory(GsonConverterFactory.create())
        .build()
        .create(Api::class.java)
}
