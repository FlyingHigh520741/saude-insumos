package br.com.saudeinsumos

import android.os.Bundle
import android.util.Log
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.*
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.rememberNavController
import br.com.saudeinsumos.data.AuthStore
import br.com.saudeinsumos.data.normalizedProfile
import br.com.saudeinsumos.network.createApi
import br.com.saudeinsumos.ui.*

private const val LOGIN = "login"
private const val HOME = "home"
private const val ALERTS = "alerts"
private const val USER = "user"
private const val ADMIN = "admin"
private const val ADMIN_UNIT = "admin/{id}"
private const val DETAIL = "detail/{id}"

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        // No Android 15 o app desenha por baixo das barras do sistema. Isto deixa os ícones da
        // barra de status visíveis; cada tela reserva o espaço das barras (Scaffold ou safeDrawingPadding).
        enableEdgeToEdge()
        val store = AuthStore(this)
        setContent { MaterialTheme { App(store) } }
    }
}

@Composable
private fun App(store: AuthStore) {
    val navController = rememberNavController()
    val api = createApi(store)
    val loggedIn = store.token() != null
    val start = if (loggedIn) HOME else LOGIN
    var perfil by remember { mutableStateOf(store.perfil()) }
    val gestor = perfil.normalizedProfile() == "GESTOR" || perfil.normalizedProfile() == "ADMIN"
    val admin = perfil.normalizedProfile() == "ADMIN"

    LaunchedEffect(loggedIn) {
        if (loggedIn && perfil.isNullOrBlank()) {
            try {
                val usuario = api.eu()
                store.saveUsuario(usuario)
                perfil = usuario.perfil
            } catch (_: Exception) {
                Log.w("SaudeInsumos", "Não foi possível recuperar o perfil da sessão persistida.")
            }
        }
    }

    NavHost(navController = navController, startDestination = start) {
        composable(LOGIN) {
            LoginScreen(api, store) {
                perfil = store.perfil()
                navController.navigate(HOME) { popUpTo(LOGIN) { inclusive = true } }
            }
        }
        composable(HOME) {
            HomeScreen(
                api = api,
                gestor = gestor,
                admin = admin,
                nomeUsuario = store.nome().orEmpty(),
                onDetail = { id -> navController.navigate("detail/$id") },
                onAdminUnit = { id -> navController.navigate("admin/$id") },
                onCreateUnit = { navController.navigate(ADMIN) },
                onAlerts = { navController.navigate(ALERTS) },
                onUser = { navController.navigate(USER) }
            )
        }
        composable(DETAIL) { entry ->
            val id = entry.arguments?.getString("id")?.toIntOrNull()
            if (id == null) navController.popBackStack()
            else DetailScreen(
                api = api,
                id = id,
                canManage = admin || (gestor && store.unidadeId() == id),
                onBack = { navController.popBackStack() }
            )
        }
        composable(ALERTS) {
            AlertsScreen(
                api = api,
                gestor = gestor,
                onHome = { navController.navigate(HOME) { popUpTo(HOME) { inclusive = true } } },
                onUser = { navController.navigate(USER) }
            )
        }
        composable(USER) {
            UserScreen(
                store = store,
                gestor = gestor,
                onHome = { navController.navigate(HOME) { popUpTo(HOME) { inclusive = true } } },
                onAlerts = { navController.navigate(ALERTS) },
                onLogout = {
                    store.clear()
                    navController.navigate(LOGIN) { popUpTo(0) }
                }
            )
        }
        composable(ADMIN) {
            AdminScreen(api = api, onBack = { navController.popBackStack() })
        }
        composable(ADMIN_UNIT) { entry ->
            val id = entry.arguments?.getString("id")?.toIntOrNull()
            if (id == null) navController.popBackStack()
            else AdminScreen(api = api, unitId = id, onBack = { navController.popBackStack() })
        }
    }
}
