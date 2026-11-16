package br.com.saudeinsumos.ui

import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.AccountCircle
import androidx.compose.material.icons.outlined.Inventory2
import androidx.compose.material.icons.outlined.Notifications
import androidx.compose.material3.*
import androidx.compose.runtime.Composable

@Composable
fun AppBottomBar(
    current: String,
    gestor: Boolean,
    onHome: () -> Unit,
    onAlerts: () -> Unit,
    onUser: () -> Unit
) {
    NavigationBar {
        NavigationBarItem(
            selected = current == "home",
            onClick = onHome,
            icon = { Icon(Icons.Outlined.Inventory2, contentDescription = "Disponibilidade") },
            label = { Text("Disponibilidade") }
        )
        if (gestor) {
            NavigationBarItem(
                selected = current == "alerts",
                onClick = onAlerts,
                icon = { Icon(Icons.Outlined.Notifications, contentDescription = "Alertas") },
                label = { Text("Alertas") }
            )
        }
        NavigationBarItem(
            selected = current == "user",
            onClick = onUser,
            icon = { Icon(Icons.Outlined.AccountCircle, contentDescription = "Usuário") },
            label = { Text("Usuário") }
        )
    }
}
