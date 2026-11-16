package br.com.saudeinsumos.ui

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.*
import androidx.compose.animation.core.animateDpAsState
import androidx.compose.material.ExperimentalMaterialApi
import androidx.compose.material.pullrefresh.*
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.Close
import androidx.compose.material.icons.outlined.Search
import androidx.compose.material.icons.outlined.Settings
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import br.com.saudeinsumos.data.*
import br.com.saudeinsumos.network.Api
import kotlinx.coroutines.launch

@OptIn(ExperimentalMaterialApi::class)
@Composable
fun HomeScreen(
    api: Api,
    gestor: Boolean,
    admin: Boolean,
    nomeUsuario: String,
    onDetail: (Int) -> Unit,
    onAdminUnit: (Int) -> Unit,
    onCreateUnit: () -> Unit,
    onAlerts: () -> Unit,
    onUser: () -> Unit
) {
    var search by remember { mutableStateOf("") }
    var data by remember { mutableStateOf<List<Disponibilidade>?>(null) }
    var error by remember { mutableStateOf<String?>(null) }
    var refreshing by remember { mutableStateOf(false) }
    var adminMode by remember { mutableStateOf(false) }
    val scope = rememberCoroutineScope()
    fun load() {
        scope.launch {
            try {
                error = null
                data = api.disponibilidade(search.ifBlank { null })
            } catch (_: Exception) {
                error = "Sem conexão. Tente novamente."
            } finally {
                refreshing = false
            }
        }
    }
    LaunchedEffect(Unit) { load() }

    Scaffold(
        bottomBar = { AppBottomBar("home", gestor, { }, onAlerts, onUser) },
        floatingActionButton = {
            if (admin) {
                FloatingActionButton(onClick = { adminMode = !adminMode }) {
                    Icon(
                        if (adminMode) Icons.Outlined.Close else Icons.Outlined.Settings,
                        contentDescription = if (adminMode) "Sair da configuração" else "Configurar unidades"
                    )
                }
            }
        }
    ) { padding ->
        Column(
            Modifier.fillMaxSize().padding(padding).padding(horizontal = 16.dp, vertical = 12.dp),
            verticalArrangement = Arrangement.spacedBy(8.dp)
        ) {
            Text("Olá, ${nomeUsuario.ifBlank { "usuário" }}", style = MaterialTheme.typography.labelLarge)
            Text("Disponibilidade", style = MaterialTheme.typography.headlineSmall)
            if (admin && adminMode) {
                Surface(
                    color = MaterialTheme.colorScheme.primaryContainer,
                    shape = MaterialTheme.shapes.medium,
                    modifier = Modifier.fillMaxWidth()
                ) {
                    Text(
                        "Modo de configuração ativo: toque em uma unidade para editar.",
                        modifier = Modifier.padding(12.dp),
                        color = MaterialTheme.colorScheme.onPrimaryContainer,
                        style = MaterialTheme.typography.bodyMedium
                    )
                }
            }
            OutlinedTextField(
                value = search,
                onValueChange = { search = it },
                label = { Text("Buscar item") },
                trailingIcon = {
                    IconButton(onClick = { load() }) {
                        Icon(Icons.Outlined.Search, contentDescription = "Buscar")
                    }
                },
                modifier = Modifier.fillMaxWidth()
            )
            error?.let {
                Text(it, color = MaterialTheme.colorScheme.error)
                OutlinedButton(onClick = { load() }) { Text("Tentar novamente") }
            }
            data?.let { list ->
                val refreshState = rememberPullRefreshState(
                    refreshing = refreshing,
                    onRefresh = { refreshing = true; load() }
                )
                Box(Modifier.fillMaxSize().pullRefresh(refreshState)) {
                    if (list.isEmpty()) {
                        LazyColumn(Modifier.fillMaxSize(), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                            item { Text("Nenhuma unidade tem esse item disponível.") }
                            if (admin && adminMode) {
                                item {
                                    Button(onClick = onCreateUnit, modifier = Modifier.fillMaxWidth()) {
                                        Text("Criar nova unidade")
                                    }
                                }
                            }
                        }
                    } else {
                        LazyColumn(Modifier.fillMaxSize(), verticalArrangement = Arrangement.spacedBy(8.dp)) {
                            items(list) { item ->
                                val borderWidth by animateDpAsState(
                                    if (adminMode) 2.dp else 0.dp,
                                    label = "borda do card administrativo"
                                )
                                Card(
                                    onClick = {
                                        if (admin && adminMode) onAdminUnit(item.unidadeId)
                                        else onDetail(item.unidadeId)
                                    },
                                    border = if (borderWidth > 0.dp) {
                                        BorderStroke(borderWidth, MaterialTheme.colorScheme.primary)
                                    } else {
                                        null
                                    },
                                    colors = if (adminMode) {
                                        CardDefaults.cardColors(
                                            containerColor = MaterialTheme.colorScheme.secondaryContainer
                                        )
                                    } else {
                                        CardDefaults.cardColors()
                                    },
                                    modifier = Modifier.fillMaxWidth()
                                ) {
                                    Row(Modifier.padding(16.dp), horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                                        Column(Modifier.weight(1f)) {
                                            Text(item.unidadeNome, style = MaterialTheme.typography.titleMedium)
                                            Text("${item.endereco}, ${item.bairro}")
                                            Text(quantidadeDisponivelTexto(item.itens.size))
                                        }
                                        if (admin && adminMode) {
                                            Icon(
                                                Icons.Outlined.Settings,
                                                contentDescription = "Editar unidade",
                                                tint = MaterialTheme.colorScheme.primary
                                            )
                                        }
                                    }
                                }
                            }
                            if (admin && adminMode) {
                                item {
                                    Button(onClick = onCreateUnit, modifier = Modifier.fillMaxWidth()) {
                                        Text("Criar nova unidade")
                                    }
                                }
                            }
                        }
                    }
                    PullRefreshIndicator(refreshing, refreshState, Modifier.align(Alignment.TopCenter))
                }
            }
            ?: CircularProgressIndicator()
        }
    }
}
