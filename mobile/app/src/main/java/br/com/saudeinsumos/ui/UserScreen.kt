package br.com.saudeinsumos.ui

import androidx.compose.foundation.layout.*
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.Email
import androidx.compose.material.icons.outlined.Person
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import br.com.saudeinsumos.data.AuthStore

@Composable
fun UserScreen(
    store: AuthStore,
    gestor: Boolean,
    onHome: () -> Unit,
    onAlerts: () -> Unit,
    onLogout: () -> Unit
) {
    Scaffold(bottomBar = {
        AppBottomBar("user", gestor, onHome, onAlerts) { }
    }) { padding ->
        Column(
            Modifier.fillMaxSize().padding(padding).padding(24.dp),
            verticalArrangement = Arrangement.spacedBy(16.dp)
        ) {
            Text("Usuário", style = MaterialTheme.typography.headlineSmall)
            ListItem(
                headlineContent = { Text(store.nome().orEmpty().ifBlank { "Nome não informado" }) },
                supportingContent = { Text("Nome") },
                leadingContent = { Icon(Icons.Outlined.Person, contentDescription = null) }
            )
            ListItem(
                headlineContent = { Text(store.email().orEmpty().ifBlank { "E-mail não informado" }) },
                supportingContent = { Text("E-mail") },
                leadingContent = { Icon(Icons.Outlined.Email, contentDescription = null) }
            )
            Text("Perfil: ${store.perfil().orEmpty()}", style = MaterialTheme.typography.labelLarge)
            Button(onClick = onLogout, modifier = Modifier.fillMaxWidth()) { Text("Sair") }
        }
    }
}
