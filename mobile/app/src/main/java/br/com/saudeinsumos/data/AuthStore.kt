package br.com.saudeinsumos.data

import android.content.Context
import androidx.security.crypto.EncryptedSharedPreferences
import androidx.security.crypto.MasterKey

class AuthStore(context: Context) {
    private val prefs = EncryptedSharedPreferences.create(
        context,
        "auth",
        MasterKey.Builder(context).setKeyScheme(MasterKey.KeyScheme.AES256_GCM).build(),
        EncryptedSharedPreferences.PrefKeyEncryptionScheme.AES256_SIV,
        EncryptedSharedPreferences.PrefValueEncryptionScheme.AES256_GCM
    )

    fun token(): String? = prefs.getString("token", null)
    fun perfil(): String? = prefs.getString("perfil", null)
    fun unidadeId(): Int? = prefs.getString("unidadeId", null)?.toIntOrNull()
    fun nome(): String? = prefs.getString("nome", null)
    fun email(): String? = prefs.getString("email", null)
    fun save(response: LoginResponse) {
        prefs.edit()
            .putString("token", response.token)
            .putString("perfil", response.usuario.perfil.normalizedProfile())
            .putString("nome", response.usuario.nome)
            .putString("email", response.usuario.email)
            .putString("unidadeId", response.usuario.unidadeId?.toString())
            .apply()
    }
    fun saveUsuario(usuario: Usuario) = prefs.edit()
        .putString("perfil", usuario.perfil.normalizedProfile())
        .putString("nome", usuario.nome)
        .putString("email", usuario.email)
        .putString("unidadeId", usuario.unidadeId?.toString())
        .apply()
    fun clear() = prefs.edit().clear().apply()
}

fun String?.normalizedProfile(): String = this?.trim()?.uppercase().orEmpty()
