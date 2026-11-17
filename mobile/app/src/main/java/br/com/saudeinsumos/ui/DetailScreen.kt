package br.com.saudeinsumos.ui

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.*
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.Add
import androidx.compose.material.icons.outlined.Close
import androidx.compose.material.icons.outlined.Delete
import androidx.compose.material.icons.outlined.Edit
import androidx.compose.material.icons.outlined.LocationOn
import androidx.compose.material.icons.outlined.Save
import androidx.compose.material.icons.outlined.Schedule
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import br.com.saudeinsumos.data.*
import br.com.saudeinsumos.network.Api
import br.com.saudeinsumos.network.mensagemParaUsuario
import kotlinx.coroutines.launch

private data class PendingAdd(val item: Item, val quantidade: Int, val quantidadeMinima: Int)

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun DetailScreen(api: Api, id: Int, canManage: Boolean, onBack: () -> Unit) {
    var detail by remember { mutableStateOf<Detalhe?>(null) }
    var error by remember { mutableStateOf<String?>(null) }
    var saved by remember { mutableStateOf(false) }
    var editing by remember { mutableStateOf(false) }
    var saving by remember { mutableStateOf(false) }
    var catalog by remember { mutableStateOf<List<Item>>(emptyList()) }
    var draftQuantities by remember { mutableStateOf<Map<Int, String>>(emptyMap()) }
    var pendingAdds by remember { mutableStateOf<List<PendingAdd>>(emptyList()) }
    var pendingRemovals by remember { mutableStateOf<Set<Int>>(emptySet()) }
    var showAdd by remember { mutableStateOf(false) }
    var removeTarget by remember { mutableStateOf<Estoque?>(null) }
    val scope = rememberCoroutineScope()

    fun load() {
        scope.launch {
            try {
                error = null
                val loaded = api.detalhe(id)
                detail = loaded
                draftQuantities = loaded.itens.associate { it.id to it.quantidade.toString() }
                pendingAdds = emptyList()
                pendingRemovals = emptySet()
            } catch (_: Exception) {
                error = "Não foi possível carregar. Tente novamente."
            }
        }
    }

    fun startEditing() {
        editing = true
        scope.launch {
            try {
                catalog = api.itens()
            } catch (_: Exception) {
                error = "Não foi possível carregar os itens disponíveis."
            }
        }
    }

    fun cancelEditing() {
        editing = false
        pendingAdds = emptyList()
        pendingRemovals = emptySet()
        detail?.let { draftQuantities = it.itens.associate { item -> item.id to item.quantidade.toString() } }
    }

    fun saveAll() {
        val current = detail ?: return
        saving = true
        scope.launch {
            try {
                pendingRemovals.forEach { api.removerEstoque(it) }
                pendingAdds.forEach {
                    api.adicionarEstoque(AdicionarEstoqueRequest(id, it.item.id, it.quantidade, it.quantidadeMinima))
                }
                current.itens.filter { it.id !in pendingRemovals }.forEach { estoque ->
                    val quantidade = draftQuantities[estoque.id]?.toIntOrNull() ?: estoque.quantidade
                    if (quantidade != estoque.quantidade) {
                        api.atualizarEstoque(estoque.id, AtualizarEstoqueRequest(quantidade))
                    }
                }
                editing = false
                saved = true
                load()
            } catch (e: Exception) {
                error = e.mensagemParaUsuario("Não foi possível salvar todas as alterações.")
            } finally {
                saving = false
            }
        }
    }

    LaunchedEffect(id) { load() }

    // safeDrawingPadding: o botão Voltar fica abaixo da barra de status, onde o toque funciona
    Column(Modifier.fillMaxSize().safeDrawingPadding().padding(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
        TextButton(onClick = onBack) { Text("← Voltar") }
        error?.let {
            Text(it, color = MaterialTheme.colorScheme.error)
            Button(onClick = { load() }) { Text("Tentar novamente") }
        }
        detail?.let { unidade ->
            Row(Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                Text(unidade.nome, style = MaterialTheme.typography.headlineSmall)
                if (canManage && !editing) {
                    IconButton(onClick = { startEditing() }) {
                        Icon(Icons.Outlined.Edit, contentDescription = "Editar estoque")
                    }
                }
            }
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                Icon(Icons.Outlined.LocationOn, contentDescription = "Endereço")
                Text(
                    "${unidade.endereco}, ${unidade.bairro}, ${unidade.cidade} - ${unidade.uf}",
                    modifier = Modifier.weight(1f)
                )
            }
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                Icon(Icons.Outlined.Schedule, contentDescription = "Horário")
                Text(unidade.horarioFuncionamento ?: "Horário não informado", modifier = Modifier.weight(1f))
            }
            Text(atualizadoHaTexto(unidade.ultimaAtualizacao), style = MaterialTheme.typography.labelMedium)
            if (saved) Text("Alterações salvas com sucesso.", color = MaterialTheme.colorScheme.primary)
            if (editing) {
                Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    OutlinedButton(onClick = { cancelEditing() }, enabled = !saving) {
                        Icon(Icons.Outlined.Close, contentDescription = null)
                        Spacer(Modifier.width(6.dp))
                        Text("Cancelar")
                    }
                    Button(onClick = { saveAll() }, enabled = !saving) {
                        Icon(Icons.Outlined.Save, contentDescription = null)
                        Spacer(Modifier.width(6.dp))
                        Text(if (saving) "Salvando..." else "Salvar")
                    }
                }
                OutlinedButton(onClick = { showAdd = true }) {
                    Icon(Icons.Outlined.Add, contentDescription = null)
                    Spacer(Modifier.width(6.dp))
                    Text("Adicionar item")
                }
            }
            LazyColumn(Modifier.weight(1f)) {
                items(unidade.itens.filter { it.id !in pendingRemovals }) { estoque ->
                    Card(Modifier.fillMaxWidth().padding(vertical = 3.dp)) {
                        Column(Modifier.padding(12.dp)) {
                            Row(Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                                Column(Modifier.weight(1f)) {
                                    Text(estoque.itemNome)
                                    val quantidade = draftQuantities[estoque.id]?.toIntOrNull() ?: estoque.quantidade
                                    val situacao = when {
                                        quantidade == 0 -> "EM FALTA"
                                        quantidade <= estoque.quantidadeMinima -> "BAIXO"
                                        else -> "Disponível"
                                    }
                                    Text("$quantidade ${estoque.unidadeMedida} — $situacao")
                                }
                                if (editing) {
                                    IconButton(onClick = { removeTarget = estoque }) {
                                        Icon(Icons.Outlined.Delete, contentDescription = "Remover item")
                                    }
                                }
                            }
                            if (editing) {
                                OutlinedTextField(
                                    value = draftQuantities[estoque.id] ?: estoque.quantidade.toString(),
                                    onValueChange = { value ->
                                        draftQuantities = draftQuantities + (estoque.id to value.filter(Char::isDigit))
                                    },
                                    label = { Text("Quantidade") },
                                    modifier = Modifier.fillMaxWidth()
                                )
                            }
                        }
                    }
                }
                items(pendingAdds) { pending ->
                    Card(Modifier.fillMaxWidth().padding(vertical = 3.dp)) {
                        Column(Modifier.padding(12.dp)) {
                            Text(pending.item.nome)
                            Text("${pending.quantidade} ${pending.item.unidadeMedida} — Novo item")
                        }
                    }
                }
            }
        } ?: CircularProgressIndicator()
    }

    if (showAdd) {
        var itemSearch by remember { mutableStateOf("") }
        var expanded by remember { mutableStateOf(false) }
        var selectedItem by remember { mutableStateOf<Item?>(null) }
        var addQuantity by remember { mutableStateOf("0") }
        var addMinimum by remember { mutableStateOf("0") }
        val filtered = catalog.filter { it.nome.contains(itemSearch, ignoreCase = true) }
        AlertDialog(
            onDismissRequest = { showAdd = false },
            title = { Text("Adicionar item ao estoque") },
            text = {
                Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                    ExposedDropdownMenuBox(expanded = expanded, onExpandedChange = { expanded = !expanded }) {
                        OutlinedTextField(
                            value = selectedItem?.nome ?: itemSearch,
                            onValueChange = {
                                itemSearch = it
                                selectedItem = null
                                expanded = true
                            },
                            label = { Text("Pesquisar item") },
                            modifier = Modifier.menuAnchor().fillMaxWidth()
                        )
                        DropdownMenu(expanded = expanded, onDismissRequest = { expanded = false }) {
                            filtered.forEach { item ->
                                DropdownMenuItem(
                                    text = { Text("${item.nome} (${item.unidadeMedida})") },
                                    onClick = {
                                        selectedItem = item
                                        itemSearch = item.nome
                                        expanded = false
                                    }
                                )
                            }
                        }
                    }
                    OutlinedTextField(addQuantity, { addQuantity = it.filter(Char::isDigit) }, label = { Text("Quantidade") })
                    OutlinedTextField(addMinimum, { addMinimum = it.filter(Char::isDigit) }, label = { Text("Quantidade mínima") })
                }
            },
            confirmButton = {
                Button(onClick = {
                    val item = selectedItem
                    if (item == null) {
                        error = "Selecione um item da lista."
                    } else if (pendingAdds.any { it.item.id == item.id } || detail?.itens?.any { it.itemId == item.id && it.id !in pendingRemovals } == true) {
                        error = "Este item já está no estoque."
                    } else {
                        pendingAdds = pendingAdds + PendingAdd(item, addQuantity.toIntOrNull() ?: 0, addMinimum.toIntOrNull() ?: 0)
                        showAdd = false
                    }
                }) { Text("Adicionar") }
            },
            dismissButton = { TextButton(onClick = { showAdd = false }) { Text("Cancelar") } }
        )
    }

    removeTarget?.let { estoque ->
        AlertDialog(
            onDismissRequest = { removeTarget = null },
            title = { Text("Remover item?") },
            text = { Text("O item ${estoque.itemNome} será removido ao salvar.") },
            confirmButton = {
                Button(onClick = {
                    pendingRemovals = pendingRemovals + estoque.id
                    removeTarget = null
                }) { Text("Remover") }
            },
            dismissButton = { TextButton(onClick = { removeTarget = null }) { Text("Cancelar") } }
        )
    }
}
