package br.com.saudeinsumos.ui

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.Delete
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.unit.dp
import br.com.saudeinsumos.data.*
import br.com.saudeinsumos.network.Api
import br.com.saudeinsumos.network.mensagemParaUsuario
import kotlinx.coroutines.launch

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun AdminScreen(api: Api, unitId: Int? = null, onBack: () -> Unit) {
    var currentUnitId by remember { mutableStateOf(unitId) }
    var unitName by remember { mutableStateOf("") }
    var type by remember { mutableStateOf("POSTO_SAUDE") }
    var address by remember { mutableStateOf("") }
    var neighborhood by remember { mutableStateOf("") }
    var city by remember { mutableStateOf("") }
    var uf by remember { mutableStateOf("") }
    var phone by remember { mutableStateOf("") }
    var schedule by remember { mutableStateOf("") }
    var active by remember { mutableStateOf(true) }
    var managerName by remember { mutableStateOf("") }
    var managerEmail by remember { mutableStateOf("") }
    var managerPassword by remember { mutableStateOf("") }
    var managers by remember { mutableStateOf<List<Usuario>>(emptyList()) }
    var feedback by remember { mutableStateOf<String?>(null) }
    var error by remember { mutableStateOf<String?>(null) }
    var typeExpanded by remember { mutableStateOf(false) }
    var managerToDelete by remember { mutableStateOf<Usuario?>(null) }
    var deleteUnitDialog by remember { mutableStateOf(false) }
    val scope = rememberCoroutineScope()
    val unitTypes = listOf(
        "POSTO_SAUDE" to "Posto de saúde",
        "ONG" to "ONG / organização social"
    )
    val selectedTypeLabel = unitTypes.firstOrNull { it.first == type }?.second ?: type

    fun applyUnit(unit: Unidade) {
        currentUnitId = unit.id
        unitName = unit.nome
        type = unit.tipo
        address = unit.endereco
        neighborhood = unit.bairro
        city = unit.cidade
        uf = unit.uf
        phone = unit.telefone.orEmpty()
        schedule = unit.horarioFuncionamento.orEmpty()
        active = unit.ativo
    }

    fun loadUnit(id: Int) {
        scope.launch {
            try {
                val unit = api.unidade(id)
                applyUnit(unit)
                managers = api.usuarios("GESTOR").filter { it.unidadeId == id }
                error = null
            } catch (_: Exception) {
                error = "Não foi possível carregar os dados da unidade."
            }
        }
    }

    LaunchedEffect(unitId) {
        currentUnitId = unitId
        if (unitId != null) loadUnit(unitId)
    }

    fun saveUnit() {
        scope.launch {
            try {
                val request = UnidadeRequest(
                    nome = unitName,
                    tipo = type,
                    endereco = address,
                    bairro = neighborhood,
                    cidade = city,
                    uf = uf,
                    // Sem este campo a API entende que a unidade ficou sem telefone e apaga o que havia
                    telefone = phone.ifBlank { null },
                    horarioFuncionamento = schedule.ifBlank { null },
                    ativo = active
                )
                val saved = currentUnitId?.let { api.atualizarUnidade(it, request) }
                    ?: api.criarUnidade(request)
                applyUnit(saved)
                feedback = if (unitId == null) "Unidade criada com sucesso." else "Unidade atualizada com sucesso."
                error = null
                managers = api.usuarios("GESTOR").filter { it.unidadeId == saved.id }
            } catch (e: Exception) {
                error = e.mensagemParaUsuario("Não foi possível salvar a unidade. Confira os dados.")
                feedback = null
            }
        }
    }

    fun createManager() {
        val id = currentUnitId
        if (id == null) {
            error = "Salve a unidade antes de configurar um gestor."
            return
        }
        scope.launch {
            try {
                val created = api.criarGestor(
                    NovoGestorRequest(managerName, managerEmail, managerPassword, unidadeId = id)
                )
                managers = managers + created
                managerName = ""
                managerEmail = ""
                managerPassword = ""
                feedback = "Gestor adicionado com sucesso."
                error = null
            } catch (e: Exception) {
                error = e.mensagemParaUsuario("Não foi possível adicionar o gestor. Confira os dados.")
                feedback = null
            }
        }
    }

    fun removeManager(manager: Usuario) {
        scope.launch {
            try {
                api.removerUsuario(manager.id)
                managers = managers.filterNot { it.id == manager.id }
                managerToDelete = null
                feedback = "Gestor removido com sucesso."
                error = null
            } catch (e: Exception) {
                error = e.mensagemParaUsuario("Não foi possível remover o gestor.")
            }
        }
    }

    fun removeUnit() {
        val id = currentUnitId ?: return
        scope.launch {
            try {
                api.removerUnidade(id)
                feedback = "Unidade excluída com sucesso."
                deleteUnitDialog = false
                onBack()
            } catch (e: Exception) {
                error = e.mensagemParaUsuario("A unidade não pode ser excluída. Tente desativá-la.")
                deleteUnitDialog = false
            }
        }
    }

    Column(
        Modifier
            .fillMaxSize()
            .safeDrawingPadding() // barra de status, barra de navegação e teclado
            .verticalScroll(rememberScrollState())
            .padding(16.dp),
        verticalArrangement = Arrangement.spacedBy(10.dp)
    ) {
        TextButton(onClick = onBack) { Text("← Voltar") }
        Text(
            if (currentUnitId == null) "Nova unidade" else "Configurar unidade",
            style = MaterialTheme.typography.headlineSmall
        )
        feedback?.let { Text(it, color = MaterialTheme.colorScheme.primary) }
        error?.let { Text(it, color = MaterialTheme.colorScheme.error) }
        OutlinedTextField(unitName, { unitName = it }, label = { Text("Nome") }, modifier = Modifier.fillMaxWidth())
        ExposedDropdownMenuBox(expanded = typeExpanded, onExpandedChange = { typeExpanded = !typeExpanded }) {
            OutlinedTextField(
                value = selectedTypeLabel,
                onValueChange = {},
                readOnly = true,
                label = { Text("Tipo de unidade") },
                modifier = Modifier.menuAnchor().fillMaxWidth()
            )
            DropdownMenu(expanded = typeExpanded, onDismissRequest = { typeExpanded = false }) {
                unitTypes.forEach { (value, label) ->
                    DropdownMenuItem(
                        text = { Text(label) },
                        onClick = { type = value; typeExpanded = false }
                    )
                }
            }
        }
        OutlinedTextField(address, { address = it }, label = { Text("Endereço") }, modifier = Modifier.fillMaxWidth())
        OutlinedTextField(neighborhood, { neighborhood = it }, label = { Text("Bairro") }, modifier = Modifier.fillMaxWidth())
        Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.fillMaxWidth()) {
            OutlinedTextField(city, { city = it }, label = { Text("Cidade") }, singleLine = true, modifier = Modifier.weight(1f))
            OutlinedTextField(
                uf,
                { if (it.length <= 2) uf = it.uppercase() },
                label = { Text("UF") },
                singleLine = true,
                modifier = Modifier.width(72.dp)
            )
        }
        OutlinedTextField(
            phone,
            { phone = it },
            label = { Text("Telefone") },
            singleLine = true,
            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Phone),
            modifier = Modifier.fillMaxWidth()
        )
        OutlinedTextField(schedule, { schedule = it }, label = { Text("Horário de funcionamento") }, modifier = Modifier.fillMaxWidth())
        if (currentUnitId != null) {
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                Checkbox(checked = active, onCheckedChange = { active = it })
                Text("Unidade ativa", modifier = Modifier.padding(top = 12.dp))
            }
        }
        Button(onClick = { saveUnit() }, modifier = Modifier.fillMaxWidth()) {
            Text(if (currentUnitId == null) "Criar unidade" else "Salvar alterações")
        }
        if (currentUnitId != null) {
            HorizontalDivider()
            Text("Gestores da unidade", style = MaterialTheme.typography.titleMedium)
            if (managers.isEmpty()) {
                Text("Nenhum gestor configurado.")
            } else {
                managers.forEach { manager ->
                    Row(Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                        Column(Modifier.weight(1f)) {
                            Text(manager.nome)
                            Text(manager.email, style = MaterialTheme.typography.bodySmall)
                        }
                        IconButton(onClick = { managerToDelete = manager }) {
                            Icon(Icons.Outlined.Delete, contentDescription = "Remover gestor")
                        }
                    }
                }
            }
            Text("Adicionar gestor", style = MaterialTheme.typography.titleMedium)
            OutlinedTextField(managerName, { managerName = it }, label = { Text("Nome") }, modifier = Modifier.fillMaxWidth())
            OutlinedTextField(managerEmail, { managerEmail = it }, label = { Text("E-mail") }, modifier = Modifier.fillMaxWidth())
            OutlinedTextField(
                managerPassword,
                { managerPassword = it },
                label = { Text("Senha temporária") },
                singleLine = true,
                visualTransformation = PasswordVisualTransformation(),
                keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Password),
                modifier = Modifier.fillMaxWidth()
            )
            Button(onClick = { createManager() }, modifier = Modifier.fillMaxWidth()) { Text("Adicionar gestor") }
            OutlinedButton(onClick = { deleteUnitDialog = true }, modifier = Modifier.fillMaxWidth()) {
                Icon(Icons.Outlined.Delete, contentDescription = null)
                Spacer(Modifier.width(6.dp))
                Text("Excluir unidade")
            }
        }
    }

    managerToDelete?.let { manager ->
        AlertDialog(
            onDismissRequest = { managerToDelete = null },
            title = { Text("Remover gestor?") },
            text = { Text("A conta de ${manager.nome} será removida e ela perderá o acesso ao sistema.") },
            confirmButton = { Button(onClick = { removeManager(manager) }) { Text("Remover") } },
            dismissButton = { TextButton(onClick = { managerToDelete = null }) { Text("Cancelar") } }
        )
    }

    if (deleteUnitDialog) {
        AlertDialog(
            onDismissRequest = { deleteUnitDialog = false },
            title = { Text("Excluir unidade?") },
            text = { Text("Essa ação só funciona se a unidade não tiver vínculos.") },
            confirmButton = { Button(onClick = { removeUnit() }) { Text("Excluir") } },
            dismissButton = { TextButton(onClick = { deleteUnitDialog = false }) { Text("Cancelar") } }
        )
    }
}
