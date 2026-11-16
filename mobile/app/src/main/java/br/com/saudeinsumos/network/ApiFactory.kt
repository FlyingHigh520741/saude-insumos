package br.com.saudeinsumos.network

import br.com.saudeinsumos.BuildConfig
import br.com.saudeinsumos.data.AuthStore
import okhttp3.Interceptor
import okhttp3.OkHttpClient
import retrofit2.Retrofit
import retrofit2.converter.gson.GsonConverterFactory

fun createApi(store: AuthStore): Api {
    val auth = Interceptor { chain ->
        val request = chain.request().newBuilder().apply {
            store.token()?.let { header("Authorization", "Bearer $it") }
        }.build()
        chain.proceed(request)
    }
    return Retrofit.Builder()
        .baseUrl(BuildConfig.API_BASE_URL)
        .client(OkHttpClient.Builder().addInterceptor(auth).build())
        .addConverterFactory(GsonConverterFactory.create())
        .build()
        .create(Api::class.java)
}
