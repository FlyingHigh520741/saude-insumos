package br.com.saudeinsumos.ui

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.*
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
    var availability by remember { mutableStateOf<List<Disponibilidade>?>(null) }
    var units by remember { mutableStateOf<List<Unidade>>(emptyList()) }
    var error by remember { mutableStateOf<String?>(null) }
    var loading by remember { mutableStateOf(true) }
    var refreshing by remember { mutableStateOf(false) }
    var adminMode by remember { mutableStateOf(false) }
    val scope = rememberCoroutineScope()

    fun load() {
        scope.launch {
            loading = true
            try {
                error = null
                if (admin && adminMode) {
                    units = api.unidades(incluirInativas = true)
                    availability = null
                } else {
                    availability = api.disponibilidade(search.ifBlank { null })
                    units = emptyList()
                }
            } catch (_: Exception) {
                error = "Sem conexão. Tente novamente."
            } finally {
                loading = false
                refreshing = false
            }
        }
    }

    LaunchedEffect(Unit, adminMode) { load() }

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
            Modifier
                .fillMaxSize()
                .padding(padding)
                .padding(horizontal = 16.dp, vertical = 12.dp),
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
                label = { Text(if (adminMode) "Buscar unidade" else "Buscar item") },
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

            val refreshState = rememberPullRefreshState(
                refreshing = refreshing,
                onRefresh = { refreshing = true; load() }
            )
            Box(Modifier.fillMaxSize().pullRefresh(refreshState)) {
                LazyColumn(
                    Modifier.fillMaxSize(),
                    verticalArrangement = Arrangement.spacedBy(8.dp)
                ) {
                    if (admin && adminMode) {
                        val filteredUnits = units.filter {
                            search.isBlank() || it.nome.contains(search, ignoreCase = true)
                        }
                        if (loading) {
                            item {
                                Box(Modifier.fillMaxWidth(), contentAlignment = Alignment.Center) {
                                    CircularProgressIndicator()
                                }
                            }
                        } else items(filteredUnits) { unit ->
                            Card(
                                onClick = { onAdminUnit(unit.id) },
                                colors = CardDefaults.cardColors(
                                    containerColor = MaterialTheme.colorScheme.secondaryContainer
                                ),
                                border = BorderStroke(2.dp, MaterialTheme.colorScheme.primary),
                                modifier = Modifier.fillMaxWidth()
                            ) {
                                Row(
                                    Modifier.padding(16.dp),
                                    horizontalArrangement = Arrangement.spacedBy(12.dp)
                                ) {
                                    Column(Modifier.weight(1f)) {
                                        Text(unit.nome, style = MaterialTheme.typography.titleMedium)
                                        Text("${unit.endereco}, ${unit.bairro}")
                                        if (!unit.ativo) {
                                            Text(
                                                "INATIVA",
                                                color = MaterialTheme.colorScheme.error,
                                                style = MaterialTheme.typography.labelMedium
                                            )
                                        }
                                    }
                                    Icon(
                                        Icons.Outlined.Settings,
                                        contentDescription = "Editar unidade",
                                        tint = MaterialTheme.colorScheme.primary
                                    )
                                }
                            }
                        }
                        item {
                            Button(onClick = onCreateUnit, modifier = Modifier.fillMaxWidth()) {
                                Text("Criar nova unidade")
                            }
                        }
                    } else {
                        val list = availability
                        if (list == null) {
                            item {
                                Box(Modifier.fillMaxWidth(), contentAlignment = Alignment.Center) {
                                    CircularProgressIndicator()
                                }
                            }
                        } else if (list.isEmpty()) {
                            item { Text("Nenhuma unidade tem esse item disponível.") }
                        } else {
                            items(list) { item ->
                                Card(
                                    onClick = { onDetail(item.unidadeId) },
                                    modifier = Modifier.fillMaxWidth()
                                ) {
                                    Column(Modifier.padding(16.dp)) {
                                        Text(item.unidadeNome, style = MaterialTheme.typography.titleMedium)
                                        Text("${item.endereco}, ${item.bairro}")
                                        Text(quantidadeDisponivelTexto(item.itens.size))
                                    }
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
