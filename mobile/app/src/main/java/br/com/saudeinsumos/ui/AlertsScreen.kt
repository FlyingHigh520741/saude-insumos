package br.com.saudeinsumos.ui

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.*
import androidx.compose.material.ExperimentalMaterialApi
import androidx.compose.material.pullrefresh.*
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import br.com.saudeinsumos.data.*
import br.com.saudeinsumos.network.Api
import br.com.saudeinsumos.network.mensagemParaUsuario
import kotlinx.coroutines.launch

@OptIn(ExperimentalMaterialApi::class)
@Composable
fun AlertsScreen(api: Api, gestor: Boolean, onHome: () -> Unit, onUser: () -> Unit) {
    var items by remember { mutableStateOf<List<Alerta>?>(null) }
    var error by remember { mutableStateOf<String?>(null) }
    var refreshing by remember { mutableStateOf(false) }
    val scope = rememberCoroutineScope()
    fun load() {
        scope.launch {
            try {
                error = null
                items = api.alertas()
            } catch (_: Exception) {
                error = "Não foi possível carregar os alertas."
            } finally {
                refreshing = false
            }
        }
    }
    LaunchedEffect(Unit) { load() }

    // Puxar a lista para baixo busca os alertas de novo: um alerta que o sensor acabou de abrir
    // aparece sem precisar sair e voltar à aba
    val refreshState = rememberPullRefreshState(
        refreshing = refreshing,
        onRefresh = { refreshing = true; load() }
    )

    Scaffold(bottomBar = { AppBottomBar("alerts", gestor, onHome, { }, onUser) }) { padding ->
        Column(
            Modifier.fillMaxSize().padding(padding).padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(8.dp)
        ) {
            Text("Alertas dos sensores", style = MaterialTheme.typography.headlineSmall)
            error?.let {
                Text(it, color = MaterialTheme.colorScheme.error)
                Button(onClick = { load() }) { Text("Tentar novamente") }
            }
            // A lista existe mesmo vazia: é nela que o gesto de puxar funciona
            Box(Modifier.weight(1f).fillMaxWidth().pullRefresh(refreshState)) {
                LazyColumn(Modifier.fillMaxSize()) {
                    val alertas = items
                    if (alertas == null) {
                        item {
                            Box(Modifier.fillMaxWidth(), contentAlignment = Alignment.Center) {
                                CircularProgressIndicator()
                            }
                        }
                    } else if (alertas.isEmpty()) {
                        item { Text("Nenhum alerta aberto.") }
                        item {
                            Text(
                                "Puxe para baixo para atualizar.",
                                style = MaterialTheme.typography.bodySmall,
                                color = MaterialTheme.colorScheme.onSurfaceVariant
                            )
                        }
                    } else {
                        items(alertas) { alerta ->
                            Card(Modifier.fillMaxWidth().padding(vertical = 3.dp)) {
                                Column(Modifier.padding(12.dp)) {
                                    Text("${alerta.sensorCodigo} — ${alerta.sensorLocal}")
                                    Text("${alerta.valorLido} (seguro: ${alerta.limiteMinimo} a ${alerta.limiteMaximo})")
                                    Button(onClick = {
                                        scope.launch {
                                            try {
                                                api.resolver(alerta.id, ResolverRequest(null))
                                                load()
                                            } catch (e: Exception) {
                                                error = e.mensagemParaUsuario("Não foi possível resolver o alerta.")
                                            }
                                        }
                                    }) { Text("Marcar como resolvido") }
                                }
                            }
                        }
                    }
                }
                PullRefreshIndicator(refreshing, refreshState, Modifier.align(Alignment.TopCenter))
            }
        }
    }
}
